import { expect, test, unique, type Mms } from '../mms'

/** A local time as a datetime-local field holds it. */
const local = (minutesAgo: number) => {
  const time = new Date(Date.now() - minutesAgo * 60_000)
  return new Date(time.getTime() - time.getTimezoneOffset() * 60_000).toISOString().slice(0, 16)
}

async function startOrder(mms: Mms, id: number) {
  expect((await mms.api(`work-orders/${id}/start`, 'POST', { expectedVersion: 1 })).status).toBe(204)
}

test('a request becomes a completed and reviewed work order', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const description = 'QA order ' + unique()
  const request = await technician.addRequest(description)
  await supervisor.api(`requests/${request}/approve`, 'POST', { expectedVersion: 1, expectedCycle: 1 })
  const { userId } = (await technician.api('auth/me')).body

  await supervisor.open('requests/' + request, 'Request #' + request)
  await supervisor.button('Create work order').click()
  await supervisor.confirm('Create work order')
  await expect(supervisor.dialog.getByText('Choose a technician.')).toBeVisible()
  await expect(supervisor.dialog.getByLabel('Technician')).toBeFocused()
  await supervisor.dialog.getByLabel('Technician').selectOption(String(userId))
  await supervisor.dialog.getByLabel('Priority').selectOption('High')
  await supervisor.confirm('Create work order')
  await expect(supervisor.page.getByText(`Work order created for request #${request}.`)).toBeVisible()
  // The approval is now fixed.
  await expect(supervisor.page.getByRole('button', { name: /Reopen/ })).toHaveCount(0)
  await supervisor.page.getByRole('link', { name: /View work order/ }).click()
  await expect(supervisor.page.getByRole('heading', { level: 1, name: /^Work order #\d+$/ })).toBeVisible()
  const id = Number(supervisor.page.url().match(/work-orders\/(\d+)/)![1])

  await technician.open('work-orders?search=' + encodeURIComponent(description))
  await expect(technician.rows).toHaveCount(1)
  await technician.rowTitles.click()
  await technician.button('Start work').click()
  await technician.confirm('Start work')
  await expect(technician.page.getByText(`Work order #${id} started.`)).toBeVisible()
  await expect(technician.page.locator('h1')).toBeFocused()

  await technician.page.getByRole('link', { name: 'Complete work' }).click()
  await technician.heading('Complete work order #' + id)
  await expect(technician.page.getByLabel('Maintenance details')).toHaveAccessibleDescription(
    /Record technical maintenance details only\. Do not include personal or confidential information\./)
  await technician.page.getByLabel('Maintenance details').fill('Replaced the seal. تم الاستبدال')
  await technician.page.getByLabel('Additional repair cost').fill('12.5')
  await technician.page.getByLabel('Was the equipment shut down?').selectOption('yes')
  await technician.page.getByLabel('Shutdown start').fill(local(135))
  await technician.page.getByLabel('Shutdown end').fill(local(10))
  await expect(technician.page.locator('#end-hint')).toHaveText('Equipment downtime: 2 h 5 min.')
  await technician.button('Complete work').click()
  await expect(technician.dialog).toContainText('2 h 5 min')
  await expect(technician.dialog).toContainText('12.500 JOD')
  await technician.confirm('Complete work order')
  await expect(technician.page.getByText(`Work order #${id} completed.`)).toBeVisible()
  await technician.heading('Work order #' + id)
  await expect(technician.page.getByText('Waiting for supervisor review')).toBeVisible()
  await expect(technician.page.getByRole('button', { name: /reviewed|Reassign/ })).toHaveCount(0)
  expect((await technician.api('work-orders/' + id)).body).toMatchObject({ status: 'Completed', otherCost: 12.5, downtimeSeconds: 7500 })

  await supervisor.page.reload()
  await expect(supervisor.page.getByText('2 h 5 min')).toBeVisible()
  await supervisor.button('Mark as reviewed').click()
  await supervisor.confirm('Mark as reviewed')
  await expect(supervisor.page.getByText(`Work order #${id} reviewed.`)).toBeVisible()
  await expect(supervisor.page.locator('.page-actions')).toHaveCount(0)
})

test('the completion form explains errors and keeps the draft', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const id = await supervisor.addOrder(technician, 'QA form ' + unique())
  await startOrder(technician, id)
  const { page, dialog } = technician
  await technician.open(`work-orders/${id}/complete`, 'Complete work order #' + id)
  await technician.button('Complete work').click()
  await expect(page.locator('.field-invalid')).toHaveCount(3)
  await expect(page.getByLabel('Maintenance details')).toBeFocused()
  await page.getByLabel('Maintenance details').fill('Kept draft')
  await page.getByLabel('Additional repair cost').fill('1,5')
  await page.getByLabel('Was the equipment shut down?').selectOption('yes')
  await page.getByLabel('Shutdown start').fill(local(10))
  await page.getByLabel('Shutdown end').fill(local(20))
  await technician.button('Complete work').click()
  await expect(page.locator('#cost-error')).toContainText('Enter a number from 0')
  await expect(page.locator('#end-error')).toContainText('must not be before the start')
  await page.getByLabel('Shutdown end').fill(local(-60))
  await expect(page.locator('#end-error')).toContainText('must not be in the future')
  await page.getByLabel('Additional repair cost').fill('0')
  await page.getByLabel('Was the equipment shut down?').selectOption('no')

  await technician.button('Cancel').click()
  await expect(dialog).toContainText('Discard unsaved changes?')
  await technician.confirm('Keep editing')

  // The request never reaches the server. The hook proves that and keeps the values.
  await page.route(`**/api/work-orders/${id}/complete`, route => route.abort(), { times: 1 })
  await technician.button('Complete work').click()
  await expect(dialog).toContainText('Equipment downtime: None')
  await technician.confirm('Complete work order')
  await expect(dialog.getByText(/This action was not saved. The work order is still in progress/)).toBeVisible()
  await technician.confirm('Cancel')
  await expect(page.getByLabel('Maintenance details')).toHaveValue('Kept draft')

  // The next answer is lost after the server saved the work.
  await page.route(`**/api/work-orders/${id}/complete`, async route => { await route.fetch(); await route.abort() }, { times: 1 })
  await technician.button('Complete work').click()
  await technician.confirm('Complete work order')
  await expect(page.getByText(/Latest saved status: Completed/)).toBeVisible()
  await technician.heading('Work order #' + id)
  await expect(page.getByText('Kept draft')).toBeVisible()
  await technician.open(`work-orders/${id}/complete`, 'This work order cannot be completed now')
})

test('a slow completion does not move a technician who has left the form', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const id = await supervisor.addOrder(technician, 'QA slow ' + unique())
  await startOrder(technician, id)
  const { page } = technician
  await technician.open(`work-orders/${id}/complete`, 'Complete work order #' + id)
  await page.getByLabel('Maintenance details').fill('Slow answer')
  await page.getByLabel('Additional repair cost').fill('0')
  await page.getByLabel('Was the equipment shut down?').selectOption('no')
  let release = () => {}
  const held = new Promise<void>(resolve => { release = resolve })
  await page.route(`**/api/work-orders/${id}/complete`, async route => { await held; await route.continue() })
  await technician.button('Complete work').click()
  await technician.confirm('Complete work order')
  await page.goto('/#requests/new')
  await technician.confirm('Discard changes')
  await page.getByLabel('Description').fill('Kept while the answer is late')
  const read = page.waitForResponse(`**/api/work-orders/${id}`)
  release()
  await read
  await expect(page.getByText(`Work order #${id} completed.`)).toBeVisible()
  // A wrong move would follow the read, so give it time to happen.
  await page.waitForTimeout(300)
  await expect(page).toHaveURL(/#requests\/new$/)
  await expect(page.getByLabel('Description')).toHaveValue('Kept while the answer is late')
})

/** Ends the session of this page. The server then refuses its next call with a real 401. */
async function expire({ page }: Mms) {
  const cookies = await page.context().cookies()
  await page.context().clearCookies()
  return cookies
}

/** Signs in with an existing session, so the test does not use the limited sign-in attempts. */
async function signInAgain(mms: Mms, cookies: Awaited<ReturnType<typeof expire>>) {
  await mms.page.route('**/api/auth/login', async route => {
    await mms.page.context().addCookies(cookies)
    await route.fulfill({ status: 204 })
  }, { times: 1 })
  await mms.page.getByLabel('Email').fill('person@mms.example')
  await mms.page.getByLabel('Password', { exact: true }).fill('not sent')
  await mms.button('Sign in').click()
}

test('a completion draft survives an expired session for the same user only', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const partName = 'QA kept ' + unique()
  expect((await (await as('admin')).api('spare-parts', 'POST', { name: partName, description: null, unitPrice: 1, stockQuantity: 9 })).status).toBe(201)
  const id = await supervisor.addOrder(technician, 'QA expired ' + unique())
  await startOrder(technician, id)
  const { page } = technician
  const details = page.getByLabel('Maintenance details')
  const used = page.getByLabel('Quantity used for ' + partName)
  const draft = 'Draft ' + unique()
  const [start, end] = [local(90), local(30)]
  const fill = async () => {
    await details.fill(draft)
    await page.getByLabel('Additional repair cost').fill('7.25')
    await page.getByLabel('Was the equipment shut down?').selectOption('yes')
    await page.getByLabel('Shutdown start').fill(start)
    await page.getByLabel('Shutdown end').fill(end)
  }
  await technician.open(`work-orders/${id}/complete`, 'Complete work order #' + id)
  await fill()
  await used.fill('4')
  let cookies = await expire(technician)
  await technician.button('Complete work').click()
  await technician.confirm('Complete work order')
  await expect(page.getByText('Your session has ended. Sign in again.')).toBeVisible()
  // The draft is neither shown on the sign-in page nor written to the browser storage.
  await expect(page.getByText(draft)).toHaveCount(0)
  expect(await page.evaluate(() => JSON.stringify([{ ...localStorage }, { ...sessionStorage }]))).not.toContain(draft)

  await signInAgain(technician, cookies)
  await technician.heading('Complete work order #' + id)
  await expect(page.getByText(/Your entries are back/)).toBeVisible()
  await expect(details).toHaveValue(draft)
  await expect(used).toHaveValue('4')
  await expect(page.getByLabel('Additional repair cost')).toHaveValue('7.25')
  await expect(page.getByLabel('Shutdown start')).toHaveValue(start)
  await expect(page.getByLabel('Shutdown end')).toHaveValue(end)
  expect((await technician.api('work-orders/' + id)).body.status).toBe('InProgress')
  await technician.button('Cancel').click()
  await technician.confirm('Keep editing')

  // Another person signs in on the same page. The draft is gone, also for the first user.
  cookies = await expire(technician)
  await technician.button('Complete work').click()
  await technician.confirm('Complete work order')
  await signInAgain(technician, await supervisor.page.context().cookies())
  await expect(page.getByText('Only the assigned technician can complete a work order.')).toBeVisible()
  await expire(technician)
  await page.goto('/#work-orders')
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
  await signInAgain(technician, cookies)
  await technician.open(`work-orders/${id}/complete`, 'Complete work order #' + id)
  await expect(details).toHaveValue('')
  await expect(used).toHaveValue('0')
  await expect(page.getByText(/Your entries are back/)).toHaveCount(0)

  await fill()
  await technician.button('Complete work').click()
  await expect(technician.dialog).toContainText('7.250 JOD')
  await technician.confirm('Complete work order')
  await technician.heading('Work order #' + id)
  await expect(page.getByText('7.250 JOD')).toBeVisible()
})

