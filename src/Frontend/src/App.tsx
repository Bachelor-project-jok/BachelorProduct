import { useState } from 'react'
import { BrowserRouter, Navigate, NavLink, Route, Routes } from 'react-router'
import { logout } from './api'
import { getToken } from './auth'
import CarsPage from './pages/CarsPage'
import LoginPage from './pages/LoginPage'
import WishlistPage from './pages/WishlistPage'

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
    <BrowserRouter>
      <header>
        <strong>Bachelor Product</strong>
        <nav aria-label="Main">
          <NavLink to="/">Cars</NavLink>
          <NavLink to="/wishlist">Wishlist</NavLink>
        </nav>
        <button onClick={handleLogout}>Log out</button>
      </header>
      <Routes>
        <Route path="/" element={<CarsPage />} />
        <Route path="/wishlist" element={<WishlistPage />} />
        <Route path="*" element={<Navigate to="/" />} />
      </Routes>
    </BrowserRouter>
  )
}

export default App
