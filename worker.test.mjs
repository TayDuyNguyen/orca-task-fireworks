import { test } from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { completionFilter, selectEffect } from './worker.mjs'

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
