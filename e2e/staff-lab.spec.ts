import { expect, type Page, test } from '@playwright/test'

async function signIn(
  page: Page,
  { phoneNumber = '0911000003', role = 'LabTechnician' } = {},
) {
  await page.goto('/login')
  await page.getByLabel('Phone number').fill(phoneNumber)
  await page.getByLabel('Password').fill('Passw0rd!')
  await page.getByRole('button', { name: 'Login' }).click()

  await page.getByLabel('Verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify' }).click()

  if (role === 'LabTechnician') {
    await expect(page).toHaveURL(/\/lab\?view=dashboard$/)
    return
  }

  if (role === 'Doctor') {
    await expect(page).toHaveURL('/clinical')
    return
  }

  await expect(page).toHaveURL('/')
  await expect(page.getByRole('heading', { name: 'Dashboard', level: 1 })).toBeVisible()
}

function summaryCard(page: Page, label: string) {
  return page
    .getByRole('region', { name: 'Order summary' })
    .locator('article')
    .filter({ hasText: label })
}

test('lab technician works through summary, result, flag, notify, and correction', async ({
  page,
}) => {
  await signIn(page)

  for (const name of ['Dashboard', 'Open orders', 'Completed', 'Corrections']) {
    await expect(page.getByRole('link', { name, exact: true })).toBeVisible()
  }
  await expect(
    page.getByRole('link', { name: 'Front desk', exact: true }),
  ).toHaveCount(0)

  await page.getByRole('link', { name: 'Dashboard', exact: true }).click()
  await expect(page).toHaveURL(/\/lab\?view=dashboard$/)
  await expect(
    page.getByRole('heading', { name: 'Laboratory workbench', level: 1 }),
  ).toBeVisible()

  await expect(summaryCard(page, 'Ordered')).toContainText('8')
  await expect(summaryCard(page, 'In progress')).toContainText('3')
  await expect(summaryCard(page, 'Resulted today')).toContainText('14')
  await expect(summaryCard(page, 'Corrections')).toContainText('1')

  const openList = page.getByRole('region', { name: 'Open lab orders' })
  await expect(openList.getByRole('button', { name: /^Alem / })).toHaveAttribute(
    'aria-pressed',
    'true',
  )
  await expect(openList.locator('li button').filter({ hasText: 'Urgent' })).toHaveCount(
    8,
  )
  await expect(openList.getByRole('button', { name: /^Alem / })).toContainText(
    '38 min waiting',
  )

  const form = page.getByRole('region', { name: 'Result form' })
  await expect(form).toBeVisible()
  await expect(form).toContainText('Complete blood count')
  await expect(form).toContainText('Dr. Selam Tesfaye')
  await expect(form).toContainText('12.0–16.0 g/dL')
  await expect(form.getByRole('timer')).toHaveText(/Access: 12:\d{2} left/)

  const valueInput = form.getByRole('textbox', { name: 'Result value' })
  await valueInput.fill('17.2')
  await expect(form.getByText('High', { exact: true })).toBeVisible()
  await valueInput.fill('10.2')
  await expect(form.getByText('Low', { exact: true })).toBeVisible()
  await valueInput.fill('13.2')
  await expect(form.getByText('Within range', { exact: true })).toBeVisible()

  await form.locator('input[type="file"]').setInputFiles({
    name: 'cbc-alem.pdf',
    mimeType: 'application/pdf',
    buffer: Buffer.from('%PDF-1.4 demo'),
  })
  await expect(form).toContainText('Selected report: cbc-alem.pdf')

  await form.getByLabel('Status').selectOption('preliminary')
  await form.getByRole('button', { name: 'Save result' }).click()
  await expect(page.getByRole('status')).toContainText('Result saved')
  await expect(summaryCard(page, 'In progress')).toContainText('4')
  await expect(form.getByRole('button', { name: 'Notify doctor' })).toBeEnabled()

  await form.getByRole('button', { name: 'Notify doctor' }).click()
  await expect(page.getByRole('status')).toContainText('Doctor notified')
  await expect(form.getByRole('button', { name: 'Doctor notified' })).toBeDisabled()

  await form.getByLabel('Status').selectOption('final')
  await form.getByRole('button', { name: 'Save result' }).click()
  await expect(page.getByRole('status')).toContainText('Result saved')
  await expect(summaryCard(page, 'Ordered')).toContainText('7')
  await expect(summaryCard(page, 'In progress')).toContainText('3')
  await expect(summaryCard(page, 'Resulted today')).toContainText('15')
  await expect(openList.locator('li button').filter({ hasText: /^Alem / })).toHaveCount(0)

  await page.getByRole('link', { name: 'Completed', exact: true }).click()
  await expect(page).toHaveURL(/\/lab\?view=completed$/)
  const finished = page.getByRole('region', { name: 'Finished result' })
  await expect(finished).toBeVisible()
  await expect(finished).toContainText('13.2 g/dL')
  await expect(finished).toContainText('cbc-alem.pdf')
  await expect(finished).toContainText('Original result stays visible')
  await expect(
    finished.getByRole('button', { name: /edit|delete|remove/i }),
  ).toHaveCount(0)

  await finished.getByRole('button', { name: 'Add correction' }).click()
  await finished.getByLabel('Result value').fill('14.4')
  await finished.getByRole('button', { name: 'Save correction' }).click()
  await expect(page.getByRole('status')).toContainText('Correction added')
  await expect(finished).toContainText('Correction 1')
  await expect(finished).toContainText('14.4 g/dL')
  await expect(finished).toContainText('Original result stays visible')
  await expect(finished).toContainText('13.2 g/dL')
  await expect(summaryCard(page, 'Corrections')).toContainText('2')
})

