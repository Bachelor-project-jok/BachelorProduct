import type { ReactNode } from 'react'
import type { Car, CarPage } from '../types'
import Pagination from './Pagination'

type CarTableProps = {
  carPage: CarPage
  onNavigate: (path: string) => void
  renderButtons: (car: Car) => ReactNode
}

function CarTable({ carPage, onNavigate, renderButtons }: CarTableProps) {
  return (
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
                <div className="buttons">{renderButtons(car)}</div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <Pagination carPage={carPage} onNavigate={onNavigate} />
    </>
  )
}

export default CarTable
