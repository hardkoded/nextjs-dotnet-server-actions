import { SignInForm } from '@/components/sign-in-form'

export default function Login() {
  return (
    <>
      <header>
        <div>
          <h1>Sign in</h1>
          <p className="muted">Any name works. The session is an ASP.NET Core auth cookie.</p>
        </div>
      </header>
      <SignInForm />
    </>
  )
}
