import { expect, type Page, test } from '@playwright/test'

async function signIn(page: Page) {
  await page.goto('/login')
  await page.getByLabel('Phone number').fill('0911000001')
  await page.getByLabel('Password').fill('Passw0rd!')
  await page.getByRole('button', { name: 'Login' }).click()
  await page.getByLabel('Verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify' }).click()
  await expect(page).toHaveURL('/clinical')
  await expect(
    page.getByRole('heading', { name: 'Dashboard', level: 1 }),
  ).toBeVisible()
}

test('staff requests consent and the patient approves it', async ({ page }) => {
  await signIn(page)

  await page.getByRole('link', { name: 'Patients', exact: true }).click()
  await expect(page).toHaveURL('/patients')
  await expect(
    page.getByRole('heading', { name: 'Patient search' }),
  ).toBeVisible()

  await page
    .getByLabel('Fayda ID or patient name')
    .fill('3078213602903794')
  await page.getByRole('button', { name: 'Search' }).click()
  await expect(page.getByText('Almaz Bekele')).toBeVisible()

  await page.getByRole('link', { name: 'Request consent' }).click()
  await expect(
    page.getByRole('heading', { name: 'Request patient consent' }),
  ).toBeVisible()

  await page
    .getByLabel('Purpose of access')
    .fill('Review medication history before today’s consultation.')
  await page.getByRole('button', { name: 'Send consent request' }).click()

  await expect(page).toHaveURL(
    /\/consent\/requests\/[^/]+\/waiting(\?|$)/,
  )
  await expect(
    page.getByRole('heading', { name: 'Waiting for Almaz Bekele' }),
  ).toBeVisible()
  await expect(page.getByRole('timer')).toBeVisible()

  await page.getByRole('link', { name: 'Continue to Fayda' }).click()
  await expect(page).toHaveURL(/\/consent\/fayda\/callback\?/)
  await page.getByLabel('Fayda verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify with Fayda' }).click()

  await expect(page).toHaveURL(/\/consent\/approval\/.+/)
  await expect(
    page.getByRole('heading', { name: /Almaz Bekele, review this request/ }),
  ).toBeVisible()
  await expect(page.getByRole('timer')).toBeVisible()
  await expect(page.getByText('Full medical history')).toBeVisible()
  await expect(page.getByText('Fyda Health Central')).toBeVisible()

  await page.getByRole('button', { name: 'Approve and share' }).click()

  await expect(page).toHaveURL(/\/patients\?reason=approved$/)
  await expect(page.getByRole('status')).toContainText('Consent approved')
})

test('Fayda callback and approval prompt open without a staff session', async ({
  page,
}) => {
  await page.goto(
    '/consent/fayda/callback?requestId=request-1&state=state-1',
  )
  await expect(page).not.toHaveURL(/\/login/)
  await expect(
    page.getByRole('heading', { name: 'Patient sign-in' }),
  ).toBeVisible()
  await expect(page.getByLabel('Fayda verification code')).toBeVisible()

  await page.addInitScript(() => {
    sessionStorage.setItem(
      'fyda.consent.approval.request-1',
      JSON.stringify({
        requestId: 'request-1',
        approvalToken: 'approval-token',
        patientName: 'Almaz Bekele',
        facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
        scope: 'FullHistory',
        purpose: 'Continuity of care',
        expiresAt: new Date(Date.now() + 5 * 60_000).toISOString(),
      }),
    )
  })
  await page.goto('/consent/approval/request-1')

  await expect(page).not.toHaveURL(/\/login/)
  await expect(
    page.getByRole('heading', { name: /Almaz Bekele, review this request/ }),
  ).toBeVisible()
  await expect(
    page.getByRole('button', { name: 'Approve and share' }),
  ).toBeVisible()
})

test('the patient can decline and no approval is retained', async ({ page }) => {
  await signIn(page)

  await page.goto('/patients')
  await page
    .getByLabel('Fayda ID or patient name')
    .fill('Almaz Bekele')
  await page.getByRole('button', { name: 'Search' }).click()
  await page.getByRole('link', { name: 'Request consent' }).click()

  await page
    .getByLabel('Purpose of access')
    .fill('Second opinion review.')
  await page.getByRole('button', { name: 'Send consent request' }).click()
  await page.getByRole('link', { name: 'Continue to Fayda' }).click()
  await page.getByLabel('Fayda verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify with Fayda' }).click()

  await expect(page).toHaveURL(/\/consent\/approval\/.+/)
  const approvalUrl = page.url()
  const requestId = approvalUrl.split('/').pop()
  if (!requestId) throw new Error('Missing request ID in approval URL')

  await page.getByRole('button', { name: 'Decline' }).click()

  await expect(page).toHaveURL(/\/patients\?reason=declined$/)
  await expect(page.getByRole('status')).toContainText('Consent declined')
  expect(
    await page.evaluate(
      (id) =>
        sessionStorage.getItem(`fyda.consent.approval.${id}`),
      requestId,
    ),
  ).toBeNull()
})
