import { expect, password, test, unique } from '../mms'

test('a user changes the password, signs in again and signs out', async ({ as }) => {
  const admin = await as('admin')
  const email = `pw.${unique()}@mms.example`
  await admin.addUser('Password check', email)

  const mms = await as()
  const { page } = mms
  const signIn = async (secret: string) => {
    await page.getByLabel('Email').fill(email)
    await page.getByLabel('Password', { exact: true }).fill(secret)
    await mms.button('Sign in').click()
  }
  const change = async (current: string, next: string, again: string) => {
    await page.getByLabel('Current password', { exact: true }).fill(current)
    await page.getByLabel('New password', { exact: true }).fill(next)
    await page.getByLabel('Confirm new password', { exact: true }).fill(again)
    await mms.button('Change password').click()
  }

  await signIn(password)
  await mms.heading('My maintenance requests')
  await mms.open('account/password', 'Change password')
  await change(password, password + 'x', password + 'y')
  await expect(page.getByText('This does not match the new password.')).toBeVisible()
  await change('wrong-password-1', password + 'x', password + 'x')
  await expect(page.getByText('Current password is incorrect.')).toBeVisible()
  await expect(page.getByLabel('Current password', { exact: true })).toBeFocused()
  await change(password, password + 'x', password + 'x')
  await expect(page.getByText(/Password changed. Sign in again/)).toBeVisible()

  await signIn(password + 'x')
  await expect(page.locator('.content h1')).toBeVisible()
  await mms.signOut()
  await expect(page.getByText('You have signed out.')).toBeVisible()
  expect((await mms.api('auth/me')).status).toBe(401)
})
