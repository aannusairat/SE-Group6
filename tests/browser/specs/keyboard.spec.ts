import type { Page } from '@playwright/test'
import { expect, sessionFile, test, type Role } from '../mms'

const routes: Record<Role, string[]> = {
  admin: ['dashboard', 'reports', 'equipment', 'equipment/1', 'equipment/1/edit', 'users', 'users/2', 'activity', 'monitoring', 'facility', 'facility/edit',
    'account', 'account/password'],
  supervisor: ['dashboard', 'requests', 'requests/5', 'work-orders', 'work-orders/6', 'schedules', 'schedules/1', 'schedules/1/edit'],
  technician: ['work-orders', 'work-orders/3', 'work-orders/3/complete', 'requests', 'requests/new', 'requests/34'],
}
const all = (Object.entries(routes) as [Role, string[]][]).flatMap(([role, list]) => list.map(route => ({ role, route })))

for (const { role, route } of all) {
  test(`${role} ${route} shows every tab stop`, async ({ as }) => {
    const mms = await as(role)
    const { page } = mms
    await mms.open(route)
    await page.reload()
    await page.waitForLoadState('networkidle')
    const seen = new Set<string>()
    for (let step = 0; step < 150; step++) {
      await page.keyboard.press('Tab')
      const stop = await page.evaluate(async () => {
        await new Promise(resolve => setTimeout(resolve, 70)) // The focus color settles.
        const element = document.activeElement as HTMLElement
        if (element === document.body) return null
        element.dataset.stop ??= crypto.randomUUID()
        const style = getComputedStyle(element)
        const bar = document.querySelector('.topbar')!.getBoundingClientRect().bottom
        const top = element.closest('.topbar, .sidebar, .skip-link') ? 0 : bar
        const visible = () => {
          const box = element.getBoundingClientRect()
          return box.width > 0 && box.bottom > top && box.top < innerHeight
        }
        // The browser scrolls smoothly to a distant stop. A stop that stays out of view still fails.
        for (const end = performance.now() + 1000; !visible() && performance.now() < end;) await new Promise(requestAnimationFrame)
        return {
          id: element.dataset.stop,
          name: (element.innerText || element.getAttribute('aria-label') || element.id).trim(),
          marked: style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0 || style.boxShadow !== 'none',
          visible: visible(),
        }
      })
      if (!stop || seen.has(stop.id)) break
      if (seen.size === 0) expect(stop.name).toBe('Skip to content')
      seen.add(stop.id)
      expect.soft(stop, stop.name).toMatchObject({ marked: true, visible: true })
    }
    expect(seen.size).toBeGreaterThan(5)
  })

  test(`${role} ${route} fits at 200% and 400% zoom`, async ({ browser }) => {
    for (const viewport of [{ width: 640, height: 400 }, { width: 320, height: 256 }]) {
      const context = await browser.newContext({ viewport, deviceScaleFactor: 1280 / viewport.width, storageState: sessionFile(role) })
      const page = await context.newPage()
      const extra = () => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)
      await page.goto('/#' + route)
      await expect(page.locator('.content h1')).toBeVisible()
      await page.waitForLoadState('networkidle')
      expect(await extra()).toBeLessThanOrEqual(0)
      // WCAG 1.4.12 text spacing.
      await page.addStyleTag({ content: '* { line-height: 1.5 !important; letter-spacing: .12em !important; word-spacing: .16em !important }' })
      expect(await extra()).toBeLessThanOrEqual(0)
      await context.close()
    }
  })
}

/** Records the longest animation or transition of each frame, then returns and clears it. */
async function recordMotion(page: Page) {
  await page.addInitScript(() => {
    const motion = Object.assign(window, { longest: 0 })
    const watch = () => {
      for (const animation of document.getAnimations())
        motion.longest = Math.max(motion.longest, Number(animation.effect!.getComputedTiming().duration))
      requestAnimationFrame(watch)
    }
    watch()
  })
  return () => page.evaluate(async () => {
    await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))
    const motion = window as unknown as { longest: number }
    const { longest } = motion
    motion.longest = 0
    return longest
  })
}

for (const reducedMotion of ['no-preference', 'reduce'] as const) {
  test(`motion follows the system setting: ${reducedMotion}`, async ({ browser }) => {
    const open = async (role?: Role, width = 1280) => {
      const context = await browser.newContext({
        reducedMotion, viewport: { width, height: 800 }, storageState: role && sessionFile(role),
      })
      const page = await context.newPage()
      const longest = await recordMotion(page)
      const check = async (place: string) => {
        const duration = await longest()
        if (reducedMotion === 'reduce') expect.soft(duration, place).toBeLessThanOrEqual(1)
        else expect.soft(duration, place).toBeGreaterThan(1)
      }
      await page.goto('/')
      await expect(page.locator('h1')).toBeVisible()
      await check('first page')
      return { page, check, dialog: page.getByRole('dialog') }
    }

    const login = await open()
    await login.page.getByRole('button', { name: 'Sign in' }).click()
    await expect(login.page.locator('.field-invalid')).toHaveCount(2)
    await login.check('field errors')

    const { page, check, dialog } = await open('admin')
    await page.getByRole('button', { name: 'Collapse navigation' }).click()
    await expect(page.getByRole('button', { name: 'Expand navigation' })).toBeVisible()
    await check('sidebar')
    await page.getByRole('link', { name: 'Users' }).click()
    await page.getByRole('button', { name: /^Deactivate/ }).first().click()
    await expect(dialog).toBeVisible()
    await check('confirmation dialog')
    await page.keyboard.press('Escape')
    await expect(dialog).toHaveCount(0)
    await page.getByRole('link', { name: 'Activity log' }).click()
    await page.locator('.activity-button').first().click()
    await expect(dialog).toBeVisible()
    await check('details panel')

    const phone = await open('admin', 390)
    await phone.page.getByRole('button', { name: 'Open navigation' }).click()
    await expect(phone.dialog).toBeVisible()
    await phone.check('phone menu')

    for (const opened of [login, { page }, phone]) await opened.page.context().close()
  })
}
