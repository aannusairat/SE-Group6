import { expect, test, unique } from '../mms'

test('status totals filter the list', async ({ as }) => {
  const mms = await as('admin')
  await mms.open('equipment', 'Equipment')
  const metric = mms.page.locator('.metric', { hasText: 'Under maintenance' })
  await metric.click()
  await expect(mms.page).toHaveURL(/status=UnderMaintenance/)
  await expect(metric).toHaveAttribute('aria-pressed', 'true')
  // The value is blank until the totals load.
  const value = metric.locator('.metric-value')
  await expect(value).toHaveText(/^\d+$/)
  await expect.poll(() => mms.total()).toBe(Number(await value.innerText()))
  const list = await mms.api('equipment?status=UnderMaintenance&pageSize=1')
  expect(await mms.total()).toBe(list.body.totalCount)
})

test('page, page size and position are kept', async ({ as }) => {
  const mms = await as('admin')
  await mms.open('equipment', 'Equipment')
  const { page, rows, rowTitles } = mms
  await expect(rows).toHaveCount(10)
  await page.getByLabel('Rows per page').selectOption('25')
  await expect(rows).toHaveCount(25)
  await page.getByRole('button', { name: 'Page 2' }).click()
  await expect(page.locator('.pagination-range b').first()).toHaveText(/^26.50/)
  await mms.listReady()

  const first = await rowTitles.first().innerText()
  await rowTitles.first().click()
  await mms.backToList()
  await expect(page).toHaveURL(/page=2/)
  await expect(page).toHaveURL(/size=25/)
  await expect(rowTitles.first()).toHaveText(first)
  await page.reload()
  await expect(rowTitles.first()).toHaveText(first)

  await page.getByLabel('Rows per page').selectOption('50')
  await expect(rows).toHaveCount(50)
  await expect(page).not.toHaveURL(/page=/)
})

test('search replaces its own history entry and can be cleared', async ({ as }) => {
  const mms = await as('admin')
  await mms.open('equipment', 'Equipment')
  const { page, rows, rowTitles } = mms
  await rowTitles.first().click()
  await mms.backToList()
  await mms.search('Search equipment').fill('boiler')
  await expect(page).toHaveURL(/search=boiler/)
  await expect.poll(async () => (await rowTitles.allInnerTexts()).every(title => /boiler/i.test(title))).toBe(true)
  await page.goBack()
  await expect(page).toHaveURL(/equipment\/\d+$/)

  await mms.open('equipment?search=zzz')
  await expect(page.getByText('No equipment matches')).toBeVisible()
  await expect(page.locator('.list [role=status]').first()).toContainText('No equipment found.')
  await page.locator('.empty-state').getByRole('button', { name: 'Clear filters' }).click()
  await expect(rows).toHaveCount(10)
})

test('an administrator registers equipment', async ({ as }) => {
  const mms = await as('admin')
  await mms.open('equipment', 'Equipment')
  const { page } = mms
  const name = `QA ${unique()} مضخة`
  await page.getByRole('link', { name: 'Register equipment' }).first().click()
  await mms.heading('Register equipment')
  await mms.button('Register equipment').click()
  await expect(page.locator('.field-invalid')).toHaveCount(3)
  await expect(page.getByLabel('Equipment name')).toBeFocused()
  await expect(page.getByLabel('Equipment name')).toHaveAttribute('aria-invalid', 'true')

  await page.getByLabel('Equipment name').fill(name)
  const category = page.getByLabel('Category', { exact: true })
  await category.focus()
  await category.press('ArrowDown')
  const option = mms.suggestions.first()
  await expect(option).toBeVisible()
  const suggested = await option.locator('bdi').innerText()
  await category.press('ArrowDown')
  await category.press('Enter')
  await expect(category).toHaveValue(suggested)

  const hall = 'Hall ' + unique()
  await page.getByLabel('Location', { exact: true }).pressSequentially(hall)
  await page.getByRole('option', { name: /Use/ }).click()
  await expect(page.getByLabel('Location', { exact: true })).toHaveValue(hall)
  await mms.button('Register equipment').click()
  await expect(page.getByText(/Equipment registered with asset tag EQP-/)).toBeVisible()
  await mms.heading(name)
  await expect(page.getByText(hall)).toBeVisible()

  await page.goBack()
  await mms.heading('Equipment')
  await expect(page).not.toHaveURL(/new/)
})

test('saving unchanged equipment writes nothing', async ({ as }) => {
  const mms = await as('admin')
  const id = await mms.addEquipment('QA same ' + unique())
  const before = (await mms.api('equipment/' + id)).body.version
  await mms.open(`equipment/${id}/edit`, 'Edit equipment')
  await mms.button('Save changes').click()
  await expect(mms.page.getByText(/No changes to save/)).toBeVisible()
  expect((await mms.api('equipment/' + id)).body.version).toBe(before)
})

test('a competing save can be compared, taken or overwritten', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  const id = await mms.addEquipment('QA conflict ' + unique())
  await mms.open(`equipment/${id}/edit`, 'Edit equipment')
  const compare = async () => {
    await page.getByLabel('Manufacturer').fill('Draft Co')
    await mms.button('Save changes').click()
    await page.getByRole('button', { name: 'Compare with saved values' }).click()
  }

  await mms.changeEquipment(id, { model: 'M-one' })
  await compare()
  await expect(page.locator('.compare')).toContainText('M-one')
  await expect(page.locator('.compare')).toContainText('Draft Co')
  await mms.noOverflow()
  await page.getByRole('button', { name: 'Use saved values' }).click()
  await expect(page.getByLabel('Model')).toHaveValue('M-one')
  await expect(page.getByLabel('Manufacturer')).toHaveValue('')

  await mms.changeEquipment(id, { model: 'M-two' })
  await compare()
  await page.getByRole('button', { name: 'Keep my draft' }).click()
  await mms.button('Save changes').click()
  await expect(page.getByText(/EQP-\d+ updated/)).toBeVisible()
  expect((await mms.api('equipment/' + id)).body).toMatchObject({ manufacturer: 'Draft Co', model: 'M-one' })
})

test('unsaved changes are guarded on every way out', async ({ as }) => {
  const mms = await as('admin')
  const { page, dialog } = mms
  const name = 'QA guard ' + unique()
  const id = await mms.addEquipment(name)
  await mms.open('equipment/' + id, name)
  await page.getByRole('link', { name: 'Edit equipment' }).click()
  await mms.heading('Edit equipment')
  const model = page.getByLabel('Model')
  await model.fill('draft')

  await mms.backToList()
  await mms.confirm('Keep editing')
  await expect(dialog).toHaveCount(0)
  await expect(model).toHaveValue('draft')

  await page.goBack()
  await expect(dialog).toBeVisible()
  await expect(page).toHaveURL(/edit/)
  await page.keyboard.press('Escape')
  await expect(dialog).toHaveCount(0)

  await mms.signOut()
  await expect(dialog).toContainText('Discard unsaved changes?')
  await mms.confirm('Keep editing')

  const warning = page.waitForEvent('dialog')
  const reload = page.reload()
  const native = await warning
  expect(native.type()).toBe('beforeunload')
  await native.accept()
  await reload

  await mms.heading('Edit equipment')
  await model.fill('draft')
  await mms.button('Cancel').click()
  await mms.confirm('Discard changes')
  await mms.heading(name)
})
