import { expect, password, test, unique } from '../mms'

test('an administrator adds, finds, deactivates, reactivates and edits a user', async ({ as }) => {
  const mms = await as('admin')
  const { page, dialog, rows } = mms
  const id = unique()
  const name = 'QA User ' + id
  await mms.open('users/new', 'Add user')
  const secret = page.getByLabel('Password', { exact: true })
  await page.getByLabel('Full name').fill(name)
  await page.getByLabel('Email').fill('admin@mms.example')
  await secret.fill('short')
  await mms.button('Add user').click()
  await expect(secret).toBeFocused()
  await secret.fill(password)
  await page.getByRole('button', { name: 'Show password' }).click()
  await expect(secret).toHaveAttribute('type', 'text')
  await mms.button('Add user').click()
  await expect(page.locator('#email-error')).toContainText('Email already in use')
  await expect(page.getByLabel('Email')).toBeFocused()
  await page.getByLabel('Email').fill(`qa.${id}@mms.example`)
  await mms.button('Add user').click()
  await expect(page.getByText(name + ' can now sign in.')).toBeVisible()

  await mms.search('Search users').fill(name)
  await expect(page).toHaveURL(/search=/)
  await expect(rows).toHaveCount(1)
  await page.getByRole('button', { name: 'Deactivate ' + name }).click()
  await mms.confirm('Cancel')
  await expect(dialog).toHaveCount(0)
  await expect(rows.getByText('Active', { exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Deactivate ' + name }).click()
  await mms.confirm('Deactivate user')
  await expect(page.getByText(name + ' was deactivated.')).toBeVisible()
  await expect(rows.getByText('Inactive', { exact: true })).toBeVisible()

  await mms.rowTitles.click()
  await mms.heading('User details')
  await mms.button('Reactivate').click()
  await mms.confirm('Reactivate user')
  await expect(page.getByText(/was reactivated/)).toBeVisible()
  await expect(dialog).toHaveCount(0)

  await page.getByRole('link', { name: 'Edit user' }).click()
  await mms.heading('Edit user')
  await mms.button('Save changes').click()
  await expect(page.getByText(/No changes to save/)).toBeVisible()
  await page.getByRole('link', { name: 'Edit user' }).click()
  await page.getByLabel('Role').selectOption('Supervisor')
  await page.getByLabel('Phone number').fill('+962 79 000 0000')
  await mms.button('Save changes').click()
  await expect(page.getByText('User updated.')).toBeVisible()
  await expect(page.getByText('+962 79 000 0000')).toBeVisible()
})

test('the role filter shows only that role', async ({ as }) => {
  const mms = await as('admin')
  await mms.open('users?role=Supervisor')
  await expect(mms.rows.first()).toBeVisible()
  await mms.listReady()
  for (const row of await mms.rows.allInnerTexts()) expect(row).toContain('Supervisor')
})

test('the last administrator message is shown', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  await mms.open('users/1/edit', 'Edit user')
  await expect(page.locator('#password')).toHaveCount(0)
  // The seed has two administrators, so the answer is simulated. The API rule has its own test.
  await page.route('**/api/users/1', route => route.request().method() === 'PUT'
    ? route.fulfill({ status: 409, contentType: 'application/problem+json', body: '{"type":"urn:mms:last-administrator"}' })
    : route.continue())
  await page.getByLabel('Role').selectOption('Technician')
  await mms.button('Save changes').click()
  await expect(page.getByText(/Keep at least one active administrator/)).toBeVisible()
})
