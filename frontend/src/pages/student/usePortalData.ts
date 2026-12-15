import { useCallback, useEffect, useState } from 'react'
import { errorMessage } from '../../services/api'

export function usePortalData<T>(load: (signal: AbortSignal) => Promise<T>) {
  const [data, setData] = useState<T>()
  const [error, setError] = useState('')
  const [revision, setRevision] = useState(0)
  const reload = useCallback(() => setRevision(value => value + 1), [])
  useEffect(() => {
    const controller = new AbortController()
    setError('')
    setData(undefined)
    void load(controller.signal).then(value => {
      if (!controller.signal.aborted) setData(value)
    }).catch(failure => { if (!controller.signal.aborted) setError(errorMessage(failure)) })
    return () => controller.abort()
  }, [load, revision])
  return { data, error, reload }
}
