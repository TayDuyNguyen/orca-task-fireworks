import { test } from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { completionFilter, selectEffect } from './worker.mjs'
import { chatRows } from './chats.mjs'

test('completed chat picker uses session identity and sorts across workspaces', () => {
  const chat = { kind: 'chat', state: 'done', worktreeId: 'w', title: 'Review' }
  const rows = chatRows([
    { ...chat, orcaSessionId: 'a', updatedAt: 20, workspace: 'A' },
    { ...chat, orcaSessionId: 'b', updatedAt: 10, paneKey: 'p', workspace: 'B' },
    { ...chat, orcaSessionId: 'c', state: 'working' },
    { ...chat, orcaSessionId: 'd', kind: 'terminal' }
  ], new Map([['p', 30]]))
  assert.deepEqual(rows.map(row => [row.id, row.workspace, row.time]), [['b', 'B', 30], ['a', 'A', 20]])
})

test('read completions stay hidden after restart and a later turn returns', () => {
  const chat = { kind: 'chat', state: 'done', worktreeId: 'w', orcaSessionId: 'a', paneKey: 'p', updatedAt: 10 }
  const read = { a: 20 }
  assert.equal(chatRows([chat], new Map(), read).length, 0)
  assert.equal(chatRows([chat], new Map([['p', 20]]), read).length, 0)
  assert.equal(chatRows([chat], new Map([['p', 30]]), read).length, 1)
  assert.equal(chatRows([{ ...chat, updatedAt: 40 }], new Map(), read).length, 1)
})

test('the picker and the renderer agree on effect names and the default', () => {
  const manifest = JSON.parse(readFileSync(new URL('orca-plugin.json', import.meta.url), 'utf8'))
  const picker = manifest.contributes.settings.find(setting => setting.key === 'effect')
  const modes = picker.enum.filter(mode => mode !== 'random')
  for (const mode of modes) assert.equal(selectEffect(mode), mode)
  assert.ok(modes.includes(selectEffect('random')))
  assert.equal(selectEffect(undefined), picker.default)
  assert.equal(selectEffect('unknown'), picker.default)
})

const now = 100000
const done = { paneKey: 'a', state: 'done', receivedAt: now }

test('one celebration per turn, including a second turn in the same pane', () => {
  const complete = completionFilter()
  for (const state of ['working', 'blocked', 'waiting']) {
    assert.equal(complete({ ...done, state }, now), false)
  }
  assert.equal(complete(done, now), true)
  assert.equal(complete({ ...done, receivedAt: now + 1 }, now + 1), false)
  assert.equal(complete({ ...done, paneKey: 'b' }, now), true)
  assert.equal(complete({ ...done, state: 'working', receivedAt: now + 2 }, now + 2), false)
  assert.equal(complete({ ...done, receivedAt: now + 3 }, now + 3), true)
})

test('ignore unsuccessful outcomes and incomplete parent agents', () => {
  for (const outcome of ['failure', 'cancellation', 'interruption', 'superseded', 'unconfirmed']) {
    const mainAgent = { state: 'done', outcome, stateStartedAt: now }
    assert.equal(completionFilter()({ ...done, mainAgent }, now), false)
  }
  const complete = completionFilter()
  const mainAgent = { state: 'working', stateStartedAt: now }
  assert.equal(complete({ ...done, mainAgent }, now), false)
  assert.equal(complete({ ...done, mainAgent: { ...mainAgent, state: 'done', outcome: 'success' } }, now), true)
})

test('ignore old sessions and out-of-order events', () => {
  const complete = completionFilter()
  assert.equal(complete({ ...done, receivedAt: 1 }, now), false)
  assert.equal(complete({ ...done, state: 'working' }, now), false)
  assert.equal(complete({ ...done, receivedAt: now - 1 }, now), false)
  assert.equal(complete({ ...done, receivedAt: now + 1 }, now + 1), true)
})
