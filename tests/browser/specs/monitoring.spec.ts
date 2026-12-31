import { expect, test } from '../mms'

for (const role of ['admin', 'supervisor'] as const) {
  test(role + ' views readings, alerts and the linked equipment', async ({ as }) => {
    const mms = await as(role)
    const { page, dialog, rows } = mms
    await mms.open('monitoring', 'Sensor monitoring')
    await mms.listReady()
    await expect(rows).toHaveCount(10)

    await page.getByRole('button', { name: /^Alerts/ }).click()
    await expect(page).toHaveURL(/status=Exceeded/)
    await expect(page.locator('.data-table .tone-good')).toHaveCount(0)
    await expect(page.locator('.data-table .tone-danger')).toHaveCount(10)

    // The sheet names the reading, its threshold and the equipment (FR-20).
    await page.locator('.row-button').first().click()
    await expect(dialog.getByRole('heading', { name: 'Sensor alert' })).toBeVisible()
    await expect(dialog.getByText(/exceeded the threshold of/)).toBeVisible()
    await expect(dialog.getByText('An alert does not create a maintenance request.')).toBeVisible()
    const equipment = dialog.locator('a[href^="#equipment/"]')
    const name = await equipment.innerText()
    await equipment.click()
    await mms.heading(name)
    await expect(dialog).toHaveCount(0)
  })
}

test('the equipment page shows its sensors and leads to their readings', async ({ as }) => {
  const mms = await as('supervisor')
  const { page, rows } = mms
  await mms.open('equipment/1')
  const panel = page.locator('.panel', { has: page.getByRole('heading', { name: 'Sensors' }) })
  await expect(panel.locator('dt')).toHaveText(['Temperature', 'Vibration'])
  await expect(panel.getByText('Threshold 80 °C')).toBeVisible()
  await expect(panel.locator('.status')).toHaveCount(2)
  await panel.getByRole('link', { name: 'View readings' }).click()
  await mms.heading('Sensor monitoring')
  await mms.listReady()
  await expect(mms.search('Search readings')).toHaveValue('EQP-000001')
  await expect(rows.filter({ hasText: 'EQP-000001' })).toHaveCount(10)

  await mms.open('equipment/4')
  await expect(page.getByText('No sensors are set up for this equipment')).toBeVisible()
})

test('a technician sees no sensor data', async ({ as }) => {
  const mms = await as('technician')
  const requests: string[] = []
  mms.page.on('request', request => requests.push(request.url()))
  await mms.open('monitoring', 'No access to this page')
  await mms.open('equipment/1')
  await expect(mms.page.getByRole('heading', { name: 'Description' })).toBeVisible()
  await expect(mms.page.getByRole('heading', { name: 'Sensors' })).toHaveCount(0)
  expect(requests.filter(url => url.includes('/api/monitoring'))).toEqual([])
  for (const path of ['monitoring', 'monitoring/summary', 'monitoring/equipment/1'])
    expect((await mms.api(path)).status).toBe(403)
})

test('the internal simulation adds readings that Refresh shows', async ({ as }) => {
  const mms = await as('admin')
  const { page } = mms
  await mms.open('monitoring', 'Sensor monitoring')
  const total = page.getByRole('button', { name: /^All readings/ }).locator('.metric-value')
  const count = async () => Number((await total.innerText()).replaceAll(',', ''))
  await expect(total).toHaveText(/\d/)
  const before = await count()
  // The review copy runs a cycle every 15 seconds.
  await expect.poll(async () => (await mms.api('monitoring/summary')).body.total, { timeout: 35_000 }).toBeGreaterThan(before)
  await mms.button('Refresh').click()
  await expect.poll(count).toBeGreaterThan(before)
})