test('reassignment moves access and protects the new technician', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const admin = await as('admin')
  const id = await supervisor.addOrder(technician, 'QA handoff ' + unique())
  const name = 'QA Tech ' + unique()
  const next = await admin.addUser(name, unique() + '@mms.example')
  await technician.open('work-orders/' + id, 'Work order #' + id)
  await expect(technician.button('Start work')).toBeVisible()

  const { dialog, page } = supervisor
  await supervisor.open('work-orders/' + id, 'Work order #' + id)
  await supervisor.button('Reassign').click()
  const { userId } = (await technician.api('auth/me')).body
  const choice = dialog.getByLabel('Technician')
  await expect(choice.locator(`option[value="${next.userId}"]`)).toHaveCount(1)
  await expect(choice.locator(`option[value="${userId}"]`)).toHaveCount(0)
  await choice.selectOption(String(next.userId))
  await supervisor.confirm('Reassign')
  await expect(dialog.getByText('Enter a reason.')).toBeVisible()
  await dialog.getByLabel('Reason').fill('Shift change')
  // Every refused choice loads the list again and keeps the reason, also when the message stays the same.
  await page.route(`**/api/work-orders/${id}/reassign`, route => route.fulfill({ status: 409, contentType: 'application/problem+json',
    body: '{"type":"urn:mms:technician-unavailable"}' }), { times: 2 })
  for (let refusal = 0; refusal < 2; refusal++) {
    const reloaded = page.waitForResponse('**/api/work-orders/technicians')
    await supervisor.confirm('Reassign')
    await reloaded
  }
  await expect(dialog.getByText(/Choose another active technician/)).toBeVisible()
  await expect(dialog.getByLabel('Reason')).toHaveValue('Shift change')
  await supervisor.confirm('Reassign')
  await expect(page.getByText(`Work order #${id} reassigned.`)).toBeVisible()
  await expect(page.getByText(name)).toBeVisible()

  await technician.button('Start work').click()
  await technician.confirm('Start work')
  await expect(technician.page.getByText(/no longer available to you/)).toBeVisible()
  await technician.page.reload()
  await expect(technician.page.getByText('This work order does not exist')).toBeVisible()

  await admin.open('users/' + next.userId, 'User details')
  await admin.button('Deactivate').click()
  await admin.confirm('Deactivate user')
  await expect(admin.page.getByText(/still has open work orders/)).toBeVisible()
  await admin.page.goto('/#activity?eventType=WorkOrderReassigned')
  await admin.page.getByRole('row').filter({ hasText: '#' + id }).getByRole('button').click()
  await expect(admin.dialog).toContainText(name)
  await expect(admin.dialog).toContainText('Shift change')
})

