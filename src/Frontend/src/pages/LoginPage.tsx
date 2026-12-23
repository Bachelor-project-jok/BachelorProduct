import { useState, type SubmitEvent } from 'react'
import { login } from '../api'

type LoginPageProps = {
  onLogin: () => void
}

function LoginPage({ onLogin }: LoginPageProps) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  async function handleLogin(event: SubmitEvent) {
    event.preventDefault()
    setError('')
    setLoading(true)

    try {
      await login(username, password)
      onLogin()
    } catch (error) {
      setError((error as Error).message)
      setLoading(false)
    }
  }

  return (
    <main>
      <h1>Log in</h1>
      <form onSubmit={handleLogin}>
        <label>
          Username
          <input
            value={username}
            onChange={(event) => setUsername(event.target.value)}
            autoComplete="username"
            required
          />
        </label>
        <label>
          Password
          <input
            type="password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            autoComplete="current-password"
            required
          />
        </label>
        <button disabled={loading}>Log in</button>
        {error && <p role="alert">{error}</p>}
      </form>
    </main>
  )
}

export default LoginPage
