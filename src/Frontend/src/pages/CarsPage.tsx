import { useState } from 'react'
import { hasLink } from '../api'
import { isAdmin } from '../auth'
import CarForm from '../components/CarForm'
import CarTable from '../components/CarTable'
import { useCarPage } from '../hooks/useCarPage'
import type { Car } from '../types'

function CarsPage() {
  const { carPage, message, error, setMessage, navigate, reload, runLink } = useCarPage('cars')
  const [formCar, setFormCar] = useState<Car | 'new' | null>(null)
  const admin = isAdmin()
  const createLink = carPage?.links.find((link) => link.rel === 'create')

  function openForm(car: Car | 'new') {
    setMessage('')
    setFormCar(car)
  }

  function handleSaved(message: string) {
    setMessage(message)
    setFormCar(null)
    reload()
  }

  function handleDelete(car: Car) {
    const carName = `${car.manufacturer} ${car.name}`
    if (window.confirm(`Delete ${carName}?`)) {
      runLink(car, 'delete', `${carName} was deleted.`)
    }
  }

  function renderButtons(car: Car) {
    const carName = `${car.manufacturer} ${car.name}`
    return (
      <>
        {hasLink(car, 'update') && (
          <button aria-label={`Edit ${carName}`} onClick={() => openForm(car)}>
            Edit
          </button>
        )}
        {hasLink(car, 'delete') && (
          <button
            className="danger"
            aria-label={`Delete ${carName}`}
            onClick={() => handleDelete(car)}
          >
            Delete
          </button>
        )}
        {!admin && hasLink(car, 'add-to-wishlist') && (
          <button
            aria-label={`Add to wishlist: ${carName}`}
            onClick={() =>
              runLink(car, 'add-to-wishlist', `${carName} was added to your wishlist.`)
            }
          >
            Add to wishlist
          </button>
        )}
      </>
    )
  }

  if (formCar !== null) {
    return (
      <CarForm
        car={formCar === 'new' ? null : formCar}
        createLink={createLink}
        onSaved={handleSaved}
        onCancel={() => setFormCar(null)}
      />
    )
  }

  return (
    <main>
      <div className="toolbar">
        <h1>Cars</h1>
        {createLink && (
          <button className="primary" onClick={() => openForm('new')}>
            New car
          </button>
        )}
      </div>
      {message && <p className="toast" role="status">{message}</p>}
      {error && <p className={carPage ? 'toast' : undefined} role="alert">{error}</p>}
      {!carPage && !error && <p>Loading...</p>}
      {carPage && (
        <CarTable carPage={carPage} onNavigate={navigate} renderButtons={renderButtons} />
      )}
    </main>
  )
}

export default CarsPage
