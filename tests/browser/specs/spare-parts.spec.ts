import { expect, test, unique } from '../mms'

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
