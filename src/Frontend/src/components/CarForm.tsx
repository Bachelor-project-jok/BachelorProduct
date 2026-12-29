import { useState, type SubmitEvent } from 'react'
import { createCar, followLink } from '../api'
import type { Car, Link } from '../types'

type CarFormProps = {
  car: Car | null
  createLink: Link | undefined
  onSaved: (message: string) => void
  onCancel: () => void
}

function CarForm({ car, createLink, onSaved, onCancel }: CarFormProps) {
  const [manufacturer, setManufacturer] = useState(car?.manufacturer ?? '')
  const [name, setName] = useState(car?.name ?? '')
  const [year, setYear] = useState(car ? String(car.year) : '')
  const [price, setPrice] = useState(car ? String(car.price) : '')
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  async function handleSave(event: SubmitEvent) {
    event.preventDefault()
    setError('')
    setSaving(true)

    const input = { manufacturer, name, year: Number(year), price: Number(price) }

    try {
      if (car) {
        await followLink(car, 'update', input)
        onSaved(`${manufacturer} ${name} was updated.`)
      } else {
        await createCar(createLink, input)
        onSaved(`${manufacturer} ${name} was added.`)
      }
    } catch (error) {
      setError((error as Error).message)
      setSaving(false)
    }
  }

  return (
    <main className="small">
      <h1>{car ? 'Edit car' : 'New car'}</h1>
      <form onSubmit={handleSave}>
        <label>
          Manufacturer
          <input
            value={manufacturer}
            onChange={(event) => setManufacturer(event.target.value)}
            required
          />
        </label>
        <label>
          Model
          <input value={name} onChange={(event) => setName(event.target.value)} required />
        </label>
        <div className="fields">
          <label>
            Year
            <input
              type="number"
              value={year}
              onChange={(event) => setYear(event.target.value)}
              required
            />
          </label>
          <label>
            Price
            <input
              type="number"
              value={price}
              onChange={(event) => setPrice(event.target.value)}
              required
            />
          </label>
        </div>
        {error && <p role="alert">{error}</p>}
        <div className="buttons">
          <button className="primary" disabled={saving}>
            Save
          </button>
          <button type="button" onClick={onCancel}>
            Cancel
          </button>
        </div>
      </form>
    </main>
  )
}

export default CarForm
