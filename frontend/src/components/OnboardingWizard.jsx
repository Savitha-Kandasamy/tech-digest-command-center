import { useEffect, useState } from "react";
import { ArrowRight } from "lucide-react";
import { toast } from "sonner";
import { completeOnboarding, listTopics, updateSettings, verifyEmail, resendCode } from "../lib/api.js";

const STEPS = ["Verify email", "Pick topics", "All set"];

export default function OnboardingWizard({ user, onComplete }) {
  const [step, setStep] = useState(user.emailVerified ? 1 : 0);
  const [topics, setTopics] = useState([]);
  const [selected, setSelected] = useState(new Set(user.topics ?? []));
  const [code, setCode] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => { listTopics().then(setTopics).catch(() => {}); }, []);

  const toggle = (id) => {
    const next = new Set(selected);
    next.has(id) ? next.delete(id) : next.add(id);
    setSelected(next);
  };

  const submitVerify = async () => {
    setBusy(true);
    try { await verifyEmail(user.email, code); setStep(1); toast.success("Verified."); }
    catch (e) { toast.error(e.message); }
    finally { setBusy(false); }
  };

  const submitTopics = async () => {
    if (selected.size === 0) return toast.error("Pick at least one.");
    setBusy(true);
    try { await updateSettings({ topics: [...selected], dailyDigestEnabled: true }); setStep(2); }
    catch (e) { toast.error(e.message); }
    finally { setBusy(false); }
  };

  const finish = async () => {
    setBusy(true);
    try { const u = await completeOnboarding(); onComplete(u); }
    catch (e) { toast.error(e.message); }
    finally { setBusy(false); }
  };

  return (
    <div className="flex min-h-screen items-center justify-center px-6">
      <div className="w-full max-w-lg">
        <div className="mb-8 text-center">
          <span className="font-serif text-2xl font-medium text-ink-900 dark:text-paper-50">Tech Digest</span>
        </div>

        <div className="rounded-2xl bg-white px-8 py-9 shadow-card dark:bg-night-800">
          {/* Dot stepper */}
          <div className="mb-6 flex items-center justify-center gap-2">
            {STEPS.map((_, i) => (
              <div key={i}
                className={`h-1.5 rounded-full transition-all ${
                  i === step ? "w-8 bg-sage"
                  : i < step ? "w-1.5 bg-sage"
                  : "w-1.5 bg-paper-200 dark:bg-night-700"
                }`} />
            ))}
          </div>

          <div className="mb-6 text-center">
            <p className="text-xs uppercase tracking-[0.2em] text-ink-400 dark:text-ink-400">
              Step {step + 1} of {STEPS.length}
            </p>
            <h1 className="mt-2 font-serif text-2xl font-medium text-ink-900 dark:text-paper-50">
              {STEPS[step]}
            </h1>
          </div>

          {step === 0 && (
            <div className="flex flex-col gap-4">
              <p className="text-center text-sm text-ink-500 dark:text-ink-300">
                We sent a code to <strong className="text-ink-900 dark:text-paper-50">{user.email}</strong>.
              </p>
              <input value={code} onChange={(e) => setCode(e.target.value)} maxLength={6}
                placeholder="000000"
                className="rounded-lg border border-paper-200 bg-paper-50 px-3 py-3 text-center font-mono text-2xl tracking-[0.4em] text-ink-900 outline-none transition focus:border-sage focus:bg-white dark:border-night-700 dark:bg-night-900 dark:text-paper-50 dark:focus:bg-night-800" />
              <button type="button"
                onClick={async () => { await resendCode(user.email); toast.success("New code sent."); }}
                className="self-center text-xs text-ink-500 hover:text-ink-900 dark:text-ink-300 dark:hover:text-paper-50">
                Resend code
              </button>
              <button onClick={submitVerify} disabled={busy} className={primaryBtn}>
                Verify <ArrowRight className="h-4 w-4" />
              </button>
            </div>
          )}

          {step === 1 && (
            <div className="flex flex-col gap-4">
              <p className="text-center text-sm text-ink-500 dark:text-ink-300">
                Choose what to read. You can adjust this later.
              </p>
              <div className="grid grid-cols-2 gap-2">
                {topics.map((t) => (
                  <label key={t.id} className={`flex cursor-pointer items-center gap-2 rounded-lg border px-3 py-2.5 text-sm transition ${
                    selected.has(t.id)
                      ? "border-sage bg-sage-tint text-ink-900 dark:border-sage dark:bg-sage/20 dark:text-paper-50"
                      : "border-paper-200 bg-paper-50 text-ink-500 hover:border-paper-300 dark:border-night-700 dark:bg-night-900 dark:text-ink-300 dark:hover:border-night-600"
                  }`}>
                    <input type="checkbox" checked={selected.has(t.id)} onChange={() => toggle(t.id)} className="h-3.5 w-3.5 accent-sage" />
                    {t.name}
                  </label>
                ))}
              </div>
              <button onClick={submitTopics} disabled={busy} className={primaryBtn}>
                Continue <ArrowRight className="h-4 w-4" />
              </button>
            </div>
          )}

          {step === 2 && (
            <div className="flex flex-col items-center gap-5 text-center">
              <div className="text-4xl">🌿</div>
              <p className="text-sm text-ink-500 dark:text-ink-300">
                You're all set. Your digest will arrive at <strong className="text-ink-900 dark:text-paper-50">{user.email}</strong> at 9:30 AM IST.
              </p>
              <button onClick={finish} disabled={busy} className={primaryBtn}>
                Open dashboard <ArrowRight className="h-4 w-4" />
              </button>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

const primaryBtn = "inline-flex items-center justify-center gap-2 rounded-lg bg-sage px-4 py-2.5 text-sm font-medium text-white transition hover:bg-sage-dark disabled:opacity-50";
