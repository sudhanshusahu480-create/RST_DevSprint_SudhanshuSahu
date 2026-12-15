import { useEffect, useState } from 'react'
import { errorMessage } from '../../services/api'
import type { CatalogPage } from '../../types/catalog'

export function useCatalog<T>(
  list: (query: URLSearchParams, signal: AbortSignal) => Promise<CatalogPage<T>>,
  filter = '',
) {
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [revision, setRevision] = useState(0)
  const [result, setResult] = useState<CatalogPage<T>>()
  const [error, setError] = useState('')
  useEffect(() => {
    const controller = new AbortController()
    setError('')
    setResult(undefined)
    const timer = window.setTimeout(async () => {
      const query = new URLSearchParams(filter)
      query.set('page', String(page))
      if (search.trim()) query.set('search', search.trim())
      try {
        const data = await list(query, controller.signal)
        if (controller.signal.aborted) return
        if (!data.items.length && page > 1) setPage(1)
        else setResult(data)
      } catch (failure) {
        if (!controller.signal.aborted) setError(errorMessage(failure))
      }
    }, 250)
    return () => { clearTimeout(timer); controller.abort() }
  }, [list, filter, search, page, revision])

  return {
    search, setSearch: (value: string) => { setSearch(value); setPage(1) },
    page, setPage, result, error, refresh: () => setRevision(value => value + 1),
  }
}

export async function loadChoices<T>(
  list: (query: URLSearchParams, signal: AbortSignal) => Promise<CatalogPage<T>>,
  signal: AbortSignal, filter = '',
) {
  const items: T[] = []
  const query = new URLSearchParams(filter)
  query.set('pageSize', '100')
  for (let page = 1; ; page++) {
    query.set('page', String(page))
    const data = await list(query, signal)
    items.push(...data.items)
    if (page * data.pageSize >= data.total || !data.items.length) return items
  }
}
