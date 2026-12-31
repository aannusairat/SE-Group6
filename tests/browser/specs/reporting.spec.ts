import { expect, test, unique, type Mms } from '../mms'

/** Completes a work order with a shutdown of 90 minutes and an additional cost of 12.500 JOD. */
async function completedOrder(supervisor: Mms, technician: Mms, details: string) {
  const id = await supervisor.addOrder(technician, 'QA private fault ' + unique())
  expect((await technician.api(`work-orders/${id}/start`, 'POST', { expectedVersion: 1 })).status).toBe(204)
  const end = Date.now() - 60_000
  expect((await technician.api(`work-orders/${id}/complete`, 'POST', {
    expectedVersion: 2, maintenanceDescription: details, otherCost: 12.5,
    downtimeStart: new Date(end - 90 * 60_000).toISOString(), downtimeEnd: new Date(end).toISOString(),
  })).status).toBe(204)
  return id
}

test('completed work appears in the equipment history with the details of each role', async ({ as }) => {
  const supervisor = await as('supervisor')
  const technician = await as('technician')
  const details = 'QA history ' + unique() + ' تم الإصلاح'
  const id = await completedOrder(supervisor, technician, details)

  await supervisor.open('equipment/3')
  const history = (mms: Mms) => mms.page.getByRole('region', { name: 'Maintenance history' })
  const row = (mms: Mms) => history(mms).locator('tbody tr', { hasText: details })
  await expect(row(supervisor)).toContainText('Corrective')
  await expect(row(supervisor)).toContainText('1 h 30 min')
  await expect(row(supervisor)).toContainText('12.500 JOD')

  await technician.open('equipment/3')
  await expect(row(technician)).toContainText('1 h 30 min')
  await expect(history(technician)).not.toContainText('JOD')
  await expect(history(technician).locator('tbody a')).toHaveCount(0)

  await supervisor.page.getByRole('link', { name: details }).click()
  await supervisor.heading('Work order #' + id)
})

test('equipment without completed work has an empty history', async ({ as }) => {
  const mms = await as('admin')
  const id = await mms.addEquipment('QA no history ' + unique())
  await mms.open('equipment/' + id)
  await expect(mms.page.getByRole('heading', { name: 'No completed maintenance yet' })).toBeVisible()
})

test('the dashboard totals open the filtered lists for a supervisor', async ({ as }) => {
  const mms = await as('supervisor')
  const { page } = mms
  await mms.open('dashboard', 'Dashboard')
  await page.getByRole('group', { name: 'Maintenance requests' }).getByRole('link', { name: /Pending/ }).click()
  await mms.heading('Maintenance requests')
  await expect(page).toHaveURL(/requests\?status=Pending/)
  await page.goBack()
  await mms.heading('Dashboard')
  await page.getByRole('link', { name: 'Reports' }).last().click()
  await mms.heading('Reports')
})

test('an administrator reads the totals without links to closed lists', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  await mms.open('dashboard', 'Dashboard')
  await expect(page.getByRole('group', { name: 'Equipment' }).getByRole('link')).toHaveCount(3)
  for (const name of ['Maintenance requests', 'Work orders', 'Preventive maintenance']) {
    await expect(page.getByRole('group', { name })).toBeVisible()
    await expect(page.getByRole('group', { name }).getByRole('link')).toHaveCount(0)
  }
  await expect(page.locator('.brief a')).toHaveCount(0)
})

test('the dashboard shows the newest sensor alerts and opens them', async ({ as }) => {
  for (const role of ['admin', 'supervisor'] as const) {
    const mms = await as(role)
    const { page } = mms
    await mms.open('dashboard', 'Dashboard')
    const panel = page.locator('.panel', { has: page.getByRole('heading', { name: 'Latest sensor alerts' }) })
    await expect(panel.locator('.brief li')).toHaveCount(5)
    await expect(panel.locator('.brief li').first()).toContainText(/exceeded the threshold of/)
    await panel.getByRole('link', { name: 'View alerts' }).click()
    await mms.heading('Sensor monitoring')
    await expect(page).toHaveURL(/monitoring\?status=Exceeded/)
    await mms.listReady()
    await expect(mms.rows).toHaveCount(10)
  }
})

test('the report keeps corrective and preventive figures apart', async ({ as }) => {
  const supervisor = await as('supervisor')
  const technician = await as('technician')
  await completedOrder(supervisor, technician, 'QA report ' + unique())
  const { body } = await supervisor.api('reports')
  expect(body.corrective.downtimeSeconds).toBeGreaterThanOrEqual(5400)
  expect(body.corrective.totalCost).toBeGreaterThanOrEqual(12.5)

  await supervisor.open('reports', 'Reports')
  const table = supervisor.page.getByRole('table', { name: 'Downtime and cost by type of work' })
  await expect(table.locator('tbody tr')).toHaveCount(2)
  await expect(table.locator('tbody tr').first()).toContainText('Corrective')
  await expect(table.locator('tbody tr').last()).toContainText('Preventive')
  await expect(supervisor.page.getByRole('heading', { name: 'First response' })).toBeVisible()
  await expect(supervisor.page.getByRole('heading', { name: 'Review cycles' })).toBeVisible()
})

test('a failed dashboard can be loaded again', async ({ as }) => {
  const mms = await as('admin')
  let failing = true
  await mms.page.route('**/api/dashboard', route => failing ? route.fulfill({ status: 500, body: '' }) : route.continue())
  await mms.page.reload()
  await expect(mms.page.getByText('The service is unavailable. Try again.')).toBeVisible()
  failing = false
  await mms.button('Try again').click()
  await expect(mms.page.getByRole('group', { name: 'Work orders' })).toBeVisible()
})

test('the charts show a single machine and a very small share', async ({ as }) => {
  const mms = await as('supervisor')
  const { page } = mms
  await page.route('**/api/dashboard', async route => {
    const response = await route.fetch()
    await route.fulfill({ response, json: { ...await response.json(),
      equipment: { total: 1, operational: 1, underMaintenance: 0, outOfService: 0 },
      requests: { total: 1000, pending: 1, approved: 999, rejected: 0 } } })
  })
  await page.reload()
  await mms.heading('Dashboard')
  for (const [name, total] of [['Equipment', 'of 1 operational'], ['Maintenance requests', '1,000 in total']]) {
    const bay = page.locator('.bay', { has: page.getByRole('heading', { name }) })
    await expect(bay).toContainText(total)
    const chart = bay.locator('svg').last()
    const drawn = await chart.screenshot({ animations: 'disabled' })
    await chart.locator('.parts > :first-child').evaluate(part => { part.style.visibility = 'hidden' })
    expect(drawn.equals(await chart.screenshot({ animations: 'disabled' })), name + ' shows its first part').toBe(false)
  }
})

test('the dashboard board keeps its labels inside at every width', async ({ as }, { project }) => {
  test.skip(project.name !== 'desktop-1280', 'Runs once and covers every width.')
  const mms = await as('supervisor')
  const { page } = mms
  await mms.open('dashboard', 'Dashboard')
  await expect(page.locator('.board .metric-value').first()).toBeVisible()
  const cut: string[] = []
  for (let width = 360; width <= 1920; width += 30) {
    await page.setViewportSize({ width, height: 800 })
    cut.push(...await page.locator('.board .metric').evaluateAll((cells, width) => cells
      .filter(cell => cell.scrollWidth > cell.clientWidth).map(cell => width + ' px: ' + cell.textContent), width))
  }
  expect(cut).toEqual([])
})
