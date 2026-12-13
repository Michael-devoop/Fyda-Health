import AxeBuilder from '@axe-core/playwright'
import { expect, test } from '@playwright/test'

test('staff home renders and has no serious accessibility violations', async ({ page }) => {
  await page.goto('/')

  await expect(page.getByRole('heading', { name: /staff home/i })).toBeVisible()

  const results = await new AxeBuilder({ page }).analyze()
  const serious = results.violations.filter(
    (violation) => violation.impact === 'critical' || violation.impact === 'serious',
  )

  expect(serious).toEqual([])
})
