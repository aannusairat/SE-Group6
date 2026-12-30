import { expect, test } from '../mms'

test('a list shows loading, failure and recovery', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  let release = () => {}
  const held = new Promise<void>(resolve => { release = resolve })
  let failing = true
  await page.route('**/api/users?*', async route => {
    if (!failing) return route.continue()
    await held
    await route.fulfill({ status: 500, body: '' }).catch(() => {}) // React cancels the first request in development.
  })
  await mms.open('users')
  await expect(page.locator('.skeleton').first()).toBeVisible()
  release()
  await expect(page.getByText('The service is unavailable. Try again.')).toBeVisible()
  failing = false
  await mms.button('Try again').click()
  await expect(mms.rows.first()).toBeVisible()
  await page.unrouteAll({ behavior: 'ignoreErrors' })
})

test('an unreachable service and an ended session are explained', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  await page.route('**/api/activity?*', route => route.abort())
  await mms.open('activity')
  await expect(page.getByText(/Unable to reach MMS/)).toBeVisible()
  await page.unroute('**/api/activity?*')
  await page.route('**/api/users?*', route => route.fulfill({ status: 401, body: '' }))
  await mms.open('users')
  await expect(page.getByText('Your session has ended. Sign in again.')).toBeVisible()
})

test('invalid record addresses do not exist', async ({ as }) => {
  const mms = await as('admin')
  for (const route of ['equipment/999999', 'equipment/summary', 'equipment/0', 'users/summary', 'users/1e3', 'users/abc']) {
    await mms.open(route)
    await expect(mms.page.getByText(/does not exist/)).toBeVisible()
    await mms.open('equipment', 'Equipment')
  }
})
