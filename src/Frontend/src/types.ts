export type Link = {
  rel: string
  href: string
  method: string
}

export type Car = {
  id: number
  manufacturer: string
  name: string
  price: number
  year: number
  links: Link[]
}

export type CarInput = {
  manufacturer: string
  name: string
  price: number
  year: number
}

export type CarPage = {
  results: Car[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  links: Link[]
}
