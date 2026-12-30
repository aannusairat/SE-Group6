import { expect, test } from '../mms'

test('activity details open and return focus', async ({ as }) => {
  const mms = await as('admin')
  const { page, dialog } = mms
  await mms.open('activity')
  await expect(page.locator('thead th')).toHaveText(['Activity', 'Target', 'Performed by', 'Date'])
  // The oldest page does not move while other tests add events.
  await page.getByRole('combobox', { name: 'Activity' }).selectOption('UserDeactivated')
  await expect.poll(async () => (await page.locator('.activity-button').allInnerTexts())
    .every(text => text.includes('User deactivated'))).toBe(true)
  const event = page.locator('.activity-button').last()
  await event.click()
  await expect(dialog.getByText('Exact time (UTC)')).toBeVisible()
  await mms.noOverflow()
  await page.keyboard.press('Escape')
  await expect(dialog).toHaveCount(0)
  await expect(event).toBeFocused()
})

test('activity filters combine, validate and clear', async ({ as }) => {
  const mms = await as('admin')
  const { page, rows } = mms
  await mms.open('activity')
  const from = page.getByLabel('From')
  const to = page.getByLabel('To', { exact: true })
  const order = page.getByText(/start date must not be after/)
  await from.fill('2026-12-31')
  await to.fill('2026-12-01')
  await expect(order).toBeVisible()
  await to.fill('2027-01-02')
  await expect(order).toHaveCount(0)
  await page.getByRole('button', { name: 'Clear filters' }).first().click()
  await expect(page).not.toHaveURL(/\?/)
  await expect(from).toHaveValue('')

  await mms.search('Search target').fill('وحدة')
  await expect(page).toHaveURL(/search=/)
  await expect(rows.first()).toContainText('وحدة')
  await mms.search('Performed by').fill('Rana')
  await expect(page).toHaveURL(/actor=Rana/)
  await expect(page).toHaveURL(/search=/)
})