test('completed and correction views filter by test and keep originals visible', async ({
  page,
}) => {
  await signIn(page)

  await page.getByRole('link', { name: 'Completed', exact: true }).click()
  const completed = page.getByRole('region', { name: 'Completed results' })
  await expect(completed).toBeVisible()
  await expect(completed).toContainText('14 orders')

  await completed.getByLabel('Test').selectOption('hba1c')
  await expect(completed).toContainText('2 orders')
  await completed.getByRole('button', { name: /^Dawit / }).click()

  const finished = page.getByRole('region', { name: 'Finished result' })
  await expect(finished).toBeVisible()
  await expect(finished).toContainText('7.4 %')
  await expect(finished).toContainText('Correction 1')
  await expect(finished).toContainText('7.1 %')
  await expect(finished).toContainText('Original result stays visible')

  await page.getByRole('link', { name: 'Corrections', exact: true }).click()
  const corrections = page.getByRole('region', { name: 'Corrections' })
  await expect(corrections).toBeVisible()
  await expect(corrections).toContainText('1 order')
  await expect(
    corrections.getByRole('button', { name: /^Dawit / }),
  ).toContainText('1 correction')
  await expect(finished).toContainText('7.4 %')
})

test('result form locks once the access timer expires', async ({ page }) => {
  await page.clock.install()
  await signIn(page)
  await page.goto('/lab')

  const form = page.getByRole('region', { name: 'Result form' })
  await expect(form.getByRole('timer')).toHaveText(/Access: 12:\d{2} left/)
  await page.clock.fastForward(13 * 60 * 1000)

  await expect(form.getByRole('alert')).toHaveText(
    'Access expired. This result form is locked.',
  )
  await expect(form.getByRole('timer')).toContainText('0:00 left')
  await expect(form.getByRole('textbox', { name: 'Result value' })).toBeDisabled()
  await expect(form.getByLabel('Status')).toBeDisabled()
  await expect(form.getByRole('button', { name: 'Save result' })).toBeDisabled()
  await expect(form.getByRole('button', { name: 'Notify doctor' })).toBeDisabled()
})

test('lab hub search narrows the queue and clears back to all orders', async ({
  page,
}) => {
  await signIn(page)
  await page.goto('/lab?view=open')

  const openList = page.getByRole('region', { name: 'Open lab orders' })
  await expect(openList.getByRole('button', { name: /^Alem / })).toBeVisible()

  await page.getByRole('button', { name: 'Search orders', exact: true }).click()
  await page
    .getByRole('searchbox', { name: 'Search orders' })
    .fill('Dawit')
  await expect(openList.getByRole('button', { name: /^Dawit / })).toBeVisible()
  await expect(openList.getByRole('button', { name: /^Alem / })).toHaveCount(0)

  await page.getByRole('button', { name: 'Close search' }).click()
  await expect(openList.getByRole('button', { name: /^Alem / })).toBeVisible()
})

test('lab workbench is gated to laboratory technicians', async ({ page }) => {  await signIn(page)
  await page.goto('/clinical')
  await expect(page).toHaveURL('/forbidden')

  const doctorPage = await page.context().newPage()
  await signIn(doctorPage, {
    phoneNumber: '0911000001',
    role: 'Doctor',
  })
  for (const name of ['Open orders', 'Completed', 'Corrections']) {
    await expect(
      doctorPage.getByRole('link', { name, exact: true }),
    ).toHaveCount(0)
  }
  await doctorPage.goto('/lab')
  await expect(doctorPage).toHaveURL('/forbidden')
  await doctorPage.close()
})
