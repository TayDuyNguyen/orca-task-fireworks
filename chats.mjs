import { execFile, spawn } from 'node:child_process'
import { existsSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { promisify } from 'node:util'
import { createInterface } from 'node:readline'

const exec = promisify(execFile)
const options = { windowsHide: true, maxBuffer: 16 * 1024 * 1024, timeout: 15000 }
const bundled = join(dirname(process.execPath), 'resources', 'bin', 'orca.exe')
const cli = process.env.ORCA_CLI_COMMAND || (existsSync(bundled) ? bundled : 'orca.exe')
const powershell = join(process.env.SystemRoot || 'C:\\Windows', 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe')
let picker
let host // persistent picker process, started early so opening is instant
let pending // { resolve, onDismiss } for the request currently on screen

function ensureHost() {
  if (host) return host
  const cwd = fileURLToPath(new URL('.', import.meta.url))
  const script = "& ([ScriptBlock]::Create((Get-Content -LiteralPath './chat-picker.ps1' -Encoding UTF8 -Raw))) pick"
  const child = spawn(powershell, ['-NoProfile', '-STA', '-Command', script], { cwd, windowsHide: true })
  host = child
  child.stdin.on('error', () => {})
  child.stdin.write('warm\n') // render once offscreen so the first real open is instant
  child.stderr.on('data', () => {})
  createInterface({ input: child.stdout }).on('line', line => {
    if (line.startsWith('dismiss ')) pending?.onDismiss?.(JSON.parse(line.slice(8)))
    else if (line.startsWith('result ')) { const p = pending; pending = undefined; p?.resolve(line.slice(7)) }
  })
  child.on('exit', () => {
    if (host === child) host = undefined
    const p = pending; pending = undefined; p?.resolve('')
  })
  return child
}

async function pick(rows, onDismiss) {
  const child = ensureHost()
  let writes = Promise.resolve()
  const answer = await new Promise(resolve => {
    pending = { resolve, onDismiss: ids => {
      writes = writes.then(() => onDismiss(ids))
      writes.catch(() => {})
    } }
    child.stdin.write(JSON.stringify(rows) + '\n', 'utf8')
  })
  await writes
  return answer
}
let closing = false
let badgeTimer

async function command(args) {
  const result = await exec(cli, [...args, '--json'], options)
  const response = JSON.parse(result.stdout)
  if (!response.ok) throw Error(response.error?.message || 'Orca did not respond.')
  return response.result
}

export function chatRows(agents, times, read = {}) {
  return agents.filter(a => a.kind === 'chat' && a.state === 'done' && a.orcaSessionId && a.worktreeId)
    .map(a => ({ id: a.orcaSessionId, title: a.title || '', workspace: a.workspace,
      time: Math.max(times.get(a.paneKey) ?? 0, a.updatedAt ?? 0) }))
    .filter(row => !Object.hasOwn(read, row.id) || row.time > read[row.id])
    .sort((a, b) => b.time - a.time)
}

// All titles are data on stdin, including quotes and multiline text.
async function dialog(action, data, onDismiss) {
  const cwd = fileURLToPath(new URL('.', import.meta.url))
  const script = "& ([ScriptBlock]::Create((Get-Content -LiteralPath './chat-picker.ps1' -Encoding UTF8 -Raw))) "
  const result = exec(powershell, ['-NoProfile', '-STA', '-Command', script + action],
    { ...options, cwd, timeout: action === 'pick' ? 0 : 15000 })
  picker = result.child
  let writes = Promise.resolve()
  if (onDismiss) {
    const lines = createInterface({ input: picker.stdout })
    lines.on('line', line => {
      if (!line.startsWith('dismiss ')) return
      writes = writes.then(() => onDismiss(JSON.parse(line.slice(8))))
      writes.catch(() => {})
    })
  }
  result.child.stdin.on('error', () => {})
  result.child.stdin.end(JSON.stringify(data), 'utf8')
  try {
    const { stdout } = await result
    await writes
    return stdout.trim().split(/\r?\n/).at(-1)
  }
  finally { picker = undefined }
}

export function completedChats(orca) {
  closing = false
  ensureHost()
  const times = new Map()
  let open = false
  const key = 'read-completions-v1'
  const list = async () => (await command(['agent', 'list'])).agents
  let revision = 0
  let cached
  async function badge(count) {
    await orca.host.call('statusBar.update', { id: 'fireworks', text: count ? String(count) : '',
      tone: count ? 'warning' : 'neutral', tooltip: 'Completed chats' + (count ? ' · ' + count + ' unread' : '') })
  }
  function refresh() {
    const current = ++revision
    clearTimeout(badgeTimer)
    badgeTimer = setTimeout(async () => {
      try {
        const [agents, { value }] = await Promise.all([list(), orca.host.call('storage.get', { key })])
        if (closing || current !== revision) return
        const rows = chatRows(agents, times, value ?? {})
        cached = { rows, read: value ?? {} }
        await badge(rows.length)
      } catch (err) { if (!closing) orca.log(err.message) }
    }, 350)
  }
  refresh()
  async function show() {
    if (open) return
    open = true
    try {
      // Show the last known list instantly; fetch fresh data only on a cold start.
      let snapshot = cached
      if (!snapshot) {
        const [agentsAtOpen, { value }] = await Promise.all([list(), orca.host.call('storage.get', { key })])
        const fresh = value ?? {}
        snapshot = { rows: chatRows(agentsAtOpen, times, fresh), read: fresh }
      }
      const { rows, read } = snapshot
      if (closing) return
      const answer = await pick(rows, async ids => {
        for (const row of rows) if (ids.includes(row.id)) read[row.id] = row.time
        await orca.host.call('storage.set', { key, value: read })
        refresh()
      })
      if (!answer || closing) return
      const { id } = JSON.parse(answer)
      if (!id) return
      const selected = rows.find(row => row.id === id)
      if (!selected) return
      const agents = await list()
      const target = agents.find(a => a.kind === 'chat' && a.orcaSessionId === id && a.state === 'done')
      if (!target) throw Error('The chat was closed or is running a new turn.')
      const matches = agents.filter(a => a.kind === 'chat' && a.worktreeId === target.worktreeId && a.title === target.title)
      if (!target.title || matches.length !== 1) throw Error('This chat needs a unique tab name to be opened reliably.')
      const { workspaces } = await orca.host.call('workspace.list', {})
      const path = target.worktreeId.split('::').at(-1).replaceAll('\\', '/').toLowerCase()
      const workspace = workspaces.find(w => w.id === target.worktreeId ||
        (w.kind === 'folder' && 'folder:' + w.id === target.worktreeId)) ??
        workspaces.find(w => (!w.hostId || w.hostId === 'local') &&
          w.path.replaceAll('\\', '/').toLowerCase() === path)
      if (!workspace) throw Error('This chat\'s workspace is no longer in Orca.')
      await orca.host.call('workspace.open', { workspaceId: workspace.id })
      if (closing) return
      const status = await dialog('focus', { title: target.title })
      if (status !== 'opened') throw Error('Opened the workspace but could not find the chat tab.')
      // A newer turn may have finished while the list was open. Acknowledge
      // only the completion the user actually selected.
      const openIds = new Set(agents.map(agent => agent.orcaSessionId))
      const remaining = Object.fromEntries(Object.entries(read).filter(([session]) => openIds.has(session)))
      remaining[id] = selected.time
      await orca.host.call('storage.set', { key, value: remaining })
      refresh()
      orca.log('Opened completed chat.')
    } catch (error) {
      if (!closing) {
        orca.log(error.message)
        await dialog('notice', { message: error.message.split('\n')[0] }).catch(() => {})
      }
    } finally { open = false }
  }
  orca.commands.register('completed', () => { void show() })
  function rememberChat(event) {
    times.delete(event.paneKey)
    times.set(event.paneKey, event.mainAgent?.stateStartedAt ?? event.receivedAt)
    if (times.size > 512) times.delete(times.keys().next().value)
    refresh()
  }
  return { show, rememberChat }
}

export function closePicker() {
  clearTimeout(badgeTimer)
  closing = true
  picker?.kill()
  host?.kill()
  host = undefined
}
