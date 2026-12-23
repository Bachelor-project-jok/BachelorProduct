import { useState } from 'react'
import { logout } from './api'
import { getToken, isAdmin } from './auth'
import LoginPage from './pages/LoginPage'

function App() {
  const [loggedIn, setLoggedIn] = useState(getToken() !== null)

  async function handleLogout() {
    await logout()
    setLoggedIn(false)
  }

  if (!loggedIn) {
    return <LoginPage onLogin={() => setLoggedIn(true)} />
  }

  return (
    <>
      <header>
        <strong>Bachelor Product</strong>
        <button onClick={handleLogout}>Log out</button>
      </header>
      <main>
        <p>You are logged in as {isAdmin() ? 'admin' : 'user'}.</p>
      </main>
    </>
  )
}

export default App
