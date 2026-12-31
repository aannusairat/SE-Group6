import { expect, test, type Role } from '../mms'

// Every list search ignores the case of English letters, and lower and upper case return the same total.
const searches: { role: Role; route: string; field: string; key: string; text: string; api: string }[] = [
  { role: 'admin', route: 'equipment', field: 'Search equipment', key: 'search', text: 'Steam boiler', api: 'equipment' },
  { role: 'admin', route: 'equipment', field: 'Search equipment', key: 'search', text: 'eqp-00000', api: 'equipment' },
  { role: 'admin', route: 'users', field: 'Search users', key: 'search', text: 'Omar Saleh', api: 'users' },
  { role: 'admin', route: 'activity', field: 'Search target', key: 'search', text: 'Centrifugal', api: 'activity' },
  { role: 'admin', route: 'activity', field: 'Performed by', key: 'actor', text: 'Rana', api: 'activity' },
  { role: 'supervisor', route: 'requests', field: 'Search requests', key: 'search', text: 'Vibration', api: 'requests' },
  { role: 'supervisor', route: 'schedules', field: 'Search schedules', key: 'search', text: 'Grease', api: 'schedules' },
  { role: 'supervisor', route: 'monitoring', field: 'Search readings', key: 'search', text: 'Vibration', api: 'monitoring' },
  { role: 'technician', route: 'requests', field: 'Search requests', key: 'search', text: 'Vibration', api: 'requests' },
]

for (const { role, route, field, key, text, api } of searches) {
  test(`${role} searches ${route} for ${text} in any letter case`, async ({ as }) => {
    const mms = await as(role)
    await mms.open(route)
    for (const typed of [text.toLowerCase(), text.toUpperCase()]) {
      await mms.search(field).fill(typed)
      await expect.poll(() => new URLSearchParams(mms.page.url().split('?')[1]).get(key)).toBe(typed)
      await mms.listReady()
      await expect.poll(async () => {
        const rows = await mms.rows.allInnerTexts()
        return rows.length > 0 && rows.every(row => row.toLowerCase().includes(text.toLowerCase()))
      }).toBe(true)
    }
    // Parallel tests may add records between the two reads.
    await expect(async () => {
      const [lower, upper] = await Promise.all([text.toLowerCase(), text.toUpperCase()].map(typed =>
        mms.api(`${api}?pageSize=1&${key}=${encodeURIComponent(typed)}`)))
      expect(lower.body.totalCount).toBeGreaterThan(0)
      expect(lower.body.totalCount).toBe(upper.body.totalCount)
    }).toPass()
  })
}

test('equipment suggestions ignore letter case', async ({ as }) => {
  const mms = await as('technician')
  await mms.open('requests/new', 'Submit maintenance request')
  await mms.pickEquipment('eqp-000003')
  await expect(mms.page.locator('#equipment-hint')).toContainText('EQP-000003')
})
