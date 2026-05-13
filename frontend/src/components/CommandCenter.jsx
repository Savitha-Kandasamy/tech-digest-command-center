import { useState } from "react";
import { Loader2, Rocket, ExternalLink } from "lucide-react";
import { toast } from "sonner";
import { blastUpdates } from "../lib/api.js";

const STATUS = {
  idle: "System idle. Ready to dispatch.",
  scanning: "Scanning .NET DevBlogs…",
  dispatching: "Routing payload through Courier…",
  done: "Payload dispatched successfully.",
  error: "Dispatch failed — check settings.",
};

export default function CommandCenter({ settings, onOpenSettings }) {
  const [isLoading, setIsLoading] = useState(false);
  const [status, setStatus] = useState(STATUS.idle);
  const [recent, setRecent] = useState(null);

  const hasDestination = settings.email || settings.whatsAppNumber;

  const handleBlast = async () => {
    if (!hasDestination) {
      toast.error("Set at least one destination first.");
      onOpenSettings?.();
      return;
    }

    setIsLoading(true);
    setRecent(null);
    setStatus(STATUS.scanning);

    try {
      // Tiny staged delay so the user perceives the scan → dispatch phases.
      const result = await new Promise((resolve, reject) => {
        setTimeout(() => {
          setStatus(STATUS.dispatching);
          blastUpdates({
            email: settings.email || undefined,
            whatsAppNumber: settings.whatsAppNumber || undefined,
          })
            .then(resolve)
            .catch(reject);
        }, 350);
      });

      setStatus(STATUS.done);
      setRecent(result.latestPost);
      toast.success(`Updates sent — ${result.itemCount} posts dispatched.`);
    } catch (err) {
      setStatus(STATUS.error);
      toast.error(err.message ?? "Something went wrong.");
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <section className="flex flex-1 flex-col items-center justify-center px-6">
      <div className="flex flex-col items-center gap-8 text-center">
        <div className="flex flex-col items-center gap-2">
          <span className="rounded-full border border-slate-800 bg-slate-900/60 px-3 py-1 text-xs uppercase tracking-[0.2em] text-slate-400">
            .NET Tech Digest
          </span>
          <h1 className="text-4xl font-semibold tracking-tight text-slate-100 sm:text-5xl">
            Command Center
          </h1>
          <p className="max-w-md text-sm text-slate-400">
            Pull the latest from the Microsoft .NET engineering teams and blast
            a clean summary to Email or WhatsApp.
          </p>
        </div>

        <button
          onClick={handleBlast}
          disabled={isLoading}
          className="group relative inline-flex h-20 min-w-[320px] items-center justify-center gap-3 rounded-2xl bg-gradient-to-br from-accent to-accent-muted px-10 text-lg font-semibold text-slate-950 shadow-[0_20px_60px_-15px_rgba(56,189,248,0.55)] transition hover:shadow-[0_24px_70px_-15px_rgba(56,189,248,0.75)] disabled:cursor-not-allowed disabled:opacity-70"
        >
          {isLoading ? (
            <Loader2 className="h-6 w-6 animate-spin" />
          ) : (
            <Rocket className="h-6 w-6 transition group-hover:-translate-y-0.5" />
          )}
          <span>{isLoading ? "Working…" : "Blast Updates"}</span>
        </button>

        <div className="flex items-center gap-2 text-sm text-slate-400">
          <span
            className={`h-2 w-2 rounded-full ${
              isLoading
                ? "animate-pulse bg-accent"
                : status === STATUS.error
                  ? "bg-rose-500"
                  : status === STATUS.done
                    ? "bg-emerald-400"
                    : "bg-slate-600"
            }`}
          />
          <span>{status}</span>
        </div>

        {recent && (
          <a
            href={recent.link}
            target="_blank"
            rel="noreferrer"
            className="group mt-4 flex max-w-lg items-start gap-3 rounded-xl border border-slate-800 bg-slate-900/50 px-5 py-4 text-left transition hover:border-accent/40 hover:bg-slate-900/80"
          >
            <ExternalLink className="mt-0.5 h-4 w-4 shrink-0 text-slate-500 transition group-hover:text-accent" />
            <div className="flex flex-col gap-1">
              <span className="text-xs uppercase tracking-wider text-slate-500">
                Latest dispatched
              </span>
              <span className="text-sm font-medium text-slate-100 group-hover:text-accent">
                {recent.title}
              </span>
              <span className="text-xs text-slate-500">
                {new Date(recent.published).toLocaleDateString()} ·{" "}
                {recent.author}
              </span>
            </div>
          </a>
        )}
      </div>
    </section>
  );
}
