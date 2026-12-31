import { emailOf, expect, password, test } from '../mms'

test('the sign-in page shows the wordmark and product name', async ({ as }) => {
  const { page } = await as()
  await expect(page).toHaveTitle('Sign in | MMS')
  await expect(page.locator('.entry-side .wordmark')).toHaveText('MMS')
  await expect(page.getByText('Maintenance Management System', { exact: true })).toBeVisible()
  await expect(page.locator('.entry-gauge')).toHaveAttribute('aria-hidden', 'true')
  // Only the wordmark, the product name and one sentence are read before the form.
  await expect(page.locator('.entry-side svg')).toHaveCount(1)
})

test('empty fields and a refused sign-in are explained', async ({ as }) => {
  const mms = await as()
  const { page } = mms
  await mms.button('Sign in').click()
  await expect(page.locator('.field-invalid')).toHaveCount(2)
  await expect(page.getByLabel('Email')).toBeFocused()
  // Simulated, so the test does not use the limited sign-in attempts.
  await page.route('**/api/auth/login', route => route.fulfill({ status: 401, body: '' }), { times: 1 })
  await page.getByLabel('Email').fill(emailOf('admin'))
  await page.getByLabel('Password', { exact: true }).fill('not-the-password')
  await mms.button('Sign in').click()
  await expect(page.getByText('Invalid email or password.')).toBeVisible()
})

test('a sign-in without a stored session leaves the form usable', async ({ as }) => {
  const mms = await as()
  const { page } = mms
  await page.route('**/api/auth/login', route => route.fulfill({ status: 204, body: '' }))
  await page.getByLabel('Email').fill(emailOf('admin'))
  await page.getByLabel('Password', { exact: true }).fill(password)
  await mms.button('Sign in').click()
  await expect(page.getByText('Your session has ended')).toBeVisible()
  await expect(mms.button('Sign in')).toBeEnabled()
})
