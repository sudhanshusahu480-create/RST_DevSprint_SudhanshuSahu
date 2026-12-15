import { useState, type FormEvent } from 'react'
import { ArrowRight } from 'lucide-react'
import { Alert, Brand, PasswordInput, Spinner } from '../../components/ui/Controls'
import { useAuth } from '../../contexts/Auth'
import { errorMessage } from '../../services/api'

function Illustration() {
  return <svg className="illustration" viewBox="0 0 480 300" fill="none" aria-hidden="true">
    <circle cx="240" cy="152" r="126" fill="#DCD6F7"/>
    <g stroke="#171717" strokeWidth="3" strokeLinejoin="round" strokeLinecap="round">
      <ellipse cx="240" cy="156" rx="213" ry="57" transform="rotate(-19 240 156)" strokeWidth="1.6" strokeDasharray="6 8"/>
      <path d="M62 183L215 202Q240 214 265 202L418 183L435 236L252 268Q240 279 228 268L45 236Z" fill="#171717"/>
      <path d="M62 173Q156 158 240 204Q324 158 418 173L426 229L240 261L54 229Z" fill="#DCD6F7"/>
      <path d="M81 146Q165 142 240 199Q315 142 399 146L414 217Q320 214 240 261Q160 214 66 217Z" fill="#fff"/>
      <path d="M240 199V261M101 169Q160 171 211 204M97 186Q154 185 202 214M379 169Q320 171 269 204M383 186Q326 185 278 214" strokeWidth="2"/>
      <g transform="rotate(-9 240 100)">
        <path d="M173 89V134Q240 171 307 134V89" fill="#171717"/>
        <path d="M129 82L240 37L351 82L240 126Z" fill="#fff"/>
        <path d="M240 82L331 94V138"/>
        <circle cx="240" cy="82" r="5" fill="#171717"/>
        <path d="M326 139L320 166H342L336 139Z" fill="#BCEBD9"/>
        <circle cx="331" cy="137" r="6" fill="#fff"/>
      </g>
      <path d="M96 46Q96 71 71 71Q96 71 96 96Q96 71 121 71Q96 71 96 46Z" fill="#fff"/>
      <path d="M401 85Q401 102 384 102Q401 102 401 119Q401 102 418 102Q401 102 401 85Z" fill="#171717"/>
      <circle cx="57" cy="139" r="6" fill="#DCD6F7"/><circle cx="369" cy="38" r="6" fill="#fff"/>
    </g>
  </svg>
}

export default function Login() {
  const { login, notice } = useAuth()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const data = new FormData(event.currentTarget)
    setBusy(true)
    setError('')
    try {
      await login(String(data.get('email')).trim(), String(data.get('password')))
    } catch (failure) {
      setError(errorMessage(failure))
    } finally {
      setBusy(false)
    }
  }
  return <main className="login">
    <section className="intro">
      <Brand />
      <div className="concept">
        <Illustration />
        <h2>One space for<br/>every exam.</h2>
      </div>
    </section>
    <section className="signin">
      <form onSubmit={submit}>
        <div><h1>Welcome back</h1><p>Sign in to your ExamSphere account.</p></div>
        {(error || notice) && <Alert>{error || notice}</Alert>}
        <label>Email address
          <input type="email" name="email" required maxLength={254} autoComplete="username" placeholder="you@example.com" />
        </label>
        <PasswordInput />
        <button className="primary" disabled={busy}>{busy ? <><Spinner />Signing in…</> : <>Sign in <ArrowRight /></>}</button>
      </form>
    </section>
  </main>
}
