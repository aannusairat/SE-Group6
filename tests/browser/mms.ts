import { test as base, expect, type Page } from '@playwright/test'

export type Role = 'admin' | 'supervisor' | 'technician'

export const password = process.env.MMS_QA_PASSWORD!
export const emailOf = (role: Role) => role + '@mms.example'
/** Session files stay outside test-results, which Playwright empties before each run. Git ignores both. */
export const sessionFile = (role: Role) => '.auth/' + role + '.json'
/** A short value that keeps the records of parallel tests apart. */
export const unique = () => Math.random().toString(36).slice(2, 8)

/** One browser page with the actions that several tests share. */
export class Mms {
  constructor(readonly page: Page) {}

  get compact() { return this.page.viewportSize()!.width < 1024 }
  get dialog() { return this.page.getByRole('dialog') }
  get rows() { return this.page.locator('.data-table tbody tr') }
  /** Leaves out the options of ordinary select boxes. */
  get suggestions() { return this.page.locator('[role=listbox] [role=option]') }
  get rowTitles() { return this.page.locator('.row-title') }

  async open(route: string, heading?: string) {
    await this.page.goto('/#' + route)
    if (heading) await this.heading(heading)
  }

  heading(name: string) {
    return expect(this.page.getByRole('heading', { level: 1, name, exact: true })).toBeVisible()
  }

  button(name: string) { return this.page.getByRole('button', { name, exact: true }) }

  search(name: string) { return this.page.getByRole('searchbox', { name, exact: true }) }

  /** Waits until the list shows the answer to its latest request. */
  async listReady() {
    await expect(this.page.locator('.data-table[aria-busy=false], .empty-state').first()).toBeVisible()
  }

  async total() {
    return Number((await this.page.locator('.pagination-range b').last().innerText()).replaceAll(',', ''))
  }

  async backToList() {
    if (this.compact) await this.page.locator('.back-link').click()
    else await this.page.locator('.crumbs a').last().click()
  }

  async confirm(name: string) {
    await this.dialog.getByRole('button', { name, exact: true }).click()
  }

  async signOut() {
    await this.page.getByRole('button', { name: /^Profile menu/ }).click()
    await this.page.locator('#account-menu').getByRole('button', { name: 'Sign out' }).click()
  }

  /** Calls the API with the session of this page. */
  api(path: string, method = 'GET', body?: unknown): Promise<{ status: number; body: any }> {
    return this.page.evaluate(async ([path, method, body]) => {
      const headers: Record<string, string> = {}
      if (method !== 'GET') {
        headers['X-CSRF-TOKEN'] = (await (await fetch('/api/auth/csrf')).json()).token
        headers['Content-Type'] = 'application/json'
      }
      const response = await fetch('/api/' + path, { method, headers, body: body ? JSON.stringify(body) : undefined })
      const text = await response.text()
      return { status: response.status, body: text ? JSON.parse(text) : null }
    }, [path, method, body] as [string, string, unknown])
  }

  async addEquipment(name: string) {
    const { status, body } = await this.api('equipment', 'POST',
      { name, status: 'Operational', category: 'Pumps', location: 'Hall', installationDate: '2020-05-06' })
    expect(status).toBe(200)
    return body.equipmentId as number
  }

  /** Saves equipment as another tab would. */
  async changeEquipment(id: number, changes: object) {
    const { equipmentId, assetTag, registeredAt, version, ...fields } = (await this.api('equipment/' + id)).body
    expect((await this.api('equipment/' + id, 'PUT', { ...fields, ...changes, expectedVersion: version })).status).toBe(204)
  }

  async addUser(fullName: string, email: string) {
    expect((await this.api('users', 'POST', { fullName, email, password, role: 'Technician' })).status).toBeLessThan(300)
    return (await this.api('users?search=' + encodeURIComponent(email))).body.items[0]
  }

  /** Submits a request for the equipment with asset tag EQP-000003. */
  async addRequest(description: string) {
    const { status, body } = await this.api('requests', 'POST', { equipmentId: 3, submissionId: crypto.randomUUID(), description })
    expect(status).toBeLessThan(300)
    return body.requestId as number
  }

  /** Creates a work order for a new approved request. Call it as a supervisor. */
  async addOrder(technician: Mms, description: string, technicianId?: number) {
    const request = await technician.addRequest(description)
    expect((await this.api(`requests/${request}/approve`, 'POST', { expectedVersion: 1, expectedCycle: 1 })).status).toBe(204)
    technicianId ??= (await technician.api('auth/me')).body.userId as number
    const { status, body } = await this.api(`requests/${request}/work-order`, 'POST',
      { expectedVersion: 2, expectedCycle: 1, technicianId, priority: 'High' })
    expect(status).toBe(200)
    return body.workOrderId as number
  }

  /** Adds a schedule for the equipment with asset tag EQP-000003. Call it as a supervisor. */
  async addSchedule(task: string, nextDueDate: string, intervalDays = 30) {
    const { status, body } = await this.api('schedules', 'POST', { equipmentId: 3, task, intervalDays, nextDueDate })
    expect(status).toBe(200)
    return body.scheduleId as number
  }

  async pickEquipment(assetTag: string) {
    const field = this.page.getByLabel('Equipment', { exact: true })
    await field.click()
    await field.fill(assetTag)
    await expect(this.suggestions).toHaveCount(1)
    await field.press('ArrowDown')
    await field.press('Enter')
  }

  async noOverflow() {
    const extra = await this.page.evaluate(() => document.documentElement.scrollWidth - innerWidth)
    expect(extra, 'horizontal overflow in pixels').toBeLessThanOrEqual(0)
  }
}

type Fixtures = {
  /** Opens MMS in a new browser context, signed in as a role or signed out. */
  as: (role?: Role) => Promise<Mms>
}

/** Every page opened through `as` must finish without script errors or horizontal overflow. */
export const test = base.extend<Fixtures>({
  as: async ({ browser }, use) => {
    const opened: Mms[] = []
    const errors: string[] = []
    await use(async role => {
      const context = await browser.newContext({ storageState: role && sessionFile(role) })
      const page = await context.newPage()
      page.on('pageerror', error => errors.push(String(error)))
      page.on('console', message => {
        // Chrome reports every refused request here. The tests check those answers themselves.
        if (message.type() === 'error' && !message.text().includes('Failed to load resource')) errors.push(message.text())
      })
      const mms = new Mms(page)
      await page.goto('/')
      await expect(page.locator('h1')).toBeVisible()
      opened.push(mms)
      return mms
    })
    if (test.info().status === test.info().expectedStatus) for (const mms of opened) await mms.noOverflow()
    for (const mms of opened) await mms.page.context().close()
    expect(errors).toEqual([])
  },
})

export { expect }
