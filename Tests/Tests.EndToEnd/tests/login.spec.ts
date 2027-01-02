import { test, expect } from '@playwright/test'


test('shows the login form', async ({ page }) => {
  await page.goto('/')


  await expect(
    page.getByRole('heading', { name: 'Log in' }),
  ).toBeVisible()


  await expect(page.getByLabel('Username')).toBeEditable()
  await expect(page.getByLabel('Password')).toBeEditable()


  await expect(
    page.getByRole('button', { name: 'Log in' }),
  ).toBeEnabled()
})


test('logs in with valid credentials', async ({ page }) => {
  await page.goto('/')


  await page.getByLabel('Username').fill('user1')
  await page.getByLabel('Password').fill('password1')
  await page.getByRole('button', { name: 'Log in' }).click()


  await expect(page.getByRole('heading', { name: 'Cars', exact: true })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Log out' })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Log in' })).not.toBeVisible()
})


test('shows an error for wrong credentials', async ({ page }) => {
  await page.goto('/')


  await page.getByLabel('Username').fill('a')
  await page.getByLabel('Password').fill('a')
  await page.getByRole('button', { name: 'Log in' }).click()


  await expect(page.getByRole('alert')).toHaveText('Wrong username or password.')
  await expect(page.getByRole('heading', { name: 'Log in' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Log out' })).not.toBeVisible()
})
