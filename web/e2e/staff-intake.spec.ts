import { expect, type Page, test } from '@playwright/test'

async function signIn(
  page: Page,
  { phoneNumber = '0911000002', role = 'Nurse' } = {},
) {
  await page.goto('/login')
  await page.getByLabel('Phone number').fill(phoneNumber)
  await page.getByLabel('Password').fill('Passw0rd!')
  await page.getByRole('button', { name: 'Login' }).click()

  await page.getByLabel('Verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify' }).click()

  if (role === 'Doctor') {
    await expect(page).toHaveURL('/clinical')
    return
  }

  await expect(page).toHaveURL('/')
  await expect(page.getByRole('heading', { name: 'Dashboard', level: 1 })).toBeVisible()
}

test('nurse runs a full intake from Fayda lookup to doctor queue', async ({
  page,
}) => {
  await signIn(page)

  await page.getByRole('link', { name: 'Patient intake', exact: true }).click()
  await expect(page).toHaveURL('/intake')
  await expect(
    page.getByRole('heading', { name: 'Patient intake', level: 1 }),
  ).toBeVisible()

  await page.getByLabel('Fayda ID', { exact: true }).fill('3078213602903794')
  await page.getByRole('button', { name: 'Look up patient' }).click()

  await expect(
    page.getByRole('heading', { name: 'Patient identified' }),
  ).toBeVisible()
  await expect(page.getByText('Almaz Bekele')).toBeVisible()
  await expect(
    page.getByText(/no history at Fyda Health Central/i),
  ).toBeVisible()

  await page.getByRole('button', { name: 'Continue to visit' }).click()
  await expect(
    page.getByRole('heading', { name: 'Visit details and vitals' }),
  ).toBeVisible()

  await page.getByLabel('Reason for visit').fill('Fever and headache')
  await page.getByLabel(/consent to this visit/i).check()
  await page.getByLabel('Weight (kg)').fill('62')
  await page.getByLabel('Systolic (mmHg)').fill('118')
  await page.getByLabel('Diastolic (mmHg)').fill('76')
  await page.getByLabel('Temperature (°C)').fill('38.2')

  await page.getByRole('button', { name: 'Open visit and continue' }).click()

  await expect(
    page.getByRole('heading', { name: 'Route to a doctor' }),
  ).toBeVisible()
  await expect(page.getByLabel('Doctor')).toHaveValue(
    '22222222-2222-4222-8222-222222222201',
  )
  await page.getByRole('button', { name: 'Send to doctor queue' }).click()

  await expect(
    page.getByRole('heading', { name: 'Patient routed' }),
  ).toBeVisible()
  await expect(
    page.getByText(
      'Almaz Bekele is in the queue for Dr. Selam Tesfaye.',
    ),
  ).toBeVisible()
  await expect(page.getByText('In queue')).toBeVisible()
  await expect(page.getByText('118/76')).toBeVisible()

  await page.getByRole('button', { name: 'Start another patient' }).click()
  await expect(
    page.getByRole('button', { name: 'Look up patient' }),
  ).toBeVisible()
})

test('nurse registers a missing patient and continues to the visit', async ({
  page,
}) => {
  await signIn(page)
  await page.goto('/intake')

  await page.getByLabel('Fayda ID', { exact: true }).fill('9999000011112222')
  await page.getByRole('button', { name: 'Look up patient' }).click()

  await expect(
    page.getByRole('heading', { name: 'No patient found' }),
  ).toBeVisible()
  await expect(
    page.getByRole('heading', { name: 'Register patient' }),
  ).toBeVisible()

  await page.getByLabel('Full name').fill('Hirut Alemu')
  await page.getByLabel('Date of birth').fill('1992-07-15')
  await page.getByLabel('Sex').selectOption('Female')
  await page.getByLabel('Phone number').fill('+251 91 555 0101')
  await page.getByLabel('Region').fill('Addis Ababa')
  await page.getByRole('button', { name: 'Register patient' }).click()

  await expect(
    page.getByRole('heading', { name: 'Patient identified' }),
  ).toBeVisible()
  await expect(page.getByText('Hirut Alemu')).toBeVisible()
  await expect(
    page.getByText(/no history at Fyda Health Central/i),
  ).toBeVisible()

  await page.getByRole('button', { name: 'Continue to visit' }).click()
  await expect(
    page.getByRole('heading', { name: 'Visit details and vitals' }),
  ).toBeVisible()
})

test('doctor cannot open patient intake', async ({ page }) => {
  await signIn(page, { phoneNumber: '0911000001', role: 'Doctor' })

  await expect(
    page.getByRole('link', { name: 'Patient intake', exact: true }),
  ).toHaveCount(0)

  await page.goto('/intake')

  await expect(page).toHaveURL('/forbidden')
  await expect(
    page.getByRole('heading', { name: /access denied/i }),
  ).toBeVisible()
})
