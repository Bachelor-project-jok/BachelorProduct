import { test, expect, type Page } from '@playwright/test'


async function nextPage(page: Page) {
  const pagination = page.getByRole('navigation', { name: 'Pages' })
  const next = pagination.getByRole('button', { name: 'Next', exact: true })
  if (!(await next.isVisible()) || !(await next.isEnabled())) {
    return false
  }


  const pageNumber = pagination.locator('span')
  const previousPage = await pageNumber.innerText()
  await next.click()
  await expect(pageNumber).not.toHaveText(previousPage)
  return true
}


test('adds a car to the wishlist', async ({ page }) => {
  await page.goto('/')
  await page.getByLabel('Username').fill('user2')
  await page.getByLabel('Password').fill('password2')
  await page.getByRole('button', { name: 'Log in' }).click()


  await page.getByRole('link', { name: 'Wishlist', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Wishlist' })).toBeVisible()
  await expect(
    page.getByRole('table').or(page.getByText('Your wishlist is empty.', { exact: true })),
  ).toBeVisible()


  const savedCars = new Set<string>()
  do {
    const rows = page.getByRole('row').filter({ has: page.getByRole('cell') })
    for (const row of await rows.all()) {
      const cells = row.getByRole('cell')
      savedCars.add(`${await cells.nth(0).innerText()} ${await cells.nth(1).innerText()}`)
    }
  } while (await nextPage(page))


  await page.getByRole('link', { name: 'Cars', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Cars', exact: true })).toBeVisible()
  await expect(page.getByRole('table')).toBeVisible()


  let carName: string | undefined
  do {
    const rows = page.getByRole('row').filter({ has: page.getByRole('cell') })
    for (const row of await rows.all()) {
      const cells = row.getByRole('cell')
      const name = `${await cells.nth(0).innerText()} ${await cells.nth(1).innerText()}`
      if (!savedCars.has(name)) {
        carName = name
        await row.getByRole('button', {
          name: `Add to wishlist: ${name}`,
          exact: true,
        }).click()
        break
      }
    }
  } while (carName === undefined && await nextPage(page))


  if (carName === undefined) {
    throw new Error('The test needs a car that is not already in user2\'s wishlist.')
  }
  await expect(page.getByRole('status')).toHaveText(
    `${carName} was added to your wishlist.`,
  )


  await page.getByRole('link', { name: 'Wishlist', exact: true }).click()
  await expect(page).toHaveURL(/\/wishlist$/)
  await expect(page.getByRole('heading', { name: 'Wishlist' })).toBeVisible()
  await expect(page.getByRole('table')).toBeVisible()


  const row = page.getByRole('row').filter({
    has: page.getByRole('button', { name: `Remove ${carName}`, exact: true }),
  })
  while (await row.count() === 0 && await nextPage(page)) {
    // Continue until the added car is visible or there are no more pages.
  }
  await expect(row).toBeVisible()


  await row.getByRole('button', { name: `Remove ${carName}`, exact: true }).click()
  await expect(page.getByRole('status')).toHaveText(
    `${carName} was removed from your wishlist.`,
  )
  await expect(row).toHaveCount(0)
})
