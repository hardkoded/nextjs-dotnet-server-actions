// Adapted from Morph (MIT, see ../../LICENSE-morph).
import assert from 'node:assert/strict'
import { syncBuiltinESMExports } from 'node:module'
import { test } from 'node:test'
import { setImmediate } from 'node:timers/promises'
import { workflow } from '../src/lib/work.ts'

test('workflow timers include all serial waits and overlap parallel waits', async (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] })
  // Refresh the named timer import of the work after installing and removing the mock.
  syncBuiltinESMExports()
  t.after(() => {
    t.mock.timers.reset()
    syncBuiltinESMExports()
  })
  for (const [mode, expected] of Object.entries({ db: 5, serial: 15, parallel: 5, api: 40 })) {
    let done = false
    const result = workflow(mode).then((value) => {
      done = true
      return value
    })
    for (let ms = 1; ms <= expected; ms++) {
      t.mock.timers.tick(1)
      await setImmediate()
      assert.equal(done, ms === expected, `${mode} at ${ms} ms`)
    }
    assert.deepEqual((await result).values, mode === 'serial' || mode === 'parallel' ? [1, 2, 3] : [1])
  }
})
