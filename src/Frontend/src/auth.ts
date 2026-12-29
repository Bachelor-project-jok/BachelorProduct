import type { Link } from './types'

const TOKEN_KEY = 'token'
const LINKS_KEY = 'links'

type TokenContent = {
  role?: string
}

export function saveLogin(token: string, links: Link[]) {
  sessionStorage.setItem(TOKEN_KEY, token)
  sessionStorage.setItem(LINKS_KEY, JSON.stringify(links))
}

export function getToken() {
  return sessionStorage.getItem(TOKEN_KEY)
}

export function getLoginLink(rel: string): Link {
  const links: Link[] = JSON.parse(sessionStorage.getItem(LINKS_KEY) ?? '[]')
  const link = links.find((link) => link.rel === rel)
  if (link === undefined) {
    throw new Error(`The API did not send a link to ${rel}.`)
  }

  return link
}

export function isLoggedIn() {
  return getToken() !== null && sessionStorage.getItem(LINKS_KEY) !== null
}

export function clearLogin() {
  sessionStorage.removeItem(TOKEN_KEY)
  sessionStorage.removeItem(LINKS_KEY)
}

function readToken(): TokenContent | null {
  const token = getToken()
  if (token === null) {
    return null
  }

  const content = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
  return JSON.parse(atob(content))
}

export function isAdmin() {
  return readToken()?.role === 'admin'
}