test('a change made elsewhere is reported', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const id = await supervisor.addOrder(technician, 'QA stale ' + unique())
  await supervisor.open('work-orders/' + id, 'Work order #' + id)
  await supervisor.button('Reassign').click()
  const choice = supervisor.dialog.getByLabel('Technician')
  await expect(choice.locator('option').nth(1)).toBeAttached()
  await choice.selectOption({ index: 1 })
  await supervisor.dialog.getByLabel('Reason').fill('Too late')
  await startOrder(technician, id)
  await supervisor.confirm('Reassign')
  await expect(supervisor.page.getByText(/The work order changed/)).toBeVisible()
  await expect(supervisor.page.getByText('In progress', { exact: true })).toBeVisible()
  await expect(supervisor.button('Reassign')).toBeEnabled()
})

test('a lost answer to order creation is checked first', async ({ as }) => {
  const technician = await as('technician')
  const mms = await as('supervisor')
  const { page } = mms
  const request = await technician.addRequest('QA lost order ' + unique())
  await mms.api(`requests/${request}/approve`, 'POST', { expectedVersion: 1, expectedCycle: 1 })
  await mms.open('requests/' + request, 'Request #' + request)
  await mms.button('Create work order').click()
  const choice = mms.dialog.getByLabel('Technician')
  await expect(choice.locator('option').nth(1)).toBeAttached()
  await choice.selectOption({ index: 1 })
  const chosen = await choice.inputValue()
  await page.route(`**/api/requests/${request}/work-order`, route => route.abort(), { times: 1 })
  await mms.confirm('Create work order')
  await expect(mms.dialog.getByText(/This action was not saved/)).toBeVisible()
  await expect(choice).toHaveValue(chosen)
  await page.route(`**/api/requests/${request}/work-order`, async route => { await route.fetch(); await route.abort() }, { times: 1 })
  await mms.confirm('Create work order')
  await expect(page.getByText(/Latest saved status: Approved with work order/)).toBeVisible()
  await expect(page.getByRole('link', { name: /View work order/ })).toBeVisible()
})

