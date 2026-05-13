import { useState } from "react";
import { Settings } from "lucide-react";
import CommandCenter from "./components/CommandCenter.jsx";
import SettingsDrawer from "./components/SettingsDrawer.jsx";
import { loadSettings } from "./lib/settings.js";

export default function App() {
  const [settings, setSettings] = useState(() => loadSettings());
  const [isSettingsOpen, setIsSettingsOpen] = useState(false);

  return (
    <div className="flex min-h-full flex-col">
      <header className="flex items-center justify-between border-b border-slate-900 px-6 py-4">
        <div className="flex items-center gap-2 text-sm font-medium text-slate-300">
          <span className="h-2 w-2 rounded-full bg-accent" />
          <span>Tech Digest · internal</span>
        </div>
        <button
          aria-label="Open settings"
          onClick={() => setIsSettingsOpen(true)}
          className="inline-flex items-center gap-2 rounded-lg border border-slate-800 bg-slate-900/70 px-3 py-2 text-sm text-slate-300 transition hover:border-slate-700 hover:text-slate-100"
        >
          <Settings className="h-4 w-4" />
          <span className="hidden sm:inline">Settings</span>
        </button>
      </header>

      <main className="flex flex-1 flex-col">
        <CommandCenter
          settings={settings}
          onOpenSettings={() => setIsSettingsOpen(true)}
        />
      </main>

      <footer className="border-t border-slate-900 px-6 py-3 text-center text-xs text-slate-600">
        Powered by .NET 8 · Courier · React · Tailwind
      </footer>

      <SettingsDrawer
        open={isSettingsOpen}
        onClose={() => setIsSettingsOpen(false)}
        onSaved={setSettings}
      />
    </div>
  );
}
