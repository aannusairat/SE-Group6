import { expect, test, unique, type Mms } from '../mms'

test('administrators manage inventory and technicians use stock at the historical price', async ({ as }) => {
  const admin = await as('admin')
  const supervisor = await as('supervisor')
  const technician = await as('technician')
  const name = 'QA bearing ' + unique()

  await admin.open('spare-parts/new', 'Register spare part')
  await admin.page.getByLabel('Part name').fill(name)
  await admin.page.getByLabel('Unit price (JOD)').fill('2.125')
  await admin.page.getByLabel('Available quantity').fill('5')
  await admin.button('Register spare part').click()
  await expect(admin.page.getByText('Spare part registered.')).toBeVisible()
  const part = (await admin.api('spare-parts?search=' + encodeURIComponent(name))).body.items[0]
  expect(part.unitPrice).toBe(2.125)

  await supervisor.open('spare-parts?search=' + encodeURIComponent(name), 'Spare parts')
  await expect(supervisor.rows).toContainText('2.125 JOD')
  await expect(supervisor.page.getByRole('link', { name: 'Register spare part' })).toHaveCount(0)
  await technician.open('spare-parts', 'No access to this page')

  const orderId = await supervisor.addOrder(technician, 'QA bearing replacement ' + unique())
  await technician.open('work-orders/' + orderId)
  await technician.button('Start work').click()
  await technician.confirm('Start work')
  // The next page reads the order again, so the start must be saved first.
  await expect(technician.page.getByText(`Work order #${orderId} started.`)).toBeVisible()
  await technician.open('work-orders/' + orderId + '/complete', 'Complete work order #' + orderId)
  await technician.page.getByLabel('Maintenance details').fill('Replaced the bearing.')
  await technician.page.getByLabel('Additional repair cost (JOD)').fill('2')
  await technician.page.getByLabel('Quantity used for ' + name).fill('2')
  await technician.page.getByLabel('Was the equipment shut down?').selectOption('no')
  await technician.button('Complete work').click()
  await technician.confirm('Complete work order')
  await expect(technician.page.getByText(name, { exact: true })).toBeVisible()
  await expect(technician.page.getByText('2.125 JOD')).toHaveCount(0)

  const updated = await admin.api('spare-parts/' + part.sparePartId, 'PUT', {
    name, description: null, unitPrice: 3.5, stockQuantity: 3, expectedVersion: 2,
  })
  expect(updated.status).toBe(204)
  expect((await admin.api('spare-parts/' + part.sparePartId)).body.stockQuantity).toBe(3)
  await supervisor.open('work-orders/' + orderId)
  await expect(supervisor.page.getByText('2.125 JOD')).toBeVisible()
  await expect(supervisor.page.getByText('6.250 JOD')).toBeVisible()
})

async function addPart(admin: Mms, name: string, stockQuantity: number) {
  const { status, body } = await admin.api('spare-parts', 'POST', { name, description: null, unitPrice: 1.5, stockQuantity })
  expect(status).toBe(201)
  return body.sparePartId as number
}

/** Saves a part as another administrator, or a completion, would. */
async function changePart(admin: Mms, id: number, changes: object) {
  const { sparePartId, version, ...fields } = (await admin.api('spare-parts/' + id)).body
  expect((await admin.api('spare-parts/' + id, 'PUT', { ...fields, ...changes, expectedVersion: version })).status).toBe(204)
}

const stockOf = async (admin: Mms, id: number) => (await admin.api('spare-parts/' + id)).body.stockQuantity as number
const quantity = (mms: Mms, name: string) => mms.page.getByLabel('Quantity used for ' + name)
const partField = (mms: Mms, name: string) => mms.page.locator('label.field', { hasText: name })

/** Opens the completion form of a started order and fills everything except the parts. */
async function fillCompletion(supervisor: Mms, technician: Mms) {
  const id = await supervisor.addOrder(technician, 'QA stock ' + unique())
  expect((await technician.api(`work-orders/${id}/start`, 'POST', { expectedVersion: 1 })).status).toBe(204)
  const sent: string[] = []
  technician.page.on('request', request => { if (request.url().endsWith(`/work-orders/${id}/complete`)) sent.push(request.method()) })
  await technician.open(`work-orders/${id}/complete`, 'Complete work order #' + id)
  await technician.page.getByLabel('Maintenance details').fill('Typed details')
  await technician.page.getByLabel('Additional repair cost').fill('2.5')
  await technician.page.getByLabel('Was the equipment shut down?').selectOption('no')
  return { id, sent }
}

