import { useEffect, useState } from "react";
import { Mail, MessageCircle, Save, X } from "lucide-react";
import { toast } from "sonner";
import { loadSettings, saveSettings } from "../lib/settings.js";

export default function SettingsDrawer({ open, onClose, onSaved }) {
  const [email, setEmail] = useState("");
  const [whatsAppNumber, setWhatsAppNumber] = useState("");

  useEffect(() => {
    if (open) {
      const s = loadSettings();
      setEmail(s.email);
      setWhatsAppNumber(s.whatsAppNumber);
    }
  }, [open]);

  const handleSave = (e) => {
    e.preventDefault();
    if (!email && !whatsAppNumber) {
      toast.error("Add at least one destination (email or WhatsApp number).");
      return;
    }
    const next = { email: email.trim(), whatsAppNumber: whatsAppNumber.trim() };
    saveSettings(next);
    onSaved?.(next);
    toast.success("Destinations saved locally.");
    onClose?.();
  };

  return (
    <>
      <div
        aria-hidden={!open}
        onClick={onClose}
        className={`fixed inset-0 z-40 bg-slate-950/70 backdrop-blur-sm transition-opacity duration-300 ${
          open ? "opacity-100" : "pointer-events-none opacity-0"
        }`}
      />
      <aside
        role="dialog"
        aria-label="Destination settings"
        className={`fixed right-0 top-0 z-50 h-full w-full max-w-md transform border-l border-slate-800 bg-slate-900/95 shadow-2xl backdrop-blur transition-transform duration-300 ease-out ${
          open ? "translate-x-0" : "translate-x-full"
        }`}
      >
        <div className="flex items-center justify-between border-b border-slate-800 px-6 py-5">
          <div>
            <h2 className="text-lg font-semibold text-slate-100">
              Destinations
            </h2>
            <p className="text-xs text-slate-400">
              Stored locally in your browser.
            </p>
          </div>
          <button
            onClick={onClose}
            aria-label="Close settings"
            className="rounded-md p-2 text-slate-400 transition hover:bg-slate-800 hover:text-slate-100"
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        <form onSubmit={handleSave} className="flex flex-col gap-5 px-6 py-6">
          <label className="flex flex-col gap-2">
            <span className="flex items-center gap-2 text-sm font-medium text-slate-300">
              <Mail className="h-4 w-4 text-accent" />
              Destination Email
            </span>
            <input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="you@example.com"
              className="rounded-lg border border-slate-800 bg-slate-950 px-3 py-2.5 text-sm text-slate-100 outline-none transition focus:border-accent focus:ring-2 focus:ring-accent/30"
            />
          </label>

          <label className="flex flex-col gap-2">
            <span className="flex items-center gap-2 text-sm font-medium text-slate-300">
              <MessageCircle className="h-4 w-4 text-accent" />
              WhatsApp Number
            </span>
            <input
              type="tel"
              value={whatsAppNumber}
              onChange={(e) => setWhatsAppNumber(e.target.value)}
              placeholder="+15555550123"
              className="rounded-lg border border-slate-800 bg-slate-950 px-3 py-2.5 text-sm text-slate-100 outline-none transition focus:border-accent focus:ring-2 focus:ring-accent/30"
            />
            <span className="text-xs text-slate-500">
              Use E.164 format (country code + number).
            </span>
          </label>

          <button
            type="submit"
            className="mt-2 inline-flex items-center justify-center gap-2 rounded-lg bg-accent px-4 py-2.5 text-sm font-semibold text-slate-950 transition hover:bg-accent-muted"
          >
            <Save className="h-4 w-4" />
            Save destinations
          </button>
        </form>
      </aside>
    </>
  );
}
