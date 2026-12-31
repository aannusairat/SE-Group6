import { expect, test, unique } from '../mms'

test('a technician submits a request and cannot decide it', async ({ as }) => {
  const mms = await as('technician')
  const { page } = mms
  await mms.open('requests/new', 'Submit maintenance request')
  await page.getByLabel('Equipment', { exact: true }).fill('something typed')
  await page.getByLabel('Description').fill('QA noise ' + unique())
  await mms.button('Submit request').click()
  await expect(page.getByText('Choose equipment from the list.')).toBeVisible()
  await mms.pickEquipment('EQP-000003')
  await expect(page.locator('#equipment-hint')).toContainText('EQP-000003')
  await expect(page.locator('#equipment[aria-invalid]')).toHaveCount(0)
  await mms.button('Submit request').click()
  await expect(page.getByText(/Request #\d+ submitted/)).toBeVisible()

  const id = page.url().match(/requests\/(\d+)/)![1]
  await expect(page.getByRole('button', { name: /Approve|Reject|Reopen/ })).toHaveCount(0)
  const approve = await mms.api(`requests/${id}/approve`, 'POST', { expectedVersion: 1, expectedCycle: 1 })
  expect(approve.status).toBe(403)
})

test('a lost answer is retried without a second request', async ({ as }) => {
  const mms = await as('technician')
  const { page } = mms
  const description = 'QA lost ' + unique()
  await mms.open('requests/new', 'Submit maintenance request')
  await mms.pickEquipment('EQP-000003')
  await page.getByLabel('Description').fill(description)
  await page.route('**/api/requests', async route => { await route.fetch(); await route.abort() }, { times: 1 })
  await mms.button('Submit request').click()
  // The notice appears before the request is sent. Wait for the lost answer, or the reload cancels the request.
  await expect(page.getByText(/Submission unconfirmed/)).toBeVisible()
  await expect(page.getByText(/A submission is awaiting confirmation/)).toBeVisible()

  page.once('dialog', dialog => dialog.accept())
  await page.reload()
  await expect(page.getByText(/awaiting confirmation/)).toBeVisible()
  await mms.pickEquipment('EQP-000003')
  await page.getByLabel('Description').fill('another description')
  await mms.button('Retry submission').click()
  await expect(page.getByText(/Re-enter the original/)).toBeVisible()
  await page.getByLabel('Description').fill(description)
  await mms.button('Retry submission').click()
  await expect(page.getByText(/Request #\d+ submitted/)).toBeVisible()
  expect((await mms.api('requests?search=' + encodeURIComponent(description))).body.totalCount).toBe(1)
})

test('a failed submission can start again and needs browser storage', async ({ as }) => {
  const mms = await as('technician')
  const { page } = mms
  const description = 'QA failed ' + unique()
  await mms.open('requests/new', 'Submit maintenance request')
  await mms.pickEquipment('EQP-000003')
  await page.getByLabel('Description').fill(description)
  await page.route('**/api/requests', route => route.fulfill({ status: 500, body: '' }), { times: 1 })
  await mms.button('Submit request').click()
  await mms.button('Start new request').click()
  await mms.confirm('Start new request')
  await expect(mms.button('Submit request')).toBeVisible()
  await expect(page.getByLabel('Description')).toHaveValue(description)

  await page.evaluate(() => {
    const original = Storage.prototype.setItem
    Storage.prototype.setItem = () => { throw new Error('Storage is off') }
    Object.assign(window, { restoreStorage: () => { Storage.prototype.setItem = original } })
  })
  await mms.button('Submit request').click()
  await expect(page.getByText(/Enable browser storage/)).toBeVisible()
  await page.evaluate(() => (window as unknown as { restoreStorage: () => void }).restoreStorage())
  await mms.button('Submit request').click()
  await expect(page.getByText(/Request #\d+ submitted/)).toBeVisible()
})

test('a supervisor approves, rejects and reopens', async ({ as }) => {
  const technician = await as('technician')
  const mms = await as('supervisor')
  const { page, dialog } = mms
  const description = 'QA decision ' + unique()
  const approved = await technician.addRequest(description + ' A')
  const rejected = await technician.addRequest(description + ' B')

  await mms.open('requests?search=' + encodeURIComponent(description))
  await expect(mms.rows).toHaveCount(2)
  await page.getByRole('button', { name: 'Approve request ' + approved }).click()
  await mms.confirm('Approve')
  await expect(page.getByText(`Request #${approved} approved.`)).toBeVisible()
  await expect(page.getByLabel('Request list')).toBeFocused()

  await page.getByRole('button', { name: 'Reject request ' + rejected }).click()
  await mms.confirm('Reject')
  await expect(dialog.getByText('Enter a reason.')).toBeVisible()
  await dialog.getByLabel('Rejection reason').fill('Duplicate تكرار')
  await mms.confirm('Reject')
  await expect(page.getByText(`Request #${rejected} rejected.`)).toBeVisible()

  await mms.open('requests/' + rejected, 'Request #' + rejected)
  await page.getByRole('button', { name: 'Reopen request ' + rejected }).click()
  await mms.confirm('Reopen')
  await expect(dialog.getByText('Enter a reason.')).toBeVisible()
  await dialog.getByLabel('Reopening reason').fill('Not a duplicate')
  await mms.confirm('Reopen')
  await expect(page.getByText(/reopened for review/)).toBeVisible()
  await expect(page.getByText('Waiting for review')).toBeVisible()
  await expect(page.locator('.timeline li')).toHaveCount(4)
  await page.getByRole('button', { name: 'Approve request ' + rejected }).click()
  await mms.confirm('Approve')
  await expect(page.getByRole('button', { name: 'Reopen request ' + rejected })).toBeVisible()
  await expect(page.locator('h1')).toBeFocused()
})

test('a decision made elsewhere is reported', async ({ as }) => {
  const technician = await as('technician')
  const mms = await as('supervisor')
  const id = await technician.addRequest('QA competing ' + unique())
  await mms.open('requests/' + id, 'Request #' + id)
  await expect(mms.page.getByRole('button', { name: 'Reject request ' + id })).toBeVisible()
  expect((await mms.api(`requests/${id}/approve`, 'POST', { expectedVersion: 1, expectedCycle: 1 })).status).toBeLessThan(300)
  await mms.page.getByRole('button', { name: 'Reject request ' + id }).click()
  await mms.dialog.getByLabel('Rejection reason').fill('Too late')
  await mms.confirm('Reject')
  await expect(mms.page.getByText(/The request changed. Check its latest/)).toBeVisible()
  await expect(mms.page.getByRole('button', { name: 'Reopen request ' + id })).toBeVisible()
})

test('an unknown decision result is checked before another decision', async ({ as }) => {
  const technician = await as('technician')
  const mms = await as('supervisor')
  const { page, dialog } = mms
  const id = await technician.addRequest('QA unknown ' + unique())
  await mms.open('requests/' + id, 'Request #' + id)
  const approve = page.getByRole('button', { name: 'Approve request ' + id })
  const reopen = page.getByRole('button', { name: 'Reopen request ' + id })
  await expect(approve).toBeVisible()

  // The decision is saved, but its answer and the first refresh are lost.
  await page.route(`**/api/requests/${id}/approve`, async route => { await route.fetch(); await route.abort() }, { times: 1 })
  await page.route(`**/api/requests/${id}`, route => route.fulfill({ status: 500, body: '' }), { times: 1 })
  await approve.click()
  await mms.confirm('Approve')
  await expect(page.getByText(/Refresh failed/)).toBeVisible()
  await expect(approve).toBeDisabled()
  await mms.button('Retry refresh').click()
  await expect(page.getByText(/Latest saved status: Approved/)).toBeVisible()

  // The next decision never reaches the server, so its reason is kept.
  await page.route(`**/api/requests/${id}/reopen`, route => route.abort(), { times: 1 })
  await reopen.click()
  await dialog.getByLabel('Reopening reason').fill('keep me')
  await mms.confirm('Reopen')
  await expect(dialog.getByText(/This action was not saved/)).toBeVisible()
  await expect(dialog.getByLabel('Reopening reason')).toHaveValue('keep me')
})

test('totals follow the role', async ({ as }) => {
  const technician = await as('technician')
  const supervisor = await as('supervisor')
  await supervisor.open('requests?status=Pending')
  await supervisor.listReady()
  expect(await supervisor.total()).toBeGreaterThan(0)
  const own = (await technician.api('requests/summary')).body
  const all = (await supervisor.api('requests/summary')).body
  expect(all.total).toBe(all.pending + all.approved + all.rejected)
  expect(own.total).toBeLessThan(all.total)
})