async function keepsEntries({ page }: Mms) {
  await expect(page.getByLabel('Maintenance details')).toHaveValue('Typed details')
  await expect(page.getByLabel('Additional repair cost')).toHaveValue('2.5')
  await expect(page.getByLabel('Was the equipment shut down?')).toHaveValue('no')
}

async function complete(technician: Mms) {
  await technician.button('Complete work').click()
  await technician.confirm('Complete work order')
}

test('a quantity above the stock is explained and never sent', async ({ as }) => {
  const [admin, supervisor, technician] = [await as('admin'), await as('supervisor'), await as('technician')]
  const name = 'QA short ' + unique()
  const part = await addPart(admin, name, 2)
  const { id, sent } = await fillCompletion(supervisor, technician)
  await quantity(technician, name).fill('5')
  await technician.button('Complete work').click()
  await expect(partField(technician, name)).toContainText('Only 2 available.')
  await expect(quantity(technician, name)).toBeFocused()
  await expect(quantity(technician, name)).toHaveAccessibleDescription(/Only 2 available/)
  await expect(quantity(technician, name)).toHaveValue('5')
  await expect(technician.dialog).toHaveCount(0)
  expect(sent).toEqual([])

  await quantity(technician, name).fill('2')
  await expect(partField(technician, name)).not.toContainText('Only 2 available.')
  await complete(technician)
  await technician.heading('Work order #' + id)
  expect(await stockOf(admin, part)).toBe(0)
})

test('changed stock is reloaded without losing or changing entries', async ({ as }) => {
  const [admin, supervisor, technician] = [await as('admin'), await as('supervisor'), await as('technician')]
  const [name, other] = ['QA changed ' + unique(), 'QA other ' + unique()]
  const [part, otherPart] = [await addPart(admin, name, 10), await addPart(admin, other, 4)]
  const { id, sent } = await fillCompletion(supervisor, technician)
  await quantity(technician, name).fill('3')
  await quantity(technician, other).fill('4')
  await changePart(admin, part, { stockQuantity: 1 })

  await complete(technician)
  await expect(technician.page.getByRole('alert')).toContainText('A spare part changed after the inventory was loaded. Nothing was saved.')
  await expect(technician.page.getByRole('alert')).toBeInViewport()
  await expect(technician.page.locator('h1')).toBeFocused()
  await expect(partField(technician, name)).toContainText('(1 available)')
  await expect(partField(technician, name)).toContainText('Only 1 available.')
  await keepsEntries(technician)
  await expect(quantity(technician, name)).toHaveValue('3')
  await expect(quantity(technician, other)).toHaveValue('4')
  // Nothing is sent again until the technician corrects the quantity and confirms.
  await expect(technician.dialog).toHaveCount(0)
  await technician.button('Complete work').click()
  await expect(quantity(technician, name)).toBeFocused()
  expect(sent).toEqual(['POST'])
  expect((await technician.api('work-orders/' + id)).body.status).toBe('InProgress')
  expect([await stockOf(admin, part), await stockOf(admin, otherPart)]).toEqual([1, 4])

  await quantity(technician, name).fill('1')
  await complete(technician)
  await technician.heading('Work order #' + id)
  expect(sent).toEqual(['POST', 'POST'])
  expect([await stockOf(admin, part), await stockOf(admin, otherPart)]).toEqual([0, 0])
})

test('the server decides when the form shows too much stock', async ({ as }) => {
  const [admin, supervisor, technician] = [await as('admin'), await as('supervisor'), await as('technician')]
  const name = 'QA server ' + unique()
  const part = await addPart(admin, name, 2)
  let changed = false
  await technician.page.route('**/api/spare-parts?*', async route => {
    if (changed) return route.continue()
    const response = await route.fetch()
    const page = await response.json()
    for (const item of page.items) if (item.sparePartId === part) { item.stockQuantity = 99; changed = true }
    await route.fulfill({ response, json: page })
  })
  const { id } = await fillCompletion(supervisor, technician)
  await expect(partField(technician, name)).toContainText('(99 available)')
  await quantity(technician, name).fill('5')
  await complete(technician)
  await expect(technician.page.getByRole('alert')).toContainText('There is not enough stock for the quantity you entered. Nothing was saved.')
  await expect(partField(technician, name)).toContainText('Only 2 available.')
  await expect(quantity(technician, name)).toHaveValue('5')
  await keepsEntries(technician)
  expect((await technician.api('work-orders/' + id)).body.status).toBe('InProgress')
  expect(await stockOf(admin, part)).toBe(2)
})

