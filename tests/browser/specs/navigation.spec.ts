import { expect, test, unique } from '../mms'

const roles = [
  { role: 'admin', start: 'Dashboard', links: 9, closed: ['requests', 'work-orders', 'schedules'] },
  { role: 'supervisor', start: 'Dashboard', links: 9, closed: ['users', 'activity', 'facility'] },
  { role: 'technician', start: 'My work orders', links: 4, closed: ['users', 'activity', 'facility', 'schedules', 'monitoring', 'dashboard', 'reports'] },
] as const

for (const { role, start, links, closed } of roles) {
  test(role + ' sees only the allowed pages', async ({ as }) => {
    const mms = await as(role)
    const { page, dialog } = mms
    await mms.heading(start)

    if (mms.compact) {
      const menu = page.getByRole('button', { name: 'Open navigation' })
      await menu.click()
      await expect(dialog.locator('.wordmark')).toHaveText('MMS')
      await expect(dialog.locator('.nav-links a')).toHaveCount(links)
      await expect(dialog.getByRole('button', { name: 'Sign out' })).toBeVisible()
      await page.keyboard.press('Escape')
      await expect(dialog).toHaveCount(0)
      await expect(menu).toBeFocused()
      await menu.click()
      await dialog.getByRole('link', { name: 'My account' }).click()
      await mms.heading('My account')
      await expect(dialog).toHaveCount(0)
    } else {
      const sidebar = page.locator('.sidebar')
      await expect(sidebar.locator('.wordmark')).toHaveText('MMS')
      await expect(sidebar.locator('.nav-links a')).toHaveCount(links)
      await expect(sidebar.getByRole('button', { name: 'Sign out' })).toBeVisible()
      await page.getByRole('button', { name: 'Collapse navigation' }).click()
      await page.reload()
      await mms.heading(start)
      await expect(page.getByRole('button', { name: 'Expand navigation' })).toBeVisible()
      expect((await sidebar.boundingBox())!.width).toBeLessThan(100)
      await expect(sidebar.getByRole('link', { name: 'My account' })).toHaveCount(1)
      await expect(sidebar.locator('.wordmark')).toBeVisible()
    }

    await page.getByRole('button', { name: /^Profile menu/ }).click()
    await expect(page.locator('#account-menu').getByRole('button', { name: 'Sign out' })).toBeVisible()
    await page.keyboard.press('Escape')
    await expect(page.locator('#account-menu')).toHaveCount(0)

    for (const route of closed) {
      await mms.open(route, 'No access to this page')
      expect((await mms.api(route)).status).toBe(403)
    }
    await mms.open('nothing', 'Page not found')
  })
}

// Every detail and nested page, with the page that its back link opens. The first record of a list stands for all of them.
const nested = {
  admin: [
    ['equipment/new', 'Back to equipment', 'Equipment'], ['equipment/:equipmentId', 'Back to equipment', 'Equipment'],
    ['equipment/:equipmentId/edit', 'Back to equipment details'], ['users/new', 'Back to users', 'Users'], ['users/:userId', 'Back to users', 'Users'],
    ['users/:userId/edit', 'Back to user details', 'User details'], ['spare-parts/new', 'Back to spare parts', 'Spare parts'],
    ['spare-parts/:sparePartId', 'Back to spare parts', 'Spare parts'], ['spare-parts/:sparePartId/edit', 'Back to spare part details'],
    ['facility/edit', 'Back to facility', 'Facility'], ['account/password', 'Back to my account', 'My account'],
  ],
  supervisor: [
    ['requests/:requestId', 'Back to maintenance requests', 'Maintenance requests'], ['work-orders/:workOrderId', 'Back to work orders', 'Work orders'],
    ['schedules/new', 'Back to preventive maintenance', 'Preventive maintenance'], ['schedules/:scheduleId', 'Back to preventive maintenance', 'Preventive maintenance'],
    ['schedules/:scheduleId/edit', 'Back to schedule details'], ['equipment/new', 'Back to equipment', 'Equipment'],
  ],
  technician: [
    ['work-orders/:workOrderId', 'Back to my work orders', 'My work orders'], ['work-orders/:workOrderId/complete', 'Back to work order details'],
    ['requests/new', 'Back to my maintenance requests', 'My maintenance requests'], ['requests/:requestId', 'Back to my maintenance requests', 'My maintenance requests'],
  ],
} as const

for (const role of ['admin', 'supervisor', 'technician'] as const) {
  test(role + ' has one link back on every detail and nested page', async ({ as }) => {
    const mms = await as(role)
    if (role === 'admin') await mms.api('spare-parts', 'POST', { name: 'QA back ' + unique(), description: null, unitPrice: 1, stockQuantity: 1 })
    const ids: Record<string, number> = {}
    for (const [route, name, heading] of nested[role]) {
      const [, section, key] = route.match(/^([^/]+)\/(?::(\w+))?/)!
      if (key) ids[key] ??= (await mms.api(section)).body.items[0][key]
      const target = key ? route.replace(':' + key, String(ids[key])) : route
      await mms.open(target)
      // The loaded record replaces the loading page and its link.
      await expect(mms.page.locator('h1')).toBeVisible()
      await expect(mms.page.locator('.skeleton')).toHaveCount(0)
      const back = mms.page.getByRole('link', { name: /^Back to / })
      await expect(back, route).toHaveCount(1)
      await expect(back, route).toBeVisible()
      await expect(back).toHaveAccessibleName(name)
      // The keyboard reaches it and it moves the focus to the new page.
      await back.focus()
      await mms.page.keyboard.press('Enter')
      if (heading) await mms.heading(heading)
      else await expect(mms.page).toHaveURL(new RegExp('#' + target.replace(/\/\w+$/, '') + '$'))
      await expect(mms.page.locator('h1')).toBeFocused()
    }
  })
}

test('the link back keeps the list as it was and asks before unsaved changes are lost', async ({ as }) => {
  const mms = await as('admin')
  const { page, dialog } = mms
  await mms.open('equipment?status=Operational&size=25', 'Equipment')
  await mms.rowTitles.first().click()
  await page.getByRole('link', { name: 'Edit equipment' }).click()
  const name = page.getByLabel('Equipment name')
  const draft = 'QA draft ' + unique()
  await name.fill(draft)
  const back = page.getByRole('link', { name: /^Back to / })
  await back.click()
  await expect(dialog).toContainText('Discard unsaved changes?')
  await mms.confirm('Keep editing')
  await expect(name).toHaveValue(draft)
  await back.click()
  await mms.confirm('Discard changes')
  await expect(page).toHaveURL(/#equipment\/\d+$/)
  await back.click()
  await expect(page).toHaveURL(/#equipment\?status=Operational&size=25$/)
  await expect(page.locator('.pagination-size select')).toHaveValue('25')
})

test('a missing record and a loading page show no needless link back', async ({ as }) => {
  const mms = await as('admin')
  await mms.open('equipment/999999', 'Equipment details')
  await expect(mms.page.getByText('This equipment record does not exist')).toBeVisible()
  await expect(mms.page.getByRole('link', { name: 'Back to equipment' })).toHaveCount(1)
  let release = () => {}
  const held = new Promise<void>(resolve => { release = resolve })
  await mms.page.route('**/api/facility', async route => { await held; await route.continue() })
  await mms.open('facility', 'Facility')
  await expect(mms.page.getByRole('link', { name: /^Back to / })).toHaveCount(0)
  release()
  await expect(mms.page.getByRole('link', { name: 'Edit facility' })).toBeVisible()
})
