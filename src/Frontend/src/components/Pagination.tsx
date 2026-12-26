import type { CarPage } from '../types'

type PaginationProps = {
  carPage: CarPage
  onNavigate: (path: string) => void
}

const BUTTONS = [
  { rel: 'first', text: 'First' },
  { rel: 'prev', text: 'Previous' },
  { rel: 'next', text: 'Next' },
  { rel: 'last', text: 'Last' },
]

function Pagination({ carPage, onNavigate }: PaginationProps) {
  function findLink(rel: string) {
    return carPage.links.find((link) => link.rel === rel)?.href
  }

  return (
    <nav aria-label="Pages">
      {BUTTONS.map(({ rel, text }) => {
        const path = findLink(rel)
        return (
          <button
            key={rel}
            disabled={path === undefined || path === findLink('self')}
            onClick={() => path && onNavigate(path)}
          >
            {text}
          </button>
        )
      })}
      <span>
        Page {carPage.page} of {carPage.totalPages} ({carPage.totalCount} cars)
      </span>
    </nav>
  )
}

export default Pagination
