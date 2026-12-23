import { useEffect, useState } from 'react'
import { getCars } from '../api'
import Pagination from '../components/Pagination'
import type { CarPage } from '../types'

function CarsPage() {
  const [path, setPath] = useState('/api/v1/cars?page=1&pageSize=10')
  const [carPage, setCarPage] = useState<CarPage | null>(null)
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
  }, [path])

  return (
    <main>
      <h1>Cars</h1>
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
              </tr>
            </thead>
            <tbody>
              {carPage.results.map((car) => (
                <tr key={car.id}>
                  <td>{car.manufacturer}</td>
                  <td>{car.name}</td>
                  <td>{car.year}</td>
                  <td>{car.price.toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination carPage={carPage} onNavigate={setPath} />
        </>
      )}
    </main>
  )
}

export default CarsPage
