import { existsSync } from 'node:fs'
import { emailOf, expect, Mms, password, sessionFile, type Role } from '../mms'
import { test } from '@playwright/test'

// Signs in once for each role. A session that is still valid is used again, because MMS limits sign-in attempts.
for (const role of ['admin', 'supervisor', 'technician'] satisfies Role[]) {
  test('sign in as ' + role, async ({ browser, request }) => {
    await expect(async () => expect((await request.get('/api/health')).ok()).toBe(true)).toPass({ timeout: 45_000 })
    const file = sessionFile(role)
    const context = await browser.newContext({ storageState: existsSync(file) ? file : undefined })
    const mms = new Mms(await context.newPage())
    await mms.page.goto('/')
    await expect(mms.page.locator('h1')).toBeVisible()
    const { status, body } = await mms.api('auth/me')
    if (status !== 200 || body.email !== emailOf(role)) {
      await mms.page.getByLabel('Email').fill(emailOf(role))
      await mms.page.getByLabel('Password', { exact: true }).fill(password)
      await mms.button('Sign in').click()
    }
    await expect(mms.page.locator('.content h1')).toBeVisible()
    await context.storageState({ path: file })
    await context.close()
  })
}