test('work order filters and totals follow the role', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  await supervisor.open('work-orders?priority=High&status=Assigned')
  await supervisor.listReady()
  for (const row of await supervisor.rows.allInnerTexts()) expect(row).toMatch(/High[\s\S]*Assigned/)
  await supervisor.button('Clear filters').click()
  await expect(supervisor.page).not.toHaveURL(/\?/)
  const own = (await technician.api('work-orders/summary')).body
  const all = (await supervisor.api('work-orders/summary')).body
  expect(all.total).toBe(all.assigned + all.inProgress + all.completed + all.reviewed)
  expect(own.total).toBeLessThan(all.total)
})

test('a technician starts assigned work from the list', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const description = 'QA quick ' + unique()
  const id = await supervisor.addOrder(technician, description)
  const { page, dialog, rows } = technician
  const start = page.getByRole('button', { name: 'Start work order ' + id })
  const query = 'work-orders?search=' + encodeURIComponent(description)

  await supervisor.open(query)
  await expect(supervisor.rows).toHaveCount(1)
  await expect(supervisor.page.getByRole('button', { name: /^Start work/ })).toHaveCount(0)

  await technician.open(query)
  await start.click()
  await expect(dialog).toContainText('MMS records the current time as the start of your work.')
  await technician.confirm('Cancel')
  await expect(start).toBeFocused()
  expect((await technician.api('work-orders/' + id)).body.status).toBe('Assigned')

  // The request never reaches the server, so the same confirmation offers another try.
  await page.route(`**/api/work-orders/${id}/start`, route => route.abort(), { times: 1 })
  await start.click()
  await technician.confirm('Start work')
  await expect(dialog.getByText(/This action was not saved. The work order is still assigned/)).toBeVisible()
  await technician.confirm('Start work')
  await expect(page.getByText(`Work order #${id} started.`)).toBeVisible()
  await expect(rows).toContainText('In progress')
  await expect(start).toHaveCount(0)
  await expect(page.getByLabel('Work order list')).toBeFocused()
  await expect(page).toHaveURL(new RegExp('#work-orders\\?search='))
  expect((await technician.api('work-orders/' + id)).body.status).toBe('InProgress')

  // Completing needs details, so the row only opens the form.
  await page.getByRole('link', { name: 'Complete work order ' + id }).click()
  await technician.heading('Complete work order #' + id)
})

