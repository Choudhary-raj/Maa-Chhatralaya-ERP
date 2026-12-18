import { useState, type FormEvent } from 'react';
import { Loader2, LockKeyhole } from 'lucide-react';
import { useAuth } from '../../core/auth/AuthContext';

export function LoginPage() {
  const { login, status, error, notice } = useAuth();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const busy = status === 'signing-in';

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy || !username.trim() || !password) return; // prevents double submission
    const ok = await login(username, password);
    if (!ok) setPassword('');
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-slate-50 p-4">
      <form
        onSubmit={onSubmit}
        className="w-full max-w-sm rounded-xl border border-slate-200 bg-white p-6 shadow-sm"
        aria-label="Sign in"
      >
        <div className="mb-4 flex items-center gap-3">
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-indigo-600 text-sm font-bold text-white">
            MC
          </div>
          <div>
            <h1 className="text-sm font-semibold text-slate-900">Maa Chhatralaya ERP</h1>
            <p className="text-xs text-slate-500">Sign in to continue</p>
          </div>
        </div>

        {notice && (
          <p role="status" className="mb-3 rounded-lg bg-amber-50 p-2 text-xs text-amber-900">
            {notice}
          </p>
        )}
        {error && (
          <p role="alert" className="mb-3 rounded-lg bg-rose-50 p-2 text-xs text-rose-800">
            {error}
          </p>
        )}

        <label className="mb-1 block text-xs font-medium text-slate-700" htmlFor="username">
          Username
        </label>
        <input
          id="username"
          autoComplete="username"
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          disabled={busy}
          className="mb-3 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-indigo-500"
        />
        <label className="mb-1 block text-xs font-medium text-slate-700" htmlFor="password">
          Password
        </label>
        <input
          id="password"
          type="password"
          autoComplete="current-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          disabled={busy}
          className="mb-4 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-indigo-500"
        />
        <button
          type="submit"
          disabled={busy || !username.trim() || !password}
          className="flex w-full items-center justify-center gap-2 rounded-lg bg-indigo-600 px-3 py-2 text-sm font-semibold text-white disabled:cursor-not-allowed disabled:opacity-60"
        >
          {busy ? <Loader2 className="h-4 w-4 animate-spin" /> : <LockKeyhole className="h-4 w-4" />}
          {busy ? 'Signing in…' : 'Sign in'}
        </button>
      </form>
    </div>
  );
}
