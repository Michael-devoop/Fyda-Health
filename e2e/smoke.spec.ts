import AxeBuilder from '@axe-core/playwright'
import { expect, test } from '@playwright/test'

test('signed-out staff are redirected to the sign-in page without accessibility violations', async ({
  page,
}) => {
  await page.goto('/')

  await expect(page).toHaveURL(/\/login\?reason=required$/)
  await expect(
    page.getByRole('heading', { name: 'Login', level: 3 }),
  ).toBeVisible()

  const results = await new AxeBuilder({ page }).analyze()
  const serious = results.violations.filter(
    (violation) => violation.impact === 'critical' || violation.impact === 'serious',
  )

  expect(serious).toEqual([])
})
