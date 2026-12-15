import { Alert } from '../../components/ui/Controls'

export function PortalState({ error, retry }: { error: string; retry: () => void }) {
  return error ? <div><Alert>{error}</Alert><button onClick={retry}>Retry</button></div>
    : <div className="skeleton" role="status" aria-label="Loading"><i/><i/><i/></div>
}
