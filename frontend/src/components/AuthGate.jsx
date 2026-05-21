import { useState } from "react";
import { ArrowLeft, ArrowRight } from "lucide-react";
import { toast } from "sonner";
import {
  login, register, setToken, verifyEmail, resendCode,
  forgotPassword, resetPassword,
} from "../lib/api.js";

const TITLES = {
  login: "Welcome back",
  register: "Create your account",
  verify: "Check your email",
  forgot: "Forgot your password?",
  reset: "Set a new password",
};

const SUBTITLES = {
  login: "Sign in to read today's digest.",
  register: "A daily tech digest in your inbox.",
  verify: null, // set inline (uses email)
  forgot: "We'll send you a reset link.",
  reset: "Make it a good one.",
};

export default function AuthGate({ onAuthed, initialMode = "login", initialResetToken = "" }) {
  const [mode, setMode] = useState(initialMode);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [resetTok, setResetTok] = useState(initialResetToken);
  const [newPwd, setNewPwd] = useState("");
  const [pendingData, setPendingData] = useState(null);
  const [busy, setBusy] = useState(false);

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true);
    try {
      if (mode === "login") {
        const data = await login(email, password);
        setToken(data.token);
        if (!data.emailVerified) { setPendingData(data); setMode("verify"); }
        else onAuthed(data);
      } else if (mode === "register") {
        if (password.length < 6) { toast.error("Password ≥ 6 chars."); return; }
        const data = await register(email, password);
        setToken(data.token);
        toast.success("Check your inbox for a code.");
        setPendingData(data);
        setMode("verify");
      } else if (mode === "verify") {
        const data = await verifyEmail(pendingData?.email ?? email, code);
        setToken(data.token);
        toast.success("Verified.");
        onAuthed(data);
      } else if (mode === "forgot") {
        await forgotPassword(email);
        toast.success("If that email exists, a link is on its way.");
        setMode("login");
      } else if (mode === "reset") {
        const data = await resetPassword(resetTok, newPwd);
        setToken(data.token);
        toast.success("Password updated.");
        onAuthed(data);
      }
    } catch (err) { toast.error(err.message ?? "Failed"); }
    finally { setBusy(false); }
  };

  return (
    <div className="flex min-h-screen items-center justify-center px-6">
      <div className="w-full max-w-sm">
        <div className="mb-8 text-center">
          <a href="/" className="font-serif text-3xl font-medium text-ink-900 dark:text-paper-50">
            Tech Digest
          </a>
        </div>

        <div className="rounded-2xl bg-white px-8 py-9 shadow-card dark:bg-night-800">
          <h1 className="font-serif text-2xl font-medium text-ink-900 dark:text-paper-50">{TITLES[mode]}</h1>
          <p className="mt-1 text-sm text-ink-500 dark:text-ink-300">
            {mode === "verify"
              ? <>Enter the 6-digit code we sent to <strong className="text-ink-900 dark:text-paper-50">{pendingData?.email ?? email}</strong>.</>
              : SUBTITLES[mode]}
          </p>

          <form onSubmit={submit} className="mt-6 flex flex-col gap-4">
            {(mode === "login" || mode === "register" || mode === "forgot") && (
              <Field label="Email">
                <input type="email" required value={email} onChange={(e) => setEmail(e.target.value)}
                  placeholder="you@example.com" className={input} autoFocus />
              </Field>
            )}

            {(mode === "login" || mode === "register") && (
              <Field label="Password">
                <input type="password" required value={password} onChange={(e) => setPassword(e.target.value)}
                  placeholder={mode === "register" ? "at least 6 characters" : "your password"}
                  className={input} />
              </Field>
            )}

            {mode === "verify" && (
              <>
                <input maxLength={6} required value={code} onChange={(e) => setCode(e.target.value)}
                  placeholder="000000"
                  className="rounded-lg border border-paper-200 bg-paper-50 px-3 py-3 text-center font-mono text-2xl tracking-[0.4em] text-ink-900 outline-none transition focus:border-sage focus:bg-white dark:border-night-700 dark:bg-night-900 dark:text-paper-50 dark:focus:bg-night-800" />
                <button type="button"
                  onClick={async () => { await resendCode(pendingData?.email ?? email); toast.success("New code sent."); }}
                  className="self-start text-xs text-ink-500 hover:text-ink-900 dark:text-ink-300 dark:hover:text-paper-50">
                  Didn't get it? Resend
                </button>
              </>
            )}

            {mode === "reset" && (
              <>
                <Field label="Reset token">
                  <input required value={resetTok} onChange={(e) => setResetTok(e.target.value)} className={input} />
                </Field>
                <Field label="New password">
                  <input type="password" required value={newPwd} onChange={(e) => setNewPwd(e.target.value)} className={input} />
                </Field>
              </>
            )}

            <button type="submit" disabled={busy} className={primaryBtn}>
              {busy ? "Working…" : (
                <>
                  {ctaLabel(mode)} <ArrowRight className="h-4 w-4" />
                </>
              )}
            </button>
          </form>
        </div>

        <div className="mt-4 flex flex-col items-center gap-2 text-sm text-ink-500 dark:text-ink-400">
          {mode === "login" && (
            <>
              <button onClick={() => setMode("register")} className={linkBtn}>
                New here? <span className="text-sage">Create an account</span>
              </button>
              <button onClick={() => setMode("forgot")} className={linkBtn}>
                Forgot password?
              </button>
            </>
          )}
          {mode === "register" && (
            <button onClick={() => setMode("login")} className={linkBtn}>
              Already registered? <span className="text-sage">Sign in</span>
            </button>
          )}
          {(mode === "verify" || mode === "forgot" || mode === "reset") && (
            <button onClick={() => setMode("login")} className={`${linkBtn} inline-flex items-center gap-1`}>
              <ArrowLeft className="h-3 w-3" /> Back to sign in
            </button>
          )}
        </div>
      </div>
    </div>
  );
}

function Field({ label, children }) {
  return (
    <label className="flex flex-col gap-1.5">
      <span className="text-xs font-medium text-ink-500 dark:text-ink-300">{label}</span>
      {children}
    </label>
  );
}

function ctaLabel(mode) {
  return mode === "login" ? "Sign in"
    : mode === "register" ? "Create account"
    : mode === "verify" ? "Verify"
    : mode === "forgot" ? "Send link"
    : "Update password";
}

const input = "rounded-lg border border-paper-200 bg-paper-50 px-3 py-2.5 text-sm text-ink-900 outline-none transition focus:border-sage focus:bg-white dark:border-night-700 dark:bg-night-900 dark:text-paper-50 dark:focus:bg-night-800";
const primaryBtn = "mt-2 inline-flex items-center justify-center gap-2 rounded-lg bg-sage px-4 py-2.5 text-sm font-medium text-white transition hover:bg-sage-dark disabled:opacity-50";
const linkBtn = "transition hover:text-ink-900 dark:hover:text-paper-50";