test('Refresh shows the time of the last successful load only', async ({ as }) => {
  const mms = await as('supervisor')
  const { page } = mms
  // The test sets the browser clock, so a slow load cannot move a time into the next second.
  const start = Date.now()
  await page.clock.setFixedTime(start)
  await mms.open('monitoring', 'Sensor monitoring')
  const updated = page.locator('.page-header [role=status]')
  await expect(updated).toHaveText(/^Updated \d\d:\d\d:\d\d$/)
  const first = await updated.innerText()

  // A filter reloads the list but not the totals, so the time stays.
  await page.clock.setFixedTime(start + 5000)
  await page.getByRole('button', { name: /^Alerts/ }).click()
  await expect(page.locator('.data-table .tone-good')).toHaveCount(0)
  await expect(updated).toHaveText(first)

  await mms.button('Refresh').click()
  // In this order, a failed refresh is noticed too, because it clears the text.
  await expect(updated).not.toHaveText(first)
  await expect(updated).toHaveText(/^Updated/)
  await expect(mms.button('Refresh')).toBeFocused()

  for (const path of ['**/api/monitoring?*', '**/api/monitoring/summary']) {
    await page.route(path, route => route.fulfill({ status: 500, body: '' }), { times: 1 })
    await mms.button('Refresh').click()
    await expect(updated).toHaveText('')
    await page.getByRole('button', { name: 'Try again' }).click()
    await expect(updated).toHaveText(/^Updated/)
  }
})

test('failed, empty and slow answers are explained', async ({ as }) => {
  const mms = await as('supervisor')
  const { page } = mms
  await page.route('**/api/monitoring?*', route => route.fulfill({ status: 500, body: '' }), { times: 1 })
  await page.route('**/api/monitoring/summary', route => route.fulfill({ status: 500, body: '' }), { times: 1 })
  await mms.open('monitoring', 'Sensor monitoring')
  await expect(page.getByText('Totals are unavailable.')).toBeVisible()
  await mms.button('Refresh').click()
  await expect(mms.rows).toHaveCount(10)
  await expect(page.getByText('Totals are unavailable.')).toHaveCount(0)

  await mms.search('Search readings').fill('nothing like this')
  await expect(page.getByRole('heading', { name: 'No readings match' })).toBeVisible()

  await page.route('**/api/monitoring/equipment/1', route => route.fulfill({ status: 500, body: '' }), { times: 1 })
  await mms.open('equipment/1')
  // Only the sensor panel fails. The rest of the record stays usable.
  await expect(page.getByRole('heading', { name: 'Identification' })).toBeVisible()
  const panel = page.locator('.panel', { has: page.getByRole('heading', { name: 'Sensors' }) })
  await panel.getByRole('button', { name: /again|Retry/ }).click()
  await expect(panel.getByText('Threshold 80 °C')).toBeVisible()
})

test('sensor readings line up for every type, value and width', async ({ as }, { project }) => {
  test.skip(project.name !== 'desktop-1280', 'Runs once and covers every width.')
  const mms = await as('supervisor')
  const { page } = mms
  const sensor = (sensorId: number, sensorType: string, unit: string, thresholdValue: number, latestValue: number | null) => ({
    sensorId, sensorType, unit, thresholdValue, isActive: latestValue !== null, latestValue,
    latestRecordedAt: latestValue && '2026-12-31T16:13:00Z', latestExceeded: latestValue && latestValue > thresholdValue,
  })
  await page.route('**/api/monitoring/equipment/1', route => route.fulfill({ json: [
    sensor(1, 'Temperature', '°C', 80, 6.5), sensor(2, 'Vibration', 'mm/s', 7.1, 5.878),
    sensor(3, 'Pressure', 'bar', 100000, 123456.789), sensor(4, 'Temperature', '°C', 80, null),
  ] }))
  await mms.open('equipment/1')
  const sensors = page.locator('.panel', { has: page.getByRole('heading', { name: 'Sensors' }) }).locator('dl > div')
  await expect(sensors).toHaveCount(4)

  const uneven: string[] = []
  for (let width = 360; width <= 1920; width += 30) {
    await page.setViewportSize({ width, height: 900 })
    uneven.push(...await sensors.evaluateAll((sensors, width) => ['.status', '.meter', '.field-hint', 'time'].filter(part => {
      const places = sensors.flatMap(sensor => {
        const [cell, box] = [sensor, sensor.querySelector(part)].map(element => element?.getBoundingClientRect())
        return cell && box ? [{ row: Math.round(cell.top), top: Math.round(box.top - cell.top), left: Math.round(box.left - cell.left) }] : []
      })
      return places.some(place => place.left !== places[0].left || places.some(other => other.row === place.row && other.top !== place.top))
    }).map(part => width + ' px: ' + part), width))
  }
  expect(uneven).toEqual([])
})
