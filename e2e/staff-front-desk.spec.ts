import { expect, type Page, test } from '@playwright/test'

async function signIn(
  page: Page,
  { phoneNumber = '0911000002', role = 'Nurse' } = {},
) {
  await page.goto('/login')
  await page.getByLabel('Phone number').fill(phoneNumber)
  await page.getByLabel('Password').fill('Passw0rd!')
  await page.getByRole('button', { name: 'Continue' }).click()

  await page.getByLabel('Verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify code' }).click()

  await expect(page).toHaveURL('/')
  await expect(page.getByText(`Signed in as ${role}`)).toBeVisible()
}

test('nurse sees the front-desk board, doctors, and gates details behind consent', async ({
  page,
}) => {
  await signIn(page)

  await page.getByRole('link', { name: 'Front desk', exact: true }).click()
  await expect(page).toHaveURL('/front-desk')
  await expect(
    page.getByRole('heading', { name: 'Front desk', level: 1 }),
  ).toBeVisible()

  const consentColumn = page.getByRole('region', {
    name: 'Waiting for consent',
  })
  await expect(
    page.getByRole('region', { name: 'Vitals pending' }),
  ).toBeVisible()
  await expect(
    page.getByRole('region', { name: 'Sent to doctor' }),
  ).toBeVisible()
  await expect(page.getByRole('region', { name: 'Seen' })).toBeVisible()

  const hirutCard = consentColumn.getByRole('button', { name: /Hirut/ })
  await expect(hirutCard).toContainText('Waiting too long')
  await expect(
    consentColumn.getByRole('button', { name: /Yonas/ }),
  ).toBeVisible()

  const doctors = page.getByRole('region', { name: 'Doctors on duty' })
  await expect(doctors).toContainText('Dr. Selam Tesfaye')
  await expect(doctors).toContainText('General practice')
  await expect(doctors).toContainText('Available')
  await expect(doctors).toContainText('2 waiting')
  await expect(doctors).toContainText('Dr. Daniel Mekonnen')
  await expect(doctors).toContainText('Busy')

  const opened = page.getByRole('region', { name: 'Almaz Bekele' })
  await expect(opened).toBeVisible()
  await expect(opened).toContainText('+251 91 234 5678')
  await expect(opened.locator('[role="timer"]')).toHaveText(
    /Access: 12:\d{2} left/,
  )

  await hirutCard.click()
  const details = page.getByRole('region', {
    name: 'Patient details are hidden',
  })
  await expect(details).toBeVisible()
  await expect(details).not.toContainText('+251 91 555 0101')
  await expect(details).not.toContainText('4211987654321098')
  await expect(details.locator('li[aria-current="step"]')).toContainText(
    'OTP verified',
  )

  await page
    .getByRole('button', { name: 'Confirm OTP & consent' })
    .click()

  const unlocked = page.getByRole('region', { name: 'Hirut Alemu' })
  await expect(unlocked).toBeVisible()
  await expect(unlocked).toContainText('+251 91 555 0101')
  await expect(unlocked).toContainText('4211987654321098')
  await expect(unlocked.locator('[role="timer"]')).toHaveText(
    /Access: 1[45]:\d{2} left/,
  )
  await expect(unlocked).toContainText('Visit history')
  await expect(unlocked).toContainText('Read-only history')
  await expect(
    unlocked.getByRole('button', { name: /edit|delete|remove/i }),
  ).toHaveCount(0)

  await expect(
    page
      .getByRole('region', { name: 'Vitals pending' })
      .getByRole('button', { name: /Hirut/ }),
  ).toBeVisible()
  await expect(hirutCard).toHaveCount(0)
})

