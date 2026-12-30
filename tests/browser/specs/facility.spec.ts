import { expect, test } from '../mms'

test('an administrator edits the facility at every width', async ({ as }, { project }) => {
  // MMS has one facility record, so parallel projects would conflict with each other.
  test.skip(project.name !== 'desktop-1280', 'Runs once and covers every width.')
  const mms = await as('admin')
  const { page } = mms
  const phone = page.getByLabel('Contact phone')
  const mail = page.getByLabel('Contact email')

  for (const width of [360, 390, 768, 1280, 1920]) {
    await test.step('width ' + width, async () => {
      await page.setViewportSize({ width, height: 900 })
      const edit = async () => {
        await mms.open('facility', 'Facility')
        await page.getByRole('link', { name: 'Edit facility' }).click()
        await mms.heading('Edit facility')
      }
      const saved = `+962 5 ${width} 001`
      await edit()
      await phone.fill(saved)
      await mms.button('Save changes').click()
      await expect(page.getByText('Facility updated.').last()).toBeVisible()
      await expect(page.getByText(saved)).toBeVisible()
      await edit()
      await mms.button('Save changes').click()
      await expect(page.getByText('No changes to save. The facility is unchanged.').last()).toBeVisible()

      await edit()
      const { version, name, location, description, contactEmail } = (await mms.api('facility')).body
      const other = `+962 5 000 ${width}`
      expect((await mms.api('facility', 'PUT',
        { name, location, description, contactEmail, contactPhone: other, expectedVersion: version })).status).toBe(204)
      await mail.fill('qa@mms.example')
      await mms.button('Save changes').click()
      await page.getByRole('button', { name: 'Compare with saved values' }).click()
      await page.getByRole('button', { name: 'Use saved values' }).click()
      await expect(phone).toHaveValue(other)
      await mail.fill('bad@')
      await mms.button('Save changes').click()
      await expect(page.getByText('Enter an email address like')).toBeVisible()
      await mms.noOverflow()
      await mms.button('Cancel').click()
      await mms.confirm('Discard changes')
    })
  }
})