test('a failed inventory load can be repeated without losing entries', async ({ as }) => {
  const [admin, supervisor, technician] = [await as('admin'), await as('supervisor'), await as('technician')]
  const name = 'QA offline ' + unique()
  const part = await addPart(admin, name, 5)
  let offline = true
  await technician.page.route('**/api/spare-parts?*', route => offline ? route.abort() : route.continue())
  const { id, sent } = await fillCompletion(supervisor, technician)
  const retry = technician.page.getByRole('button', { name: 'Try again' })
  await expect(technician.button('Complete work')).toBeDisabled()
  offline = false
  await retry.click()
  await quantity(technician, name).fill('2')
  await keepsEntries(technician)

  // The reload after a refusal can fail too. The last list and the entries stay.
  await changePart(admin, part, { stockQuantity: 6 })
  offline = true
  await complete(technician)
  await expect(retry).toBeVisible()
  await expect(technician.button('Complete work')).toBeDisabled()
  await expect(quantity(technician, name)).toHaveValue('2')
  await keepsEntries(technician)
  offline = false
  await retry.click()
  await expect(partField(technician, name)).toContainText('(6 available)')
  await expect(quantity(technician, name)).toHaveValue('2')
  expect(sent).toEqual(['POST'])
  await complete(technician)
  await technician.heading('Work order #' + id)
  expect(await stockOf(admin, part)).toBe(4)
})

test('an unfinished or invalid quantity is refused and kept as typed', async ({ as }) => {
  const [admin, supervisor, technician] = [await as('admin'), await as('supervisor'), await as('technician')]
  const [name, other] = ['QA typed ' + unique(), 'QA valid ' + unique()]
  const [part, otherPart] = [await addPart(admin, name, 9), await addPart(admin, other, 9)]
  const { id, sent } = await fillCompletion(supervisor, technician)
  await quantity(technician, other).fill('1')
  const field = quantity(technician, name)
  for (const typed of ['2-', '-2', '1.5', '1e1', 'two', '']) {
    // Real key presses. An unfinished number must not become an empty value on the way.
    await field.press('Control+A')
    await field.press('Delete')
    await field.pressSequentially(typed)
    await technician.button('Complete work').click()
    await expect(partField(technician, name), typed).toContainText('Enter a whole number, or 0 if this part was not used.')
    await expect(field).toBeFocused()
    await expect(field).toHaveValue(typed)
    await expect(technician.dialog).toHaveCount(0)
  }
  await expect(quantity(technician, other)).toHaveValue('1')
  await keepsEntries(technician)
  expect(sent).toEqual([])
  expect([await stockOf(admin, part), await stockOf(admin, otherPart)]).toEqual([9, 9])

  // Pasted text can carry white space that Number() does not know.
  await field.fill(' 2\u0085')
  await expect(partField(technician, name)).not.toContainText('Enter a whole number')
  await complete(technician)
  await technician.heading('Work order #' + id)
  expect((await technician.api('work-orders/' + id)).body.usedParts).toHaveLength(2)
  expect([await stockOf(admin, part), await stockOf(admin, otherPart)]).toEqual([7, 8])
})

test('an entered part that is missing from the reloaded list is not left out', async ({ as }) => {
  const [admin, supervisor, technician] = [await as('admin'), await as('supervisor'), await as('technician')]
  const [name, other] = ['QA hidden ' + unique(), 'QA shown ' + unique()]
  const [part, otherPart] = [await addPart(admin, name, 5), await addPart(admin, other, 5)]
  const { id, sent } = await fillCompletion(supervisor, technician)
  await quantity(technician, name).fill('3')
  await quantity(technician, other).fill('1')
  // A part that is renamed between two page requests can appear on neither page.
  await changePart(admin, otherPart, { stockQuantity: 4 })
  await technician.page.route('**/api/spare-parts?*', async route => {
    const response = await route.fetch()
    const page = await response.json()
    page.items = page.items.filter((item: { sparePartId: number }) => item.sparePartId !== part)
    await route.fulfill({ response, json: page })
  }, { times: 1 })
  await complete(technician)
  await expect(partField(technician, other)).toContainText('(4 available)')
  await expect(quantity(technician, name)).toHaveCount(0)

  await technician.button('Complete work').click()
  const reason = technician.page.getByText('A part with an entered quantity is missing from this list.')
  await expect(reason).toBeInViewport()
  await expect(technician.dialog).toHaveCount(0)
  expect(sent).toEqual(['POST'])
  await technician.button('Try again').click()
  await expect(quantity(technician, name)).toHaveValue('3')
  await complete(technician)
  await technician.heading('Work order #' + id)
  expect([await stockOf(admin, part), await stockOf(admin, otherPart)]).toEqual([2, 3])
})