test('starting from an outdated list saves nothing and shows the current state', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const admin = await as('admin')
  const description = 'QA outdated ' + unique()
  const started = await supervisor.addOrder(technician, description)
  const moved = await supervisor.addOrder(technician, description)
  const next = await admin.addUser('QA Next ' + unique(), unique() + '@mms.example')
  const { page, rows } = technician
  await technician.open('work-orders?search=' + encodeURIComponent(description))
  await expect(rows).toHaveCount(2)
  await startOrder(technician, started)
  expect((await supervisor.api(`work-orders/${moved}/reassign`, 'POST',
    { expectedVersion: 1, technicianId: next.userId, reason: 'Shift change', confirmed: true })).status).toBe(204)

  await page.getByRole('button', { name: 'Start work order ' + started }).click()
  await technician.confirm('Start work')
  await expect(page.getByText('The work order changed. Check its latest status and technician.')).toBeInViewport()
  await expect(page.locator('h1')).toBeFocused()
  await expect(rows).toHaveCount(1)
  await expect(rows).toContainText('In progress')
  expect((await technician.api('work-orders/' + started)).body.version).toBe(2)
})

test('work that left the technician disappears from the list after a refused start', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const admin = await as('admin')
  const description = 'QA moved ' + unique()
  const id = await supervisor.addOrder(technician, description)
  const next = await admin.addUser('QA Next ' + unique(), unique() + '@mms.example')
  await technician.open('work-orders?search=' + encodeURIComponent(description))
  await expect(technician.rows).toHaveCount(1)
  expect((await supervisor.api(`work-orders/${id}/reassign`, 'POST',
    { expectedVersion: 1, technicianId: next.userId, reason: 'Shift change', confirmed: true })).status).toBe(204)
  await technician.page.getByRole('button', { name: 'Start work order ' + id }).click()
  await technician.confirm('Start work')
  await expect(technician.page.getByText(/no longer available to you/)).toBeInViewport()
  await expect(technician.page.getByText('No work orders match')).toBeVisible()
})

