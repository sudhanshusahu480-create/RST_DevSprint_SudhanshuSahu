import type { ReactNode } from 'react'
import { ChevronLeft, ChevronRight, Search } from 'lucide-react'
import { Alert } from '../../components/ui/Controls'
import type { useCatalog } from './catalogData'

export function CatalogSearch({ label, value, change }: {
  label: string; value: string; change: (value: string) => void
}) {
  return <div className="search"><Search aria-hidden="true" /><input type="search" aria-label={label}
    placeholder={label} maxLength={150} value={value} onChange={event => change(event.target.value)} /></div>
}

export function CatalogResults<T>({ state, empty, children }: {
  state: ReturnType<typeof useCatalog<T>>; empty: string; children: (items: T[]) => ReactNode
}) {
  const { result, error, refresh, page, setPage } = state
  if (error) return <div className="empty"><Alert>{error}</Alert><button type="button" onClick={refresh}>Retry</button></div>
  if (!result) return <div className="skeleton" role="status" aria-label="Loading records"><i /><i /><i /></div>
  if (!result.items.length) return <div className="empty"><p>{empty}</p></div>
  return <>
    {children(result.items)}
    <div className="row pagination">
      <span>{(page - 1) * result.pageSize + 1}–{(page - 1) * result.pageSize + result.items.length} of {result.total}</span>
      <div className="actions">
        <button type="button" aria-label="Previous page" disabled={page === 1} onClick={() => setPage(page - 1)}><ChevronLeft /></button>
        <button type="button" aria-label="Next page" disabled={page * result.pageSize >= result.total} onClick={() => setPage(page + 1)}><ChevronRight /></button>
      </div>
    </div>
  </>
}

