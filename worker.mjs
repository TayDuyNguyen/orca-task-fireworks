import { execFile, spawn } from 'node:child_process'
import { mkdtemp, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { promisify } from 'node:util'
import { completedChats, closePicker } from './chats.mjs'

// Events can repeat when Orca enriches a pane's metadata or restores sessions.
export function completionFilter() {
  const panes = new Map()
  return (event, now = Date.now()) => {
    const { paneKey, state, receivedAt, mainAgent } = event
    const previous = panes.get(paneKey)
    if (previous && receivedAt < previous.receivedAt) return false
    const finished = state === 'done' && (!mainAgent || mainAgent.state === 'done')
    panes.delete(paneKey)
    panes.set(paneKey, { finished, receivedAt })
    if (panes.size > 512) panes.delete(panes.keys().next().value)

    if (!finished || previous?.finished) return false
    if (mainAgent?.outcome && mainAgent.outcome !== 'success') return false
    return now - receivedAt < 30_000 && (previous !== undefined ||
      now - (mainAgent?.stateStartedAt ?? receivedAt) < 30_000)
  }
}

const run = promisify(execFile)
let buildDir
let animation
let hover
const effects = ['festival', 'fireworks', 'santa', 'confetti', 'meteors', 'gentle']

export function selectEffect(value) {
  if (value === 'random') return effects[Math.floor(Math.random() * effects.length)]
  return effects.includes(value) ? value : 'festival'
}

// Build once with the .NET Framework compiler supplied by Windows. Only the
// small Node worker stays alive between celebrations.
async function buildOverlay() {
  const framework = join(process.env.SystemRoot, 'Microsoft.NET', 'Framework64', 'v4.0.30319')
  const sources = ['Fireworks.cs', 'Santa.cs', 'Effects.cs', 'Hover.cs'].map(name =>
    fileURLToPath(new URL(name, import.meta.url)))
  buildDir = await mkdtemp(join(tmpdir(), 'orca-task-fireworks-'))
  const output = join(buildDir, 'Fireworks.exe')
  await run(join(framework, 'csc.exe'), [
    '/nologo', '/optimize+', '/target:exe', '/out:' + output,
    '/lib:' + join(framework, 'WPF'),
    '/reference:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,UIAutomationClient.dll,UIAutomationTypes.dll',
    '/codepage:65001',
    ...sources
  ], { windowsHide: true, timeout: 10000 })
  return output
}

export default async function activate(orca) {
  if (process.platform !== 'win32') {
    orca.log('Task Fireworks requires Windows Desktop.')
    return
  }
  let executable
  try {
    executable = await buildOverlay()
  } catch (error) {
    await deactivate()
    throw new Error(error.stdout || error.message)
  }
  const completed = completionFilter()
  const { rememberChat, show } = completedChats(orca)
  const script = '(Get-Process Orca | Where-Object MainWindowHandle -ne 0 | Select-Object -First 1).Id'
  const { stdout } = await run('powershell.exe', ['-NoProfile', '-Command', script], { windowsHide: true })
  if (/^\d+$/.test(stdout.trim())) {
    hover = spawn(executable, ['--hover', String(process.pid), stdout.trim()], { windowsHide: true, stdio: ['ignore','pipe','ignore'] })
    hover.stdout.on('data', () => { void show() })
    hover.on('error', error => orca.log(error.message))
  }
  async function play() {
    const { settings } = await orca.host.call('settings.get', {})
    if (animation) return
    const effect = selectEffect(settings.effect)
    animation = run(executable, [effect], { windowsHide: true, timeout: 12000 })
    animation.then(
      ({ stdout }) => orca.log(stdout.trim()),
      error => orca.log(error.stderr || error.message)
    ).finally(() => { animation = undefined })
  }
  orca.events.on('agent.status.changed', event => {
    if (completed(event)) {
      rememberChat(event)
      return play()
    }
  })
  orca.commands.register('preview', play)
}

export async function deactivate() {
  hover?.kill()
  closePicker()
  if (animation) {
    animation.child.kill()
    await animation.catch(() => {})
  }
  if (buildDir) {
    await rm(buildDir, { recursive: true, force: true, maxRetries: 3 })
    buildDir = undefined
  }
}
