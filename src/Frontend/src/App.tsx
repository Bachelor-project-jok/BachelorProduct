import { useState } from 'react'
import { BrowserRouter, Navigate, NavLink, Route, Routes } from 'react-router'
import { logout } from './api'
import { getToken, isAdmin } from './auth'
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
    return (
      <>
        <header>
          <strong>Bachelor Product</strong>
        </header>
        <LoginPage onLogin={() => setLoggedIn(true)} />
      </>
    )
  }

  const hasWishlist = !isAdmin()

  return (
    <BrowserRouter>
      <header>
        <strong>Bachelor Product</strong>
        <nav aria-label="Main">
          <NavLink to="/">Cars</NavLink>
          {hasWishlist && <NavLink to="/wishlist">Wishlist</NavLink>}
        </nav>
        <button onClick={handleLogout}>Log out</button>
      </header>
      <Routes>
        <Route path="/" element={<CarsPage />} />
        {hasWishlist && <Route path="/wishlist" element={<WishlistPage />} />}
        <Route path="*" element={<Navigate to="/" />} />
      </Routes>
    </BrowserRouter>
  )
}

export default App
