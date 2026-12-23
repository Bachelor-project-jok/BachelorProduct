import { useState } from 'react'
import { logout } from './api'
import { getToken } from './auth'
import CarsPage from './pages/CarsPage'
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
      <CarsPage />
    </>
  )
}

export default App
