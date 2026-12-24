const TOKEN_KEY = 'token'

type TokenContent = {
  jti: string
  role?: string
}

export function saveToken(token: string) {
  sessionStorage.setItem(TOKEN_KEY, token)
}

export function getToken() {
  return sessionStorage.getItem(TOKEN_KEY)
}

export function clearToken() {
  sessionStorage.removeItem(TOKEN_KEY)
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

export function getTokenId() {
  return readToken()?.jti
}
