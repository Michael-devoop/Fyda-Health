import { expect, type Page, test } from '@playwright/test'

async function signIn(
  page: Page,
  {
    phoneNumber = '0911000001',
    role = 'Doctor',
  }: { phoneNumber?: string; role?: string } = {},
) {
  await page.goto('/login')
  await page.getByLabel('Phone number').fill(phoneNumber)
  await page.getByLabel('Password').fill('Passw0rd!')
  await page.getByRole('button', { name: 'Login' }).click()

  await expect(page.getByLabel('Verification code')).toBeVisible()
  await page.getByLabel('Verification code').fill('123456')
  await page.getByRole('button', { name: 'Verify' }).click()

  if (role === 'Doctor') {
    await expect(page).toHaveURL('/clinical')
    await expect(
      page.getByRole('heading', { name: 'Dashboard', level: 1 }),
    ).toBeVisible()
    return
  }

  if (role === 'LabTechnician') {
    await expect(page).toHaveURL(/\/lab\?view=dashboard$/)
    return
  }

  await expect(page).toHaveURL('/')
  await expect(page.getByRole('heading', { name: 'Dashboard', level: 1 })).toBeVisible()
}

test('staff signs in, keeps the access token out of storage, and survives reload', async ({
  page,
}) => {
  await signIn(page)

  expect(
    await page.evaluate(() => sessionStorage.getItem('fyda.staff.session')),
  ).toBeNull()
  expect(
    await page.evaluate(() => sessionStorage.getItem('fyda.staff.refresh')),
  ).not.toBeNull()

  await page.reload()
  await expect(page).toHaveURL('/clinical')
  await expect(
    page.getByRole('heading', { name: 'Dashboard', level: 1 }),
  ).toBeVisible()
})

test('doctor can open the doctor-only dashboard', async ({ page }) => {
  await signIn(page)

  await page.getByRole('link', { name: 'Dashboard', exact: true }).click()

  await expect(page).toHaveURL('/clinical')
  await expect(
    page.getByRole('heading', { name: 'Dashboard', level: 1 }),
  ).toBeVisible()
  await expect(
    page.getByRole('heading', { name: 'My queue' }),
  ).toBeVisible()
  await expect(
    page.getByRole('heading', { name: 'Needs my attention' }),
  ).toBeVisible()
})

test('doctor dashboard switches selected patient and navigates doctor sections', async ({
  page,
}) => {
  await signIn(page)

  await page.getByRole('link', { name: 'Dashboard', exact: true }).click()
  const panel = page.getByRole('complementary')
  await expect(panel).toContainText('Almaz Bekele')
  await expect(panel).toContainText('Allergies')
  await expect(panel).toContainText('Consent')

  await page.getByRole('link', { name: 'Lab results', exact: true }).click()
  await expect(page).toHaveURL('/lab-results')
  await expect(
    page.getByRole('heading', { name: 'Lab results', level: 1 }),
  ).toBeVisible()

  await page.getByRole('link', { name: 'Prescriptions', exact: true }).click()
  await expect(page).toHaveURL('/prescriptions')
  await expect(
    page.getByRole('heading', { name: 'Prescriptions', level: 1 }),
  ).toBeVisible()

  await page.getByRole('link', { name: 'My queue', exact: true }).click()
  await expect(page).toHaveURL('/queue')
  await page.getByRole('button', { name: /Open visit for/ }).nth(1).click()
  await expect(page.getByRole('complementary')).toContainText('Dawit Tesfaye')
})

test('nurse cannot open the doctor-only clinical workspace', async ({ page }) => {
  await signIn(page, { phoneNumber: '0911000002', role: 'Nurse' })

  await expect(
    page.getByRole('link', { name: 'Clinical', exact: true }),
  ).toHaveCount(0)

  await page.goto('/clinical')

  await expect(page).toHaveURL('/forbidden')
  await expect(
    page.getByRole('heading', { name: /access denied/i }),
  ).toBeVisible()
})

test('signing out clears the refresh token and returns to sign in', async ({
  page,
}) => {
  await signIn(page)

  await page.getByRole('button', { name: 'Sign out' }).first().click()

  await expect(page).toHaveURL(/\/login\?reason=manual$/)
  await expect(page.getByRole('status')).toContainText('signed out')
  expect(
    await page.evaluate(() => sessionStorage.getItem('fyda.staff.refresh')),
  ).toBeNull()
})

test('signed-out deep links redirect to sign in', async ({ page }) => {
  await page.goto('/clinical')

  await expect(page).toHaveURL(/\/login\?reason=required$/)
  await expect(
    page.getByRole('heading', { name: 'Login', level: 3 }),
  ).toBeVisible()
})

test('mock API grants consent and rotates refresh tokens', async ({ page }) => {
  await signIn(page)

  const result = await page.evaluate(async () => {
    const refreshToken = sessionStorage.getItem('fyda.staff.refresh')
    if (!refreshToken) throw new Error('Missing refresh token')

    const refreshResponse = await fetch('/api/v1/auth/staff/refresh', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken }),
    })
    const refreshed = (await refreshResponse.json()) as {
      accessToken: string
      refreshToken: string
    }
    const headers = {
      Authorization: `Bearer ${refreshed.accessToken}`,
      'Content-Type': 'application/json',
    }

    const createdResponse = await fetch('/api/v1/consents/requests', {
      method: 'POST',
      headers,
      body: JSON.stringify({
        scope: 'FullHistory',
        purpose: 'Playwright consent check',
        faydaId: '3078213602903794',
      }),
    })
    const created = (await createdResponse.json()) as { requestId: string }

    const verifyResponse = await fetch(
      `/api/v1/consents/requests/${created.requestId}/verify`,
      {
        method: 'POST',
        headers,
        body: JSON.stringify({ code: '123456' }),
      },
    )
    const grant = (await verifyResponse.json()) as { status: string }

    return {
      createdStatus: createdResponse.status,
      verifyStatus: verifyResponse.status,
      grantStatus: grant.status,
      refreshStatus: refreshResponse.status,
      rotated: refreshed.refreshToken !== refreshToken,
    }
  })

  expect(result.createdStatus).toBe(200)
  expect(result.verifyStatus).toBe(200)
  expect(result.grantStatus).toBe('Active')
  expect(result.refreshStatus).toBe(200)
  expect(result.rotated).toBe(true)
})
