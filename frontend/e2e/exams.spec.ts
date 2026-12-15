import { expect, test } from '@playwright/test'
import { randomUUID } from 'node:crypto'

test('administrator creates, reviews and publishes an examination', async ({ page, request }) => {
  const email = process.env.Demo__Administrator__Email!
  const password = process.env.Demo__Administrator__Password!
  const studentEmail = process.env.Demo__Student__Email!
  const base = 'http://localhost:5001/api'
  const auth = await request.post(base + '/auth/login', { data: { email, password } })
  expect(auth.ok()).toBe(true)
  const headers = { Authorization: 'Bearer ' + (await auth.json()).accessToken }
  const subjectName = 'Exam Subject ' + randomUUID().slice(0, 8)
  const subject = await request.post(base + '/subjects', { headers, data: { name: subjectName } })
  expect(subject.ok()).toBe(true)
  const subjectId = (await subject.json()).id
  const prompt = 'Which value should be selected?'
  const question = await request.post(base + '/questions', { headers, data: {
    subjectId, prompt, difficulty: 'Easy', marks: 2.5,
    options: ['First', 'Second', 'Third', 'Fourth'].map((text, index) => ({ text, isCorrect: index === 0 })),
  } })
  expect(question.ok()).toBe(true)

  await page.goto('/exams')
  await expect(page).toHaveURL(/login$/)
  await page.getByLabel('Email address').fill(email)
  await page.locator('input[name=password]').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('link', { name: 'Examinations', exact: true }).click()
  await page.getByRole('link', { name: 'Create examination' }).click()
  await page.getByRole('textbox', { name: 'Title', exact: true }).fill('Browser ' + subjectName)
  await page.getByRole('combobox', { name: 'Subject', exact: true }).selectOption({ label: subjectName })
  await page.getByRole('checkbox', { name: new RegExp('Which value should be selected') }).check()
  await page.getByRole('spinbutton', { name: 'Passing marks' }).fill('1')
  const [start, end] = await page.evaluate(() => [1, 2].map(hours => {
    const date = new Date(Date.now() + hours * 3600000)
    return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
  }))
  await page.getByLabel('Start time', { exact: true }).fill(start)
  await page.getByLabel('End time', { exact: true }).fill(end)
  await page.getByRole('searchbox', { name: 'Search eligible students' }).fill(studentEmail)
  await page.getByRole('checkbox', { name: new RegExp(studentEmail.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')) }).check()
  await page.setViewportSize({ width: 390, height: 812 })
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.getByRole('button', { name: 'Save draft' }).click()
  await expect(page.getByText('Draft created.')).toBeVisible()
  await expect(page.getByText('2.5 total · 1 to pass')).toBeVisible()
  await page.getByRole('button', { name: 'Publish examination' }).click()
  await page.getByRole('dialog').getByRole('button', { name: 'Confirm publication' }).click()
  await expect(page.getByText('Examination published.')).toBeVisible()
  await expect(page.getByText('Upcoming', { exact: true })).toBeVisible()
  await expect(page.getByRole('textbox', { name: 'Title', exact: true })).toBeDisabled()
})
