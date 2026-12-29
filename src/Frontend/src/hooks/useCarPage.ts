import { useEffect, useRef, useState } from 'react'
import { followLink, getCars } from '../api'
import { getLoginLink } from '../auth'
import type { Car, CarPage } from '../types'

export function useCarPage(startLink: string) {
  const [path, setPath] = useState(() => getLoginLink(startLink).href)
  const [reloads, setReloads] = useState(0)
  const [carPage, setCarPage] = useState<CarPage | null>(null)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const running = useRef(false)

  useEffect(() => {
    let ignore = false

    getCars(path)
      .then((newPage) => {
        if (ignore) {
          return
        }

        const previousPage = newPage.links.find((link) => link.rel === 'prev')
        if (newPage.results.length === 0 && previousPage) {
          setPath(previousPage.href)
          return
        }

        setCarPage(newPage)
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

  function navigate(newPath: string) {
    setMessage('')
    setError('')
    setPath(newPath)
  }

  function reload() {
    setError('')
    setReloads((count) => count + 1)
  }

  async function runLink(car: Car, rel: string, successMessage: string) {
    if (running.current) {
      return
    }

    running.current = true
    setMessage('')
    setError('')

    try {
      await followLink(car, rel)
      setMessage(successMessage)
      reload()
    } catch (error) {
      setError((error as Error).message)
    } finally {
      running.current = false
    }
  }

  return { carPage, message, error, setMessage, navigate, reload, runLink }
}
