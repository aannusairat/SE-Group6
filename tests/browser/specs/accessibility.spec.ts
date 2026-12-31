import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Mms, type Role } from '../mms'

type Page = { route: string; open?: (mms: Mms) => Promise<unknown> }

const pages: Record<Role, Page[]> = {
  admin: [
    { route: 'dashboard' }, { route: 'reports' },
    { route: 'equipment' }, { route: 'equipment/1' }, { route: 'equipment/1/edit' }, { route: 'equipment?search=zzz' },
    { route: 'equipment/new', open: async ({ page, suggestions }) => {
      await page.getByRole('button', { name: 'Register equipment' }).click()
      await page.getByLabel('Category', { exact: true }).click()
      await expect(suggestions.first()).toBeVisible()
    } },
    { route: 'users', open: ({ page }) => page.getByRole('button', { name: /^Deactivate/ }).first().click() },
    { route: 'users/2' }, { route: 'users/2/edit' },
    { route: 'users/new', open: ({ page }) => page.getByRole('button', { name: 'Add user' }).click() },
    { route: 'activity', open: ({ page }) => page.locator('.activity-button').first().click() },
    { route: 'facility', open: async ({ compact, page }) => {
      if (compact) await page.getByRole('button', { name: 'Open navigation' }).click()
    } },
    { route: 'facility/edit' }, { route: 'spare-parts' }, { route: 'spare-parts?search=zzz' },
    { route: 'monitoring', open: ({ page }) => page.locator('.row-button').first().click() }, { route: 'monitoring?search=zzz' },
    { route: 'account', open: ({ page }) => page.getByRole('button', { name: /^Profile menu/ }).click() },
    { route: 'account/password' }, { route: 'work-orders' }, { route: 'nothing' }, { route: 'equipment/99999' },
  ],
  supervisor: [
    { route: 'dashboard' }, { route: 'reports' },
    { route: 'requests' }, { route: 'requests/new' }, { route: 'equipment' },
    { route: 'requests/5', open: ({ page }) => page.getByRole('button', { name: /^(Reject|Reopen)/ }).first().click() },
    { route: 'requests/23', open: ({ page }) => page.getByRole('button', { name: 'Create work order' }).click() },
    { route: 'work-orders' }, { route: 'work-orders/1' }, { route: 'work-orders?search=zzz' },
    { route: 'work-orders/6', open: ({ page }) => page.getByRole('button', { name: 'Reassign' }).click() },
    { route: 'work-orders/7' }, { route: 'schedules' }, { route: 'schedules?search=zzz' },
    { route: 'schedules/1', open: ({ page }) => page.getByRole('button', { name: 'Create work order' }).click() },
    { route: 'schedules/new', open: ({ page }) => page.getByRole('button', { name: 'Add schedule' }).click() },
    { route: 'spare-parts' }, { route: 'spare-parts?search=zzz' }, { route: 'equipment/1' },
    { route: 'monitoring?status=Exceeded', open: ({ page }) => page.locator('.row-button').first().click() },
    { route: 'schedules/1/edit', open: async ({ page }) => {
      await page.getByLabel('Schedule status').selectOption('Inactive')
      await page.getByRole('button', { name: 'Save changes' }).click()
    } },
  ],
  technician: [
    { route: 'work-orders' }, { route: 'work-orders/1' }, { route: 'work-orders/99999' },
    { route: 'work-orders/4', open: ({ page }) => page.getByRole('button', { name: 'Start work' }).click() },
    { route: 'work-orders/3/complete', open: async ({ page }) => {
      await page.getByLabel('Was the equipment shut down?').selectOption('yes')
      await page.getByRole('button', { name: 'Complete work' }).click()
    } },
    { route: 'requests' }, { route: 'requests/new' }, { route: 'requests/34' }, { route: 'equipment/1' },
  ],
}

async function scan({ page }: Mms) {
  // Colors are measured after the short entrance motion.
  await page.evaluate(() => Promise.all(document.getAnimations()
    .filter(animation => animation.effect?.getComputedTiming().iterations !== Infinity).map(animation => animation.finished.catch(() => {}))))
  const { violations } = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice']).analyze()
  expect(violations.map(({ id, nodes }) => id + ': ' + nodes.map(node => node.target.join(' ')).join(', '))).toEqual([])
}

for (const [role, list] of Object.entries(pages) as [Role, Page[]][]) {
  for (const { route, open } of list) {
    test(`${role} ${route} has no axe violations`, async ({ as }) => {
      const mms = await as(role)
      await mms.open(route)
      await mms.page.waitForLoadState('networkidle')
      await scan(mms)
      if (!open) return
      await open(mms)
      await scan(mms)
    })
  }
}

for (const path of ['/', '/status']) {
  test(`signed-out ${path} has no axe violations`, async ({ as }) => {
    const mms = await as()
    await mms.page.goto(path)
    await expect(mms.page.locator('h1')).toBeVisible()
    await mms.page.waitForLoadState('networkidle')
    await scan(mms)
  })
}
