import { Eye, EyeOff, GraduationCap, LoaderCircle, X } from 'lucide-react'
import { useEffect, useRef, useState, type ReactNode } from 'react'

export function Brand() {
  return <div className="brand"><GraduationCap size={34} strokeWidth={2.1} />ExamSphere</div>
}

export function PasswordInput({ initial = false }) {
  const [visible, setVisible] = useState(false)
  return <label>{initial ? 'Initial password' : 'Password'}
    <span className="password">
      <input name="password" required minLength={initial ? 15 : 1} maxLength={128}
        type={visible ? 'text' : 'password'} autoComplete={initial ? 'new-password' : 'current-password'}
        placeholder={initial ? 'At least 15 characters' : 'Enter your password'} />
      <button type="button" className="icon" aria-label={visible ? 'Hide password' : 'Show password'}
        onClick={() => setVisible(!visible)}>{visible ? <EyeOff /> : <Eye />}</button>
    </span>
  </label>
}

export function Spinner() {
  return <LoaderCircle className="spin" aria-hidden="true" />
}

export function Alert({ children, success = false }: { children: ReactNode, success?: boolean }) {
  return <p role={success ? 'status' : 'alert'} className={success ? 'positive' : 'error'}>{children}</p>
}

export function Modal({ title, close, busy, children }: {
  title: string, close: () => void, busy: boolean, children: ReactNode
}) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current!
    dialog.showModal()
    return () => dialog.close()
  }, [])
  return <dialog ref={ref} aria-labelledby="modal-title" onCancel={event => {
    event.preventDefault()
    if (!busy) close()
  }}>
    <div className="row"><h2 id="modal-title">{title}</h2>
      <button className="icon" aria-label="Close" disabled={busy} onClick={close}><X /></button>
    </div>
    {children}
  </dialog>
}
