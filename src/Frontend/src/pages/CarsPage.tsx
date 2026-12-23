import { useEffect, useState } from 'react'
import { followLink, getCars } from '../api'
import { isAdmin } from '../auth'
import CarForm from '../components/CarForm'
import Pagination from '../components/Pagination'
import type { Car, CarPage } from '../types'

function CarsPage() {
  const [path, setPath] = useState('/api/v1/cars?page=1&pageSize=10')
  const [reloads, setReloads] = useState(0)
  const [carPage, setCarPage] = useState<CarPage | null>(null)
  const [formCar, setFormCar] = useState<Car | 'new' | null>(null)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    let ignore = false

    getCars(path)
      .then((newPage) => {
        if (!ignore) {
          setCarPage(newPage)
          setError('')
        }
      })
      .catch((error: Error) => {
        if (!ignore) {
          setError(error.message)
        }
      })

    return () => {
      ignore = true
    }
  }, [path, reloads])

  function openForm(car: Car | 'new') {
    setMessage('')
    setFormCar(car)
  }

  function handleSaved(message: string) {
    setMessage(message)
    setFormCar(null)
    setReloads((count) => count + 1)
  }

  async function handleDelete(car: Car) {
    if (!window.confirm(`Delete ${car.manufacturer} ${car.name}?`)) {
      return
    }

    setMessage('')
    setError('')

    try {
      await followLink(car, 'delete')
      setMessage(`${car.manufacturer} ${car.name} was deleted.`)

      const previousPage = carPage?.links.find((link) => link.rel === 'prev')
      if (carPage?.results.length === 1 && previousPage) {
        setPath(previousPage.href)
      } else {
        setReloads((count) => count + 1)
      }
    } catch (error) {
      setError((error as Error).message)
    }
  }

  function handleNavigate(path: string) {
    setMessage('')
    setPath(path)
  }

  if (formCar !== null) {
    return (
      <CarForm
        car={formCar === 'new' ? null : formCar}
        onSaved={handleSaved}
        onCancel={() => setFormCar(null)}
      />
    )
  }

  return (
    <main>
      <h1>Cars</h1>
      {isAdmin() && <button onClick={() => openForm('new')}>New car</button>}
      {message && <p role="status">{message}</p>}
      {error && <p role="alert">{error}</p>}
      {!carPage && !error && <p>Loading...</p>}
      {carPage && (
        <>
          <table>
            <thead>
              <tr>
                <th>Manufacturer</th>
                <th>Model</th>
                <th>Year</th>
                <th>Price</th>
                <th aria-label="Actions"></th>
              </tr>
            </thead>
            <tbody>
              {carPage.results.map((car) => (
                <tr key={car.id}>
                  <td>{car.manufacturer}</td>
                  <td>{car.name}</td>
                  <td>{car.year}</td>
                  <td>{car.price.toLocaleString()}</td>
                  <td>
                    <div className="buttons">
                      {car.links.some((link) => link.rel === 'update') && (
                        <button
                          aria-label={`Edit ${car.manufacturer} ${car.name}`}
                          onClick={() => openForm(car)}
                        >
                          Edit
                        </button>
                      )}
                      {car.links.some((link) => link.rel === 'delete') && (
                        <button
                          aria-label={`Delete ${car.manufacturer} ${car.name}`}
                          onClick={() => handleDelete(car)}
                        >
                          Delete
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination carPage={carPage} onNavigate={handleNavigate} />
        </>
      )}
    </main>
  )
}

export default CarsPage
