import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { useAuth } from '../auth/context'
import { ErrorAlert } from '../components/Feedback'
import { Field } from '../components/Field'
import { loginSchema, registerSchema, type LoginForm, type RegisterForm } from '../lib/schemas'

type Mode = 'login' | 'register'

export function LoginPage() {
  const { user, notice } = useAuth()
  const [mode, setMode] = useState<Mode>('login')
  const location = useLocation()
  const navigate = useNavigate()
  const from = (location.state as { from?: string } | null)?.from ?? '/'

  if (user) return <Navigate to={from} replace />

  const done = () => navigate(from, { replace: true })

  return (
    <div className="auth-page">
      <div className="card auth-card">
        <div className="brand">
          <img src="/favicon.svg" alt="" />
          <span>Personal Finance Manager</span>
        </div>

        <div className="segmented" role="tablist" aria-label="Log in or create an account" style={{ width: '100%', marginBottom: 18 }}>
          <button type="button" role="tab" style={{ flex: 1 }} aria-selected={mode === 'login'} aria-pressed={mode === 'login'} onClick={() => setMode('login')}>
            Log in
          </button>
          <button type="button" role="tab" style={{ flex: 1 }} aria-selected={mode === 'register'} aria-pressed={mode === 'register'} onClick={() => setMode('register')}>
            Create account
          </button>
        </div>

        {notice && mode === 'login' && (
          <div className="alert alert-info" role="status" style={{ marginBottom: 14 }}>
            {notice}
          </div>
        )}

        {mode === 'login' ? <LoginFormView onDone={done} /> : <RegisterFormView onDone={done} />}
      </div>
    </div>
  )
}

function LoginFormView({ onDone }: { onDone: () => void }) {
  const { login } = useAuth()
  const [error, setError] = useState<unknown>(null)
  const { register, handleSubmit, setValue, formState } = useForm<LoginForm>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  })

  const submit = handleSubmit(async (values) => {
    setError(null)
    try {
      await login(values)
      onDone()
    } catch (e) {
      setError(e)
    }
  })

  return (
    <form className="form" onSubmit={submit} noValidate>
      <ErrorAlert error={error} />
      <Field label="E-mail" error={formState.errors.email?.message}>
        <input type="email" autoComplete="username" autoFocus {...register('email')} />
      </Field>
      <Field label="Password" error={formState.errors.password?.message}>
        <input type="password" autoComplete="current-password" {...register('password')} />
      </Field>
      <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>
        {formState.isSubmitting ? 'Logging in…' : 'Log in'}
      </button>
      <p className="muted demo-hint">
        Demo account: <code>demo@example.com</code> / <code>Demo123!</code>{' '}
        <button
          type="button"
          className="btn-link"
          onClick={() => {
            setValue('email', 'demo@example.com')
            setValue('password', 'Demo123!')
          }}
        >
          Fill in
        </button>
      </p>
    </form>
  )
}

function RegisterFormView({ onDone }: { onDone: () => void }) {
  const { register: signUp } = useAuth()
  const [error, setError] = useState<unknown>(null)
  const { register, handleSubmit, formState } = useForm<RegisterForm>({
    resolver: zodResolver(registerSchema),
    defaultValues: { fullName: '', email: '', password: '', confirmPassword: '' },
  })

  const submit = handleSubmit(async ({ fullName, email, password }) => {
    setError(null)
    try {
      await signUp({ fullName, email, password })
      onDone()
    } catch (e) {
      setError(e)
    }
  })

  return (
    <form className="form" onSubmit={submit} noValidate>
      <ErrorAlert error={error} />
      <Field label="Full name" error={formState.errors.fullName?.message}>
        <input autoComplete="name" autoFocus {...register('fullName')} />
      </Field>
      <Field label="E-mail" error={formState.errors.email?.message}>
        <input type="email" autoComplete="email" {...register('email')} />
      </Field>
      <Field label="Password" error={formState.errors.password?.message} help="At least 8 characters with a letter and a digit.">
        <input type="password" autoComplete="new-password" {...register('password')} />
      </Field>
      <Field label="Confirm password" error={formState.errors.confirmPassword?.message}>
        <input type="password" autoComplete="new-password" {...register('confirmPassword')} />
      </Field>
      <button type="submit" className="btn btn-primary" disabled={formState.isSubmitting}>
        {formState.isSubmitting ? 'Creating account…' : 'Create account'}
      </button>
    </form>
  )
}