test('the asset tags and actions of the work order list fit at every table width', async ({ as }, { project }) => {
  test.skip(project.name !== 'desktop-1280', 'Runs once and covers every width.')
  for (const role of ['technician', 'supervisor'] as const) {
    const { page } = await as(role)
    // Work in progress has the widest actions of a technician.
    await page.goto('/#work-orders?status=InProgress')
    const tags = page.locator('.data-table .asset-tag')
    await expect(tags.first()).toBeVisible()
    for (let width = 900; width <= 1920; width += 20) {
      await page.setViewportSize({ width, height: 800 })
      const heights = await tags.evaluateAll(items => items.map(item => item.getBoundingClientRect().height))
      expect(Math.max(...heights), `${role} at ${width} px`).toBeLessThan(32)
      const beyond = await page.locator('.row-actions').evaluateAll(items => items.map(item =>
        item.getBoundingClientRect().right - item.closest('td')!.getBoundingClientRect().right))
      expect(Math.max(...beyond), `${role} actions at ${width} px`).toBeLessThanOrEqual(0)
      expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0)
    }
  }
})

test('completed work awaiting review looks different from reviewed work everywhere', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  const description = 'QA review ' + unique()
  const orders = [await supervisor.addOrder(technician, description + ' A'), await supervisor.addOrder(technician, description + ' B')]
  for (const id of orders) {
    await startOrder(technician, id)
    expect((await technician.api(`work-orders/${id}/complete`, 'POST',
      { expectedVersion: 2, maintenanceDescription: 'Done', otherCost: 0, parts: [] })).status).toBe(204)
  }
  const [waiting, reviewed] = orders
  expect((await supervisor.api(`work-orders/${reviewed}/review`, 'POST', { expectedVersion: 3 })).status).toBe(204)

  for (const mms of [technician, supervisor]) {
    const { page, rows } = mms
    await mms.open('work-orders?search=' + encodeURIComponent(description))
    await expect(rows).toHaveCount(2)
    const row = (id: number) => rows.filter({ has: page.getByRole('link', { name: 'Work order ' + id, exact: true }) })
    await expect(row(waiting)).toContainText(/Completed\s*Awaiting review/)
    await expect(row(reviewed)).toContainText('Reviewed')
    await expect(row(reviewed)).not.toContainText('Awaiting review')
    // The filter and the total use the saved status and the same words.
    await page.getByRole('combobox', { name: 'Status' }).selectOption('Awaiting review')
    await expect(page).toHaveURL(/status=Completed/)
    await expect(rows).toHaveCount(1)
    await expect(page.locator('.metric[aria-pressed=true]')).toContainText('Awaiting review')

    await mms.open('work-orders/' + waiting, 'Work order #' + waiting)
    await expect(page.locator('.page-title')).toContainText(/Completed\s*Awaiting review/)
    await expect(page.getByText('Waiting for supervisor review')).toBeVisible()
    await mms.open('work-orders/' + reviewed, 'Work order #' + reviewed)
    await expect(page.locator('.page-title')).toContainText('Reviewed')
    await expect(page.locator('#content')).not.toContainText(/awaiting review|waiting for supervisor review/i)
  }
  // The board has room for a shorter label only.
  await supervisor.open('dashboard', 'Dashboard')
  await expect(supervisor.page.getByRole('group', { name: 'Work orders' }).getByRole('link', { name: /To review/ }))
    .toHaveAttribute('href', '#work-orders?status=Completed')
})
