import { expect, test } from '../mms'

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
