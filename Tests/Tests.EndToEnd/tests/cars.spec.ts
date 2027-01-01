import { randomUUID } from 'node:crypto'
import { test, expect, type Page } from '@playwright/test'


async function findCarRow(page: Page, name: string) {
  await expect(page.getByRole('heading', { name: 'Cars', exact: true })).toBeVisible()
  await expect(page.getByRole('table')).toBeVisible()
  await page.reload()
  const pagination = page.getByRole('navigation', { name: 'Pages' })
  await expect(pagination).toBeVisible()
  const lastPage = pagination.getByRole('button', { name: 'Last', exact: true })
  if (await lastPage.isEnabled()) {
    await lastPage.click()
  }


  const row = page.getByRole('row').filter({
    has: page.getByRole('cell', { name, exact: true }),
  })
  await expect(row).toBeVisible()
  return row
}


test.beforeEach(async ({ page }) => {
  await page.goto('/')
  await page.getByLabel('Username').fill('user1')
  await page.getByLabel('Password').fill('password1')
  await page.getByRole('button', { name: 'Log in' }).click()
  await page.getByRole('button', { name: 'New car', exact: true }).click()
})


test('opens the new car form', async ({ page }) => {
  await expect(page.getByRole('heading', { name: 'New car' })).toBeVisible()
  await expect(page.getByLabel('Manufacturer')).toBeEditable()
  await expect(page.getByLabel('Model')).toBeEditable()
  await expect(page.getByLabel('Year')).toBeEditable()
  await expect(page.getByLabel('Price')).toBeEditable()
  await expect(page.getByRole('button', { name: 'Save', exact: true })).toBeEnabled()
})


test('creates, updates and deletes a car', async ({ page }) => {
  const car = {
    manufacturer: 'Toyota',
    name: `E2E-${randomUUID()}`,
    year: 2020,
    price: 15000,
  }


  await page.getByLabel('Manufacturer').fill(car.manufacturer)
  await page.getByLabel('Model').fill(car.name)
  await page.getByLabel('Year').fill(String(car.year))
  await page.getByLabel('Price').fill(String(car.price))


  await page.getByRole('button', { name: 'Save', exact: true }).click()
  await expect(page.getByRole('status')).toHaveText(
    `${car.manufacturer} ${car.name} was added.`,
  )
  await expect(page.getByRole('heading', { name: 'Cars', exact: true })).toBeVisible()


  const row = await findCarRow(page, car.name)
  await expect(row.getByRole('cell', { name: car.manufacturer, exact: true })).toBeVisible()
  await expect(row.getByRole('cell', { name: String(car.year), exact: true })).toBeVisible()
  const formattedPrice = await page.evaluate((price) => price.toLocaleString(), car.price)
  await expect(row.getByRole('cell', { name: formattedPrice, exact: true })).toBeVisible()


  await row.getByRole('button', {
    name: `Edit ${car.manufacturer} ${car.name}`,
    exact: true,
  }).click()
  await expect(page.getByRole('heading', { name: 'Edit car' })).toBeVisible()


  const updatedCar = {
    manufacturer: 'Honda',
    name: `${car.name}-updated`,
    year: 2022,
    price: 18000,
  }
  await page.getByLabel('Manufacturer').fill(updatedCar.manufacturer)
  await page.getByLabel('Model').fill(updatedCar.name)
  await page.getByLabel('Year').fill(String(updatedCar.year))
  await page.getByLabel('Price').fill(String(updatedCar.price))
  await page.getByRole('button', { name: 'Save', exact: true }).click()


  await expect(page.getByRole('status')).toHaveText(
    `${updatedCar.manufacturer} ${updatedCar.name} was updated.`,
  )


  const updatedRow = await findCarRow(page, updatedCar.name)
  await expect(updatedRow.getByRole('cell', {
    name: updatedCar.manufacturer,
    exact: true,
  })).toBeVisible()
  await expect(updatedRow.getByRole('cell', {
    name: String(updatedCar.year),
    exact: true,
  })).toBeVisible()
  const updatedPrice = await page.evaluate((price) => price.toLocaleString(), updatedCar.price)
  await expect(updatedRow.getByRole('cell', { name: updatedPrice, exact: true })).toBeVisible()
  await expect(row).toHaveCount(0)


  page.once('dialog', (dialog) => dialog.accept())
  await updatedRow.getByRole('button', {
    name: `Delete ${updatedCar.manufacturer} ${updatedCar.name}`,
    exact: true,
  }).click()


  await expect(page.getByRole('status')).toHaveText(
    `${updatedCar.manufacturer} ${updatedCar.name} was deleted.`,
  )
  await expect(updatedRow).toHaveCount(0)
})
