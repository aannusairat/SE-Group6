import type { Mms } from '../mms'
import { expect, test, unique } from '../mms'

// Regression tests for the findings of the independent Batch 5 review.

/** Holds the next save of one equipment record until the returned function is called. */
async function holdSave({ page }: Mms, id: number) {
  let release = () => {}
  const held = new Promise<void>(resolve => { release = resolve })
  await page.route('**/api/equipment/' + id, async route => {
    if (route.request().method() === 'PUT') await held
    await route.continue()
  })
  return release
}

test('a slow save does not move a user who has left the form', async ({ as }) => {
  const mms = await as('admin')
  const { page, dialog } = mms
  const id = await mms.addEquipment('QA slow ' + unique())
  await mms.open(`equipment/${id}/edit`, 'Edit equipment')
  await page.getByLabel('Model').fill('slow')
  const release = await holdSave(mms, id)
  await mms.button('Save changes').click()
  await page.evaluate(() => { location.hash = '#users/new' })
  await mms.confirm('Discard changes')
  await mms.heading('Add user')
  await page.getByLabel('Full name').fill('Draft person')
  release()
  await expect(page.getByText(/EQP-\d+ updated/)).toBeVisible()
  await expect(page).toHaveURL(/users\/new/)
  await expect(page.getByLabel('Full name')).toHaveValue('Draft person')
  await mms.button('Cancel').click()
  await expect(dialog).toContainText('Discard unsaved changes?')
})

test('a completed save closes the open discard question', async ({ as }) => {
  const mms = await as('admin')
  const name = 'QA question ' + unique()
  const id = await mms.addEquipment(name)
  await mms.open(`equipment/${id}/edit`, 'Edit equipment')
  await mms.page.getByLabel('Model').fill('slow')
  const release = await holdSave(mms, id)
  await mms.button('Save changes').click()
  await mms.page.evaluate(() => { location.hash = '#users' })
  await expect(mms.dialog).toBeVisible()
  release()
  await mms.heading(name)
  await expect(mms.dialog).toHaveCount(0)
})

test('an incomplete date is not saved as an empty date', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  const name = 'QA date ' + unique()
  const id = await mms.addEquipment(name)
  await mms.open(`equipment/${id}/edit`, 'Edit equipment')
  const date = page.getByLabel('Installation date')
  await date.focus()
  await page.keyboard.press('Delete')
  await mms.button('Save changes').click()
  await expect(page.getByText('Enter a complete date or clear it.')).toBeVisible()
  expect((await mms.api('equipment/' + id)).body.installationDate).toBe('2020-05-06')
  await date.fill('2021-01-02')
  await expect(page.getByText('Enter a complete date')).toHaveCount(0)
  await mms.button('Save changes').click()
  await mms.heading(name)
})

test('a status change keeps the draft after a competing edit', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  const id = unique()
  const user = await mms.addUser('QA draft ' + id, `draft.${id}@mms.example`)
  await mms.open(`users/${user.userId}/edit`, 'Edit user')
  const draft = page.getByLabel('Specialization')
  await draft.fill('Draft spec')
  expect((await mms.api('users/' + user.userId, 'PUT', {
    fullName: user.fullName, email: user.email, role: user.role, phoneNumber: '+962 1', expectedVersion: user.version,
  })).status).toBe(204)
  await mms.button('Deactivate').click()
  await mms.confirm('Deactivate user')
  await page.getByRole('button', { name: 'Compare with saved values' }).click()
  await expect(draft).toHaveValue('Draft spec')
  await page.getByRole('button', { name: 'Keep my draft' }).click()
  await mms.button('Deactivate').click()
  await mms.confirm('Deactivate user')
  await expect(mms.button('Reactivate')).toBeVisible()
  await expect(draft).toHaveValue('Draft spec')
  await mms.button('Save changes').click()
  await expect(page.getByText('User updated.')).toBeVisible()
})

test('focus stays in the list after its controls disappear', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  await mms.open('equipment?status=OutOfService')
  await page.getByRole('button', { name: 'Clear filters' }).click()
  await expect(page.getByLabel('Equipment list')).toBeFocused()

  const id = unique()
  await mms.addUser('QA focus ' + id, `focus.${id}@mms.example`)
  await mms.open(`users?active=true&search=focus.${id}`)
  await page.getByRole('button', { name: /^Deactivate QA focus/ }).click()
  await mms.confirm('Deactivate user')
  await expect(page.getByText('No users match')).toBeVisible()
  await expect(page.getByLabel('User list')).toBeFocused()

  if (!mms.compact) return
  await page.getByRole('button', { name: 'Open navigation' }).click()
  await mms.dialog.getByRole('link', { name: 'Facility' }).click()
  await mms.heading('Facility')
  await expect(page.locator('h1')).toBeFocused()
})

test('a failed sign-out keeps the draft guarded', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  await mms.open('facility/edit', 'Edit facility')
  await page.getByLabel('Facility name').fill('Draft name')
  await page.route('**/api/auth/logout', route => route.fulfill({ status: 500, body: '' }))
  await mms.signOut()
  await mms.confirm('Discard changes')
  await expect(page.getByText(/Sign-out failed/)).toBeVisible()
  await mms.button('Cancel').click()
  await expect(mms.dialog).toContainText('Discard unsaved changes?')
})

test('new results clear the highlighted equipment', async ({ as }) => {
  const mms = await as('technician')
  const { page } = mms
  await mms.open('requests/new', 'Submit maintenance request')
  const field = page.getByLabel('Equipment', { exact: true })
  await field.fill('Belt conveyor 1')
  await expect(mms.suggestions).toHaveCount(1)

  let release = () => {}
  const held = new Promise<void>(resolve => { release = resolve })
  await page.route('**/api/equipment/options?*', async route => { await held; await route.continue() })
  await field.fill('Air compressor 1')
  // The old results are still on screen, so the next key marks one of them.
  await field.press('ArrowDown')
  const marked = page.locator('[role=option][aria-selected=true]')
  await expect(marked).toContainText('Belt conveyor 1')
  release()
  await expect(mms.suggestions.first()).toContainText('Air compressor 1')
  await expect(marked).toHaveCount(0)
})
