import { hasLink } from '../api'
import CarTable from '../components/CarTable'
import { useCarPage } from '../hooks/useCarPage'
import type { Car } from '../types'

function WishlistPage() {
  const { carPage, message, error, navigate, runLink } = useCarPage(
    '/api/v1/wishlist/cars?page=1&pageSize=10',
  )

  function renderButtons(car: Car) {
    const carName = `${car.manufacturer} ${car.name}`
    return (
      hasLink(car, 'remove-from-wishlist') && (
        <button
          className="danger"
          aria-label={`Remove ${carName}`}
          onClick={() =>
            runLink(car, 'remove-from-wishlist', `${carName} was removed from your wishlist.`)
          }
        >
          Remove
        </button>
      )
    )
  }

  return (
    <main>
      <h1>Wishlist</h1>
      {message && <p className="toast" role="status">{message}</p>}
      {error && <p className={carPage ? 'toast' : undefined} role="alert">{error}</p>}
      {!carPage && !error && <p>Loading...</p>}
      {carPage?.totalCount === 0 && <p>Your wishlist is empty.</p>}
      {carPage && carPage.totalCount > 0 && (
        <CarTable carPage={carPage} onNavigate={navigate} renderButtons={renderButtons} />
      )}
    </main>
  )
}

export default WishlistPage
