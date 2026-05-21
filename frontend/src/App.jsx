import { useEffect, useState } from "react";
import { Settings as SettingsIcon, Sun, Moon } from "lucide-react";
import CommandCenter from "./components/CommandCenter.jsx";
import SettingsDrawer from "./components/SettingsDrawer.jsx";
import AuthGate from "./components/AuthGate.jsx";
import OnboardingWizard from "./components/OnboardingWizard.jsx";
import { fetchMe, getToken, setToken } from "./lib/api.js";
import { applyTheme, loadTheme } from "./lib/theme.js";

export default function App() {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);
  const [isSettingsOpen, setIsSettingsOpen] = useState(false);
  const [theme, setTheme] = useState(loadTheme());

  useEffect(() => { applyTheme(theme); }, [theme]);

  const params = new URLSearchParams(window.location.search);
  const resetTokenFromUrl = window.location.pathname === "/reset-password" ? params.get("token") : null;

  useEffect(() => {
    if (resetTokenFromUrl) { setLoading(false); return; }
    const token = getToken();
    if (!token) { setLoading(false); return; }
    fetchMe().then(setUser).catch(() => setToken(null)).finally(() => setLoading(false));
  }, [resetTokenFromUrl]);

  const handleLogout = () => { setToken(null); setUser(null); };
  const toggleTheme = () => setTheme(theme === "dark" ? "light" : "dark");

  if (loading) {
    return <div className="flex min-h-screen items-center justify-center text-ink-400">Loading…</div>;
  }

  if (resetTokenFromUrl) {
    return <AuthGate initialMode="reset" initialResetToken={resetTokenFromUrl}
      onAuthed={(u) => { setUser(u); window.history.replaceState({}, "", "/"); }} />;
  }

  if (!user) return <AuthGate onAuthed={setUser} />;
  if (!user.onboardingComplete) return <OnboardingWizard user={user} onComplete={setUser} />;

  return (
    <div className="mx-auto flex min-h-full max-w-3xl flex-col px-6">
      <header className="flex items-center justify-between py-8">
        <a href="/" className="font-serif text-xl font-medium text-ink-900 dark:text-paper-50">Tech Digest</a>
        <div className="flex items-center gap-1 text-sm text-ink-500 dark:text-ink-300">
          <span className="hidden sm:inline">{user.email}</span>
          <button onClick={toggleTheme} aria-label="Toggle theme" className={ghostBtn}>
            {theme === "dark" ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}
          </button>
          <button onClick={() => setIsSettingsOpen(true)} aria-label="Settings" className={ghostBtn}>
            <SettingsIcon className="h-4 w-4" />
          </button>
          <button onClick={handleLogout} className="rounded-md px-2 py-1.5 text-xs text-ink-500 transition hover:text-ink-900 dark:text-ink-300 dark:hover:text-paper-50">
            Sign out
          </button>
        </div>
      </header>

      <main className="flex flex-1 flex-col">
        <CommandCenter user={user} />
      </main>

      <footer className="border-t border-paper-200 py-6 text-center text-xs text-ink-400 dark:border-night-800 dark:text-ink-400">
        Curated tech updates · sent to {user.email}
      </footer>

      <SettingsDrawer open={isSettingsOpen} user={user}
        onClose={() => setIsSettingsOpen(false)} onSaved={setUser} />
    </div>
  );
}

const ghostBtn = "rounded-md p-2 text-ink-500 transition hover:bg-paper-100 hover:text-ink-900 dark:text-ink-300 dark:hover:bg-night-800 dark:hover:text-paper-50";
