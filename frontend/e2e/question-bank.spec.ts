import { expect, test, type Page } from '@playwright/test'
import { randomUUID } from 'node:crypto'

async function signIn(page: Page, role: 'Administrator' | 'Student') {
  await page.goto('/questions')
  await expect(page).toHaveURL(/login$/)
  await page.getByLabel('Email address').fill(process.env['Demo__' + role + '__Email']!)
  await page.locator('input[name=password]').fill(process.env['Demo__' + role + '__Password']!)
  await page.getByRole('button', { name: 'Sign in' }).click()
}

test('administrator manages a subject and its questions', async ({ page }) => {
  await signIn(page, 'Administrator')
  await page.getByRole('link', { name: 'Subjects' }).click()
  const subject = 'Browser Subject ' + randomUUID().slice(0, 8)
  await page.getByRole('button', { name: 'Create subject' }).click()
  const dialog = page.getByRole('dialog')
  await dialog.getByLabel('Subject name').fill(subject)
  await dialog.getByRole('button', { name: 'Save subject' }).click()
  await expect(page.getByText('Subject created.')).toBeVisible()
  await page.getByRole('searchbox', { name: 'Search subjects' }).fill(subject)
  await page.getByRole('button', { name: 'Edit ' + subject }).click()
  await dialog.getByLabel('Description').fill('Updated subject description')
  await dialog.getByRole('button', { name: 'Save subject' }).click()
  await expect(page.getByText('Updated subject description')).toBeVisible()
  await page.getByRole('link', { name: 'Question Bank' }).click()
  await page.getByRole('button', { name: 'Create question' }).click()
  const prompt = 'Question for ' + subject
  await dialog.getByLabel('Question text').fill(prompt)
  await dialog.getByRole('combobox', { name: 'Subject', exact: true }).selectOption({ label: subject })
  await dialog.getByRole('combobox', { name: 'Difficulty' }).selectOption('Hard')
  for (let option = 1; option <= 4; option++) {
    await dialog.getByLabel('Option ' + option, { exact: true }).fill('Answer ' + option)
  }
  await dialog.getByRole('radio', { name: 'Mark option 2 correct' }).check()
  await dialog.getByRole('button', { name: 'Save question' }).click()
  await expect(page.getByText('Question created.')).toBeVisible()
  await page.getByRole('searchbox', { name: 'Search questions' }).fill(prompt)
  await page.getByLabel('Filter by difficulty').selectOption('Hard')
  await page.getByRole('button', { name: 'Edit ' + prompt }).click()
  await expect(dialog.getByRole('radio', { name: 'Mark option 2 correct' })).toBeChecked()
  await dialog.getByRole('radio', { name: 'Mark option 3 correct' }).check()
  await dialog.getByRole('button', { name: 'Save question' }).click()
  await expect(page.getByText('Question updated.')).toBeVisible()
  await page.setViewportSize({ width: 375, height: 812 })
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.getByRole('button', { name: 'Delete ' + prompt }).click()
  await dialog.getByRole('button', { name: 'Delete question' }).click()
  await expect(page.getByText('Question deleted.')).toBeVisible()
  await page.getByLabel('Toggle navigation').click()
  await page.getByRole('link', { name: 'Subjects' }).click()
  await page.getByRole('searchbox', { name: 'Search subjects' }).fill(subject)
  await page.getByRole('button', { name: 'Delete ' + subject }).click()
  await dialog.getByRole('button', { name: 'Delete subject' }).click()
  await expect(page.getByText('Subject deleted.')).toBeVisible()
})

test('student cannot open question management routes', async ({ page }) => {
  await signIn(page, 'Student')
  await expect(page).toHaveURL(/student\/dashboard$/)
  await expect(page.getByRole('link', { name: 'Question Bank' })).toHaveCount(0)
  await page.evaluate(() => {
    window.history.pushState(null, '', '/questions')
    window.dispatchEvent(new PopStateEvent('popstate'))
  })
  await expect(page).toHaveURL(/student\/dashboard$/)
})