test('front-desk searches by Fayda ID, shows errors, and links new patients to intake', async ({
  page,
}) => {
  await signIn(page)
  await page.goto('/front-desk')

  const input = page.getByRole('textbox', { name: 'Enter Fayda ID' })
  await input.fill('123')
  await page.getByRole('button', { name: 'Start visit' }).click()
  await expect(page.getByRole('alert')).toHaveText(
    'Enter a valid 12 to 16 digit Fayda ID.',
  )
  await expect(input).toHaveAttribute('aria-invalid', 'true')

  await input.fill('9999888877776666')
  await page.getByRole('button', { name: 'Start visit' }).click()
  await expect(page.getByRole('alert')).toHaveText(
    'No patient found for this Fayda ID. Use New patient to register them.',
  )

  await input.fill('6250724964867341')
  await page.getByRole('button', { name: 'Start visit' }).click()
  await expect(page.getByRole('alert')).toHaveCount(0)
  await expect(
    page.getByRole('region', { name: 'Dawit Tesfaye' }),
  ).toBeVisible()
  await expect(
    page.getByRole('button', { name: /^Dawit, \d+ yrs/ }),
  ).toHaveAttribute('aria-pressed', 'true')

  await page.getByRole('link', { name: 'New patient' }).click()
  await expect(page).toHaveURL('/intake')
  await expect(
    page.getByRole('heading', { name: 'Patient intake', level: 1 }),
  ).toBeVisible()
})

test('receptionist can use the front desk while a doctor is forbidden', async ({
  page,
}) => {
  await signIn(page, {
    phoneNumber: '0911000006',
    role: 'Receptionist',
  })

  await page.getByRole('link', { name: 'Front desk', exact: true }).click()
  await expect(page).toHaveURL('/front-desk')
  await expect(
    page.getByRole('heading', { name: 'Front desk', level: 1 }),
  ).toBeVisible()

  await page.goto('/clinical')
  await expect(page).toHaveURL('/forbidden')

  await page.goto('/front-desk')
  await page.getByRole('button', { name: 'Sign out' }).first().click()
  await expect(page).toHaveURL(/\/login\?reason=manual$/)

  await page.getByLabel('Phone number').fill('0911000001')
  await page.getByLabel('Password').fill('Passw0rd!')
  await page.getByRole('button', { name: 'Continue' }).click()
  await page.getByLabel('Verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify code' }).click()
  await expect(page).toHaveURL('/')

  await expect(
    page.getByRole('link', { name: 'Front desk', exact: true }),
  ).toHaveCount(0)
  await page.goto('/front-desk')
  await expect(page).toHaveURL('/forbidden')
  await expect(
    page.getByRole('heading', { name: /access denied/i }),
  ).toBeVisible()
})

test('front desk filters the board by stage and shows the visit flow', async ({
  page,
}) => {
  await signIn(page)
  await page.goto('/front-desk')

  await expect(
    page.getByRole('region', { name: 'Visit flow' }),
  ).toContainText('Consent complete')

  await page
    .getByRole('button', { name: 'Vitals pending', exact: true })
    .click()
  await expect(
    page.getByRole('region', { name: 'Vitals pending' }),
  ).toBeVisible()
  await expect(
    page.getByRole('region', { name: 'Waiting for consent' }),
  ).toHaveCount(0)
  await expect(page.getByRole('region', { name: 'Seen' })).toHaveCount(0)

  await page.getByRole('button', { name: 'All patients', exact: true }).click()
  await expect(
    page.getByRole('region', { name: 'Waiting for consent' }),
  ).toBeVisible()
  await expect(page.getByRole('region', { name: 'Seen' })).toBeVisible()
})

test('front desk switches to Amharic', async ({ page }) => {
  await signIn(page)
  await page.goto('/front-desk')

  await page
    .getByRole('combobox', { name: 'Language' })
    .selectOption('am')

  await expect(
    page.getByRole('heading', { name: 'የመቀበያ ጠረጴዛ', level: 1 }),
  ).toBeVisible()
  await expect(
    page.getByRole('textbox', { name: 'የፋይዳ መለያ ያስገቡ' }),
  ).toBeVisible()
  await expect(
    page.getByRole('region', { name: 'በሥራ ላይ ያሉ ሐኪሞች' }),
  ).toBeVisible()
})
