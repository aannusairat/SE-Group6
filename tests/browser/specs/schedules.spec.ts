import { expect, test, unique } from '../mms'

const missingTask = 'Current schedule task. The original was not recorded.'

test('a supervisor plans work and a technician receives it', async ({ as }) => {
  const mms = await as('supervisor')
  const technician = await as('technician')
  const { page, dialog } = mms
  const task = 'QA plan ' + unique() + ' تشحيم'
  await mms.open('schedules/new', 'Add schedule')
  await mms.button('Add schedule').click()
  await expect(page.locator('.field-invalid')).toHaveCount(4)
  await mms.pickEquipment('EQP-000003')
  await page.getByLabel('Maintenance task').fill(task)
  await page.getByLabel('Days between maintenance').fill('0')
  await page.getByLabel('Next due date').fill('2027-01-31')
  await mms.button('Add schedule').click()
  await expect(page.locator('#intervalDays-error')).toContainText('whole number of days from 1 to 3650')
  await page.getByLabel('Days between maintenance').fill('30')
  await mms.button('Add schedule').click()
  await expect(page.getByText(/Schedule #\d+ added/)).toBeVisible()
  const id = Number(page.url().match(/schedules\/(\d+)/)![1])
  await expect(page.getByText('31 Jan 2027')).toBeVisible()
  await expect(page.getByText('Every 30 days')).toBeVisible()

  await mms.button('Create work order').click()
  await expect(dialog).toContainText('31 Jan 2027')
  await expect(dialog).toContainText('02 Mar 2027')
  await mms.confirm('Create work order')
  await expect(dialog.getByText('Choose a technician.')).toBeVisible()
  const { userId } = (await technician.api('auth/me')).body
  await dialog.getByLabel('Technician').selectOption(String(userId))
  await mms.confirm('Create work order')
  await expect(page.getByText(`Work order created for schedule #${id}.`)).toBeVisible()
  await expect(page.locator('h1')).toBeFocused()
  await expect(page.getByText('02 Mar 2027')).toBeVisible()
  await page.getByRole('link', { name: /^Work order #/ }).click()
  await expect(page.getByRole('heading', { name: 'Scheduled task' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Schedule #' + id })).toBeVisible()

  await technician.open('work-orders?search=' + encodeURIComponent(task))
  await expect(technician.rows).toHaveCount(1)
  await expect(technician.rows).toContainText('Preventive')
  await technician.rowTitles.click()
  await expect(technician.page.getByText('31 Jan 2027')).toBeVisible()
  await expect(technician.page.getByRole('link', { name: /^Schedule/ })).toHaveCount(0)
  await technician.button('Start work').click()
  await technician.confirm('Start work')
  await expect(technician.page.getByRole('link', { name: 'Complete work' })).toBeVisible()
})

test('overdue schedules come first and leave the plan when deactivated', async ({ as }) => {
  const mms = await as('supervisor')
  const { page, dialog, rows } = mms
  const task = 'QA overdue ' + unique()
  const id = await mms.addSchedule(task, '2026-01-01')
  await mms.open('schedules?status=Overdue&search=' + encodeURIComponent(task))
  await expect(rows).toHaveCount(1)
  await expect(rows).toContainText('Overdue')

  await mms.open(`schedules/${id}/edit`, 'Edit schedule')
  await expect(page.getByLabel('Equipment', { exact: true })).toHaveCount(0)
  await mms.button('Save changes').click()
  await expect(page.getByText(/No changes to save/)).toBeVisible()
  await mms.open(`schedules/${id}/edit`, 'Edit schedule')
  await page.getByLabel('Schedule status').selectOption('Inactive')
  await mms.button('Save changes').click()
  await expect(dialog).toContainText('Work orders that already exist stay open')
  await mms.confirm('Cancel')
  expect((await mms.api('schedules/' + id)).body.isActive).toBe(true)
  await mms.button('Save changes').click()
  await mms.confirm('Deactivate schedule')
  await expect(page.getByText(`Schedule #${id} updated.`)).toBeVisible()
  await expect(page.locator('.page-title').getByText('Inactive')).toBeVisible()
  await expect(mms.button('Create work order')).toHaveCount(0)
})

test('a competing edit is compared and a used due date is refused', async ({ as }) => {
  const mms = await as('supervisor')
  const technician = await as('technician')
  const { page } = mms
  const task = 'QA conflict ' + unique()
  const id = await mms.addSchedule(task, '2027-05-01')
  await mms.open(`schedules/${id}/edit`, 'Edit schedule')
  await page.getByLabel('Days between maintenance').fill('45')
  const technicianId = (await technician.api('auth/me')).body.userId
  expect((await mms.api(`schedules/${id}/work-order`, 'POST',
    { expectedVersion: 1, expectedDueDate: '2027-05-01', technicianId, priority: 'Low' })).status).toBe(200)
  await mms.button('Save changes').click()
  await page.getByRole('button', { name: 'Compare with saved values' }).click()
  await expect(page.locator('.compare')).toContainText('2027-05-31')
  await page.getByRole('button', { name: 'Keep my draft' }).click()
  // The draft still holds the date that now has an order.
  await mms.button('Save changes').click()
  await expect(page.locator('#nextDueDate-error')).toContainText('already has a work order')
  await expect(page.getByLabel('Next due date')).toBeFocused()
  await page.getByLabel('Next due date').fill('2027-05-31')
  await mms.button('Save changes').click()
  await expect(page.getByText('Every 45 days')).toBeVisible()
})

test('a schedule that passed the last allowed date can still be edited', async ({ as }) => {
  const mms = await as('supervisor')
  const technician = await as('technician')
  const { page } = mms
  const id = await mms.addSchedule('QA limit ' + unique(), '2100-12-31')
  const technicianId = (await technician.api('auth/me')).body.userId
  expect((await mms.api(`schedules/${id}/work-order`, 'POST',
    { expectedVersion: 1, expectedDueDate: '2100-12-31', technicianId, priority: 'Low' })).status).toBe(200)

  await mms.open(`schedules/${id}/edit`, 'Edit schedule')
  const date = page.getByLabel('Next due date')
  await expect(date).toHaveValue('2101-01-30')
  await date.fill('2101-01-31')
  await mms.button('Save changes').click()
  await expect(page.locator('#nextDueDate-error')).toContainText('Use a date from 2000 to 2100.')
  await expect(date).toBeFocused()
  expect((await mms.api('schedules/' + id)).body.version).toBe(2)

  await date.fill('2101-01-30')
  await expect(page.locator('#nextDueDate-error')).toBeEmpty()
  await page.getByLabel('Days between maintenance').fill('45')
  await page.getByLabel('Schedule status').selectOption('Inactive')
  await mms.button('Save changes').click()
  await mms.confirm('Deactivate schedule')
  await expect(page.getByText(`Schedule #${id} updated.`)).toBeVisible()
  expect((await mms.api('schedules/' + id)).body).toMatchObject({ nextDueDate: '2101-01-30', intervalDays: 45, isActive: false })
})

test('a lost answer to preventive order creation is checked first', async ({ as }) => {
  const mms = await as('supervisor')
  const { page, dialog } = mms
  const id = await mms.addSchedule('QA lost plan ' + unique(), '2027-06-01')
  await mms.open('schedules/' + id, 'Schedule #' + id)
  await mms.button('Create work order').click()
  const choice = dialog.getByLabel('Technician')
  await expect(choice.locator('option').nth(1)).toBeAttached()
  await choice.selectOption({ index: 1 })
  await page.route(`**/api/schedules/${id}/work-order`, route => route.abort(), { times: 1 })
  await mms.confirm('Create work order')
  await expect(dialog.getByText(/This action was not saved. The due date is unchanged/)).toBeVisible()
  await page.route(`**/api/schedules/${id}/work-order`, async route => { await route.fetch(); await route.abort() }, { times: 1 })
  await mms.confirm('Create work order')
  await expect(page.getByText(/Its latest work order is #\d+/)).toBeVisible()
  await expect(page.getByText('01 Jul 2027')).toBeVisible()
})

test('an order keeps its task when the schedule is edited', async ({ as }) => {
  const mms = await as('supervisor')
  const technician = await as('technician')
  const task = 'QA original ' + unique() + ' تشحيم'
  const id = await mms.addSchedule(task, '2027-05-01')
  const technicianId = (await technician.api('auth/me')).body.userId
  const { workOrderId } = (await mms.api(`schedules/${id}/work-order`, 'POST',
    { expectedVersion: 1, expectedDueDate: '2027-05-01', technicianId, priority: 'Low' })).body
  await mms.open(`schedules/${id}/edit`, 'Edit schedule')
  await expect(mms.page.getByLabel('Maintenance task')).toHaveAccessibleDescription(/Work orders already created from this schedule keep their saved task\./)
  await mms.page.getByLabel('Maintenance task').fill('QA replaced')
  await mms.button('Save changes').click()
  await expect(mms.page.getByText(`Schedule #${id} updated.`)).toBeVisible()
  for (const user of [mms, technician]) {
    await user.open('work-orders?search=' + encodeURIComponent(task))
    await expect(user.rows).toHaveCount(1)
    await expect(user.rows).toContainText(task)
    await user.open('work-orders/' + workOrderId, 'Work order #' + workOrderId)
    await expect(user.page.getByText(task)).toBeVisible()
    await expect(user.page.getByText(missingTask)).toHaveCount(0)
  }
})

// MMS always saves the task, so the answer of an order from before the upgrade is simulated.
test('an order without its original task says so', async ({ as }) => {
  const mms = await as('technician')
  await mms.page.route(/\/api\/work-orders(\/\d+)?(\?.*)?$/, async route => {
    const response = await route.fetch()
    const body = await response.json()
    for (const item of body.items ?? [body]) item.originalTaskMissing = item.source === 'Preventive'
    await route.fulfill({ response, json: body })
  })
  await mms.page.reload() // The list is the first page of a technician, so it was already loaded.
  await mms.heading('My work orders')
  const preventive = mms.rows.filter({ hasText: 'Preventive' })
  await expect(preventive.first()).toContainText(missingTask)
  await expect(mms.rows.filter({ hasText: 'Corrective' }).first()).not.toContainText(missingTask)
  await mms.noOverflow()
  await preventive.first().locator('.row-title').click()
  await expect(mms.page.getByRole('heading', { name: 'Scheduled task' })).toBeVisible()
  await expect(mms.page.getByText(missingTask)).toBeVisible()
})

test('schedule totals filter the list', async ({ as }) => {
  const mms = await as('supervisor')
  await mms.open('schedules', 'Preventive maintenance')
  await mms.page.locator('.metric', { hasText: 'Upcoming' }).click()
  await expect(mms.page).toHaveURL(/status=Upcoming/)
  await mms.listReady()
  for (const row of await mms.rows.allInnerTexts()) expect(row).toContain('Upcoming')
  const { total, overdue, upcoming, inactive } = (await mms.api('schedules/summary')).body
  expect(total).toBe(overdue + upcoming + inactive)
})

test('a supervisor creates a work order from the schedule list', async ({ as }) => {
  const mms = await as('supervisor')
  const technician = await as('technician')
  const { page, dialog, rows } = mms
  const task = 'QA quick plan ' + unique()
  const id = await mms.addSchedule(task, '2027-01-31')
  await mms.open('schedules?search=' + encodeURIComponent(task))
  const create = page.getByRole('button', { name: 'Create work order for schedule ' + id })
  await create.click()
  await expect(dialog).toContainText('31 Jan 2027')
  await expect(dialog).toContainText('02 Mar 2027')
  await mms.confirm('Create work order')
  await expect(dialog.getByText('Choose a technician.')).toBeVisible()
  await dialog.getByLabel('Technician').selectOption(String((await technician.api('auth/me')).body.userId))
  await mms.confirm('Create work order')
  await expect(page.getByText(`Work order created for schedule #${id}.`)).toBeVisible()
  await expect(rows).toContainText('02 Mar 2027')
  await expect(page.getByLabel('Schedule list')).toBeFocused()

  // An inactive schedule creates no work order.
  const { version } = (await mms.api('schedules/' + id)).body
  expect((await mms.api('schedules/' + id, 'PUT', { expectedVersion: version, task, intervalDays: 30, nextDueDate: '2027-03-02', isActive: false })).status).toBe(204)
  await page.reload()
  await expect(rows).toContainText('Inactive')
  await expect(create).toHaveCount(0)
})
