import { clearLogin, getLoginLink, getToken, saveLogin } from './auth'
import type { Car, CarInput, CarPage, Link } from './types'

const API_URL = import.meta.env.VITE_API_URL

const ERROR_MESSAGES: Record<number, string> = {
  401: 'Wrong username or password.',
  403: 'You do not have permission to do this.',
  404: 'Not found.',
  503: 'The Worker is not available. Try again later.',
}

async function getErrorMessage(response: Response): Promise<string> {
  if (response.status === 400) {
    const body = await response.json().catch(() => null)
    return body?.message ?? 'The information is not valid.'
  }

  return ERROR_MESSAGES[response.status] ?? 'Something went wrong. Try again.'
}

async function request(path: string, method = 'GET', body?: unknown) {
  const token = getToken()
  const headers = new Headers()

  if (token !== null) {
    headers.set('Authorization', `Bearer ${token}`)
  }
  if (body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  const response = await fetch(API_URL + path, {
    method,
    headers,
    body: JSON.stringify(body),
    cache: 'no-store',
  }).catch(() => {
    throw new Error('Could not reach the API. Is it running?')
  })

  if (response.status === 401 && token !== null) {
    clearLogin()
    window.location.reload()
    throw new Error('Your login has expired. Log in again.')
  }
  if (!response.ok) {
    throw new Error(await getErrorMessage(response))
  }

  return response
}

export async function login(username: string, password: string) {
  const response = await request('/api/v1/authentications/tokens', 'POST', { username, password })
  const { token, links } = await response.json()
  saveLogin(token, links)
}

export async function logout() {
  try {
    const link = getLoginLink('logout')
    await request(link.href, link.method)
  } catch {
    console.warn('The API could not cancel the token. It stays valid until it expires.')
  }
  clearLogin()
}

export async function getCars(path: string): Promise<CarPage> {
  const response = await request(path)
  return response.json()
}

export async function createCar(link: Link | undefined, input: CarInput) {
  if (link === undefined) {
    throw new Error(ERROR_MESSAGES[403])
  }

  await request(link.href, link.method, input)
}

export function hasLink(car: Car, rel: string) {
  return car.links.some((link) => link.rel === rel)
}

async function isInWishlist(car: Car) {
  let path: string | undefined = `${getLoginLink('wishlist').href}?limit=100`

  while (path !== undefined) {
    const wishlist: CarPage = await getCars(path)
    if (wishlist.results.some((savedCar) => savedCar.id === car.id)) {
      return true
    }
    path = wishlist.links.find((link) => link.rel === 'next')?.href
  }

  return false
}

export async function followLink(car: Car, rel: string, input?: CarInput) {
  const link = car.links.find((link) => link.rel === rel)
  if (link === undefined) {
    throw new Error(ERROR_MESSAGES[403])
  }
  if (rel === 'add-to-wishlist' && (await isInWishlist(car))) {
    throw new Error(`${car.manufacturer} ${car.name} is already in your wishlist.`)
  }

  await request(link.href, link.method, input)
}
