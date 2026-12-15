import { expect, test, type Page } from '@playwright/test'
import { randomUUID } from 'node:crypto'

async function login(page: Page, role: string) {
  await page.goto('/admin/users')
  await expect(page).toHaveURL(/login$/)
  await page.getByLabel('Email address').fill(process.env['Demo__' + role + '__Email']!)
  await page.locator('input[name=password]').fill(process.env['Demo__' + role + '__Password']!)
  await page.getByRole('button', { name: 'Sign in' }).click()
}

async function checkWidth(page: Page) {
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
}

test('login validation, keyboard and network error', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByLabel('Email address')).toBeFocused()
  await page.keyboard.press('Tab')
  await expect(page.locator('input[name=password]')).toBeFocused()
  await page.keyboard.press('Tab')
  await page.keyboard.press('Enter')
  await expect(page.locator('input[name=password]')).toHaveAttribute('type', 'text')
  await page.route('**/api/auth/login', route => route.abort())
  await page.getByLabel('Email address').fill('sample@example.test')
  await page.locator('input[name=password]').fill(randomUUID())
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('alert')).toContainText('Unable to reach')
})

for (const role of ['Student', 'Examiner']) {
  test(role + ' profile and logout', async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 740 })
    await login(page, role)
    await expect(page).toHaveURL(role === 'Student'
      ? /student\/dashboard$/
      : /examiner\/dashboard$/)
    if (role === 'Student') await expect(page.getByText('Your examination dashboard')).toBeVisible()
    else await expect(page.getByRole('heading', { name: 'Examiner dashboard' })).toBeVisible()
    await checkWidth(page)
    await page.getByLabel('Toggle navigation').click()
    await expect(page.getByRole('link', { name: 'Users' })).toHaveCount(0)
    await page.getByText('Sign out').click()
    await expect(page).toHaveURL(/login$/)
    await checkWidth(page)
  })
}

test('live directory and account lifecycle', async ({ page }) => {
  await login(page, 'Administrator')
  await expect(page).toHaveURL(/admin\/dashboard$/)
  await expect(page.getByRole('heading', { name: 'Administrator dashboard' })).toBeVisible()
  await page.getByRole('link', { name: 'Users', exact: true }).click()
  await expect(page).toHaveURL(/admin\/users$/)
  await expect(page.getByLabel('Loading users')).toBeVisible()
  await expect(page.getByRole('table')).toBeVisible()
  await checkWidth(page)
  const email = randomUUID() + '@example.test'
  await page.getByText('Create user').click()
  const dialog = page.getByRole('dialog')
  await dialog.getByLabel('Full name').fill('Browser Student')
  await dialog.getByLabel('Email address').fill(email)
  await dialog.locator('input[name=password]').fill(randomUUID())
  await dialog.getByRole('button', { name: 'Create user' }).click()
  await expect(page.getByText('User created.')).toBeVisible()
  await page.getByLabel('Search users').fill(email)
  await page.getByLabel('Filter by role').selectOption('Student')
  await page.getByLabel('Edit ' + email).click()
  await dialog.getByLabel('Full name').fill('Edited Student')
  await dialog.getByText('Save changes').click()
  await expect(page.getByText('Edited Student')).toBeVisible()
  await page.setViewportSize({ width: 375, height: 812 })
  await checkWidth(page)
  for (const verb of ['Deactivate', 'Activate']) {
    await page.getByRole('button', { name: verb + ' ' + email, exact: true }).click()
    await dialog.getByRole('button', { name: verb + ' user' }).click()
    await expect(page.getByText('Account ' + verb.toLowerCase() + 'd.')).toBeVisible()
  }
  await page.getByLabel('Filter by status').selectOption('false')
  await expect(page.getByText('No users found')).toBeVisible()
  await page.reload()
  await expect(page).toHaveURL(/login$/)
})
