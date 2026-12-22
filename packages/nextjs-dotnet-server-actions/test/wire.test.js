import assert from 'node:assert/strict'
import { test } from 'node:test'
import { encodeArgs, parseSetCookie, toRequestBody } from '../dist/wire.js'

test('plain arguments are sent as JSON, without trailing undefined ones', () => {
  const encoded = encodeArgs([1, undefined, 'a', undefined])
  assert.deepEqual(encoded, { args: [1, null, 'a'], files: [] })
  assert.deepEqual(toRequestBody(encoded), { body: '{"args":[1,null,"a"]}', contentType: 'application/json' })
})

test('a form is sent as entries, without the fields React adds', () => {
  const form = new FormData()
  form.append('$ACTION_ID_abc', '')
  form.append('title', 'Hello')
  form.append('tags', 'a')
  form.append('tags', 'b')
  assert.deepEqual(encodeArgs([null, form]).args, [null, { $form: [['title', 'Hello'], ['tags', 'a'], ['tags', 'b']] }])
})

test('files make the body multipart, and empty file inputs are dropped', async () => {
  const form = new FormData()
  form.append('avatar', new File(['hi'], 'me.txt', { type: 'text/plain' }))
  form.append('other', new File([], ''))
  const encoded = encodeArgs([form])
  assert.deepEqual(encoded.args, [{ $form: [['avatar', { $file: 0 }]] }])

  const { body, contentType } = toRequestBody(encoded)
  assert.equal(contentType, undefined)
  assert.equal(body.get('args'), '[{"$form":[["avatar",{"$file":0}]]}]')
  assert.equal(await body.get('file').text(), 'hi')
  assert.equal(body.get('file').name, 'me.txt')
})

test('a Set-Cookie header of ASP.NET Core is parsed', () => {
  assert.deepEqual(
    parseSetCookie('demo_session=CfDJ8%2Fabc; expires=Wed, 06 Jan 2027 10:00:00 GMT; path=/; secure; samesite=lax; httponly'),
    {
      name: 'demo_session',
      value: 'CfDJ8/abc',
      expires: new Date('2027-01-06T10:00:00Z'),
      path: '/',
      secure: true,
      sameSite: 'lax',
      httpOnly: true,
    },
  )
  assert.equal(parseSetCookie('nonsense'), null)
})