test('a competing spare part edit is compared before saving', async ({ as }) => {
  const admin = await as('admin')
  const { page } = admin
  const name = 'QA compare ' + unique()
  const id = await addPart(admin, name, 10)
  await admin.open(`spare-parts/${id}/edit`, 'Edit spare part')
  await page.getByLabel('Description').fill('My description')
  await changePart(admin, id, { unitPrice: 2.75, stockQuantity: 7 })
  await admin.button('Save changes').click()
  await admin.button('Compare with saved values').click()
  await expect(admin.button('Save changes')).toBeDisabled()
  const rows = page.locator('.compare tbody tr')
  await expect(rows).toHaveCount(2)
  await expect(rows.filter({ hasText: 'Description' })).toContainText('My description')
  await expect(rows.filter({ hasText: 'Unit price' })).toContainText('2.75')
  await admin.button('Keep my draft').click()
  await expect(page.getByLabel('Description')).toHaveValue('My description')
  // The stock was not edited here, so the draft must not undo the change of someone else.
  await expect(page.getByLabel('Available quantity')).toHaveValue('7')
  await admin.button('Save changes').click()
  await admin.heading(name)
  expect((await admin.api('spare-parts/' + id)).body).toMatchObject({ description: 'My description', unitPrice: 1.5, stockQuantity: 7, version: 3 })

  // An edited quantity stays in the draft and is part of the comparison.
  await admin.open(`spare-parts/${id}/edit`, 'Edit spare part')
  await page.getByLabel('Available quantity').fill('20')
  await changePart(admin, id, { stockQuantity: 6 })
  await admin.button('Save changes').click()
  await admin.button('Compare with saved values').click()
  await expect(rows).toHaveCount(1)
  await expect(rows).toContainText(/Available quantity\s*6\s*20/)
  await admin.button('Use saved values').click()
  await expect(page.getByLabel('Available quantity')).toHaveValue('6')
  await admin.button('Save changes').click()
  await expect(page.getByText('No changes to save.')).toBeVisible()
  expect((await admin.api('spare-parts/' + id)).body).toMatchObject({ stockQuantity: 6, version: 4 })

  await admin.open(`spare-parts/${id}/edit`, 'Edit spare part')
  await page.getByLabel('Available quantity').fill('20')
  await changePart(admin, id, { stockQuantity: 5 })
  await admin.button('Save changes').click()
  await admin.button('Compare with saved values').click()
  await admin.button('Keep my draft').click()
  await expect(page.getByLabel('Available quantity')).toHaveValue('20')
  await admin.button('Save changes').click()
  await admin.heading(name)
  expect((await admin.api('spare-parts/' + id)).body).toMatchObject({ stockQuantity: 20, version: 6 })
})

test('a slow spare part save does not move an administrator who has left', async ({ as }) => {
  const admin = await as('admin')
  const { page } = admin
  const id = await addPart(admin, 'QA late ' + unique(), 1)
  await admin.open(`spare-parts/${id}/edit`, 'Edit spare part')
  await page.getByLabel('Description').fill('Late')
  let release = () => {}
  const held = new Promise<void>(resolve => { release = resolve })
  await page.route('**/api/spare-parts/' + id, async route => {
    if (route.request().method() === 'PUT') await held
    await route.continue()
  })
  await admin.button('Save changes').click()
  await page.evaluate(() => { location.hash = '#users/new' })
  await admin.confirm('Discard changes')
  await admin.heading('Add user')
  await page.getByLabel('Full name').fill('Draft person')
  release()
  await expect(page.getByText(/QA late \w+ updated/)).toBeVisible()
  await expect(page).toHaveURL(/users\/new/)
  await expect(page.getByLabel('Full name')).toHaveValue('Draft person')
  await admin.button('Cancel').click()
  await expect(admin.dialog).toContainText('Discard unsaved changes?')
})

test('an empty inventory offers one way to register a part', async ({ as }) => {
  for (const [role, links] of [['admin', 1], ['supervisor', 0]] as const) {
    const mms = await as(role)
    await mms.page.route('**/api/spare-parts?*', route => route.fulfill({ json: { items: [], totalCount: 0 } }))
    await mms.open('spare-parts', 'Spare parts')
    await expect(mms.page.getByRole('heading', { name: 'No spare parts registered' })).toBeVisible()
    await expect(mms.page.getByRole('link', { name: 'Register spare part' })).toHaveCount(links)
  }
})
