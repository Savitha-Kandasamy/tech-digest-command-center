import { useEffect, useRef, useState } from "react";
import { X, Plus, Trash2, Send } from "lucide-react";
import { toast } from "sonner";
import { listTopics, sendTestEmail, snooze, updateSettings } from "../lib/api.js";

export default function SettingsDrawer({ open, user, onClose, onSaved }) {
  const [destEmails, setDestEmails] = useState("");
  const [dailyDigestEnabled, setDailyDigestEnabled] = useState(true);
  const [frequency, setFrequency] = useState("Daily");
  const [maxItems, setMaxItems] = useState(5);
  const [topics, setTopics] = useState([]);
  const [selectedTopics, setSelectedTopics] = useState(new Set());
  const [customFeeds, setCustomFeeds] = useState([]);
  const [newFeed, setNewFeed] = useState("");
  const [savedAt, setSavedAt] = useState(null);
  const debounceRef = useRef(null);
  const skipNextSave = useRef(true);

  useEffect(() => { if (open) listTopics().then(setTopics).catch(() => {}); }, [open]);

  useEffect(() => {
    if (open && user) {
      skipNextSave.current = true;
      setDestEmails((user.destinationEmails ?? [user.email]).join(", "));
      setDailyDigestEnabled(user.dailyDigestEnabled ?? true);
      setFrequency(user.frequency ?? "Daily");
      setMaxItems(user.maxItemsPerDigest ?? 5);
      setSelectedTopics(new Set(user.topics ?? []));
      setCustomFeeds(user.customFeeds ?? []);
    }
  }, [open, user]);

  useEffect(() => {
    if (!open) return;
    if (skipNextSave.current) { skipNextSave.current = false; return; }
    if (debounceRef.current) clearTimeout(debounceRef.current);
    debounceRef.current = setTimeout(async () => {
      try {
        const updated = await updateSettings({
          destinationEmails: destEmails.split(",").map((s) => s.trim()).filter(Boolean),
          dailyDigestEnabled, frequency, maxItemsPerDigest: maxItems,
          topics: [...selectedTopics], customFeeds,
        });
        onSaved?.(updated);
        setSavedAt(new Date());
      } catch (err) { toast.error(err.message); }
    }, 600);
    return () => debounceRef.current && clearTimeout(debounceRef.current);
  }, [destEmails, dailyDigestEnabled, frequency, maxItems, selectedTopics, customFeeds, open]);

  const toggleTopic = (id) => {
    const next = new Set(selectedTopics);
    next.has(id) ? next.delete(id) : next.add(id);
    setSelectedTopics(next);
  };

  const addFeed = () => {
    const u = newFeed.trim();
    if (!u) return;
    try { new URL(u); } catch { return toast.error("Invalid URL"); }
    setCustomFeeds([...customFeeds, u]); setNewFeed("");
  };

  const removeFeed = (i) => setCustomFeeds(customFeeds.filter((_, idx) => idx !== i));

  const handleTest = async () => {
    try { const r = await sendTestEmail(); toast.success(`Test sent to ${r.sentTo}`); }
    catch (err) { toast.error(err.message); }
  };

  const handleSnooze = async (days) => {
    try {
      const u = await snooze(days);
      onSaved?.(u);
      toast.success(days === 0 ? "Snooze cancelled." : `Snoozed ${days} day${days > 1 ? "s" : ""}.`);
    } catch (err) { toast.error(err.message); }
  };

  return (
    <>
      <div aria-hidden={!open} onClick={onClose}
        className={`fixed inset-0 z-40 bg-ink-900/30 backdrop-blur-sm transition-opacity duration-300 ${open ? "opacity-100" : "pointer-events-none opacity-0"}`} />
      <aside role="dialog" aria-label="Settings"
        className={`fixed right-0 top-0 z-50 h-full w-full max-w-md transform overflow-y-auto bg-paper-50 shadow-2xl transition-transform duration-300 ease-out dark:bg-night-900 ${open ? "translate-x-0" : "translate-x-full"}`}>
        <div className="sticky top-0 z-10 flex items-center justify-between bg-paper-50/95 px-6 py-5 backdrop-blur dark:bg-night-900/95">
          <div>
            <h2 className="font-serif text-xl font-medium text-ink-900 dark:text-paper-50">Settings</h2>
            <p className="text-xs text-ink-400">
              {savedAt ? `Saved · ${savedAt.toLocaleTimeString()}` : "Changes save automatically."}
            </p>
          </div>
          <button onClick={onClose} aria-label="Close"
            className="rounded-md p-2 text-ink-500 transition hover:bg-paper-100 dark:text-ink-300 dark:hover:bg-night-800">
            <X className="h-5 w-5" />
          </button>
        </div>

        <div className="flex flex-col gap-8 px-6 pb-12 pt-2">

          <Section title="Destinations">
            <Field label="Send to">
              <textarea value={destEmails} onChange={(e) => setDestEmails(e.target.value)} rows={2}
                placeholder="you@example.com, team@example.com" className={input} />
              <span className="mt-1 text-xs text-ink-400">Comma-separated.</span>
            </Field>
            <button onClick={handleTest} className={secondaryBtn}>
              <Send className="h-3.5 w-3.5" /> Send a test
            </button>
          </Section>

          <Section title="Schedule">
            <Toggle label="Daily digest enabled" checked={dailyDigestEnabled}
              onChange={(v) => setDailyDigestEnabled(v)} />
            <Field label="Frequency">
              <select value={frequency} onChange={(e) => setFrequency(e.target.value)} className={input}>
                <option value="Daily">Daily</option>
                <option value="Weekdays">Weekdays only</option>
                <option value="Weekly">Weekly (Mondays)</option>
                <option value="OnDemand">On-demand only</option>
              </select>
            </Field>
            <Field label="Posts per digest">
              <select value={maxItems} onChange={(e) => setMaxItems(Number(e.target.value))} className={input}>
                {[3, 5, 10, 15, 20, 25].map((n) => <option key={n} value={n}>{n} posts</option>)}
              </select>
            </Field>

            <div className="flex flex-col gap-2">
              <span className="text-xs font-medium text-ink-500 dark:text-ink-300">Snooze</span>
              <div className="flex flex-wrap gap-1.5">
                <button onClick={() => handleSnooze(1)} className={chip}>1 day</button>
                <button onClick={() => handleSnooze(7)} className={chip}>7 days</button>
                <button onClick={() => handleSnooze(30)} className={chip}>30 days</button>
                {user?.snoozeUntil && (
                  <button onClick={() => handleSnooze(0)} className={`${chip} text-terra hover:bg-terra-tint`}>
                    Unsnooze
                  </button>
                )}
              </div>
              {user?.snoozeUntil && (
                <span className="text-xs text-amber">Snoozed until {new Date(user.snoozeUntil).toLocaleDateString()}</span>
              )}
            </div>
          </Section>

          <Section title="Topics">
            <div className="grid grid-cols-2 gap-2">
              {topics.map((t) => (
                <label key={t.id} className={`flex cursor-pointer items-center gap-2 rounded-lg border px-3 py-2 text-sm transition ${
                  selectedTopics.has(t.id)
                    ? "border-sage bg-sage-tint text-ink-900 dark:border-sage dark:bg-sage/20 dark:text-paper-50"
                    : "border-paper-200 bg-white text-ink-500 hover:border-paper-300 dark:border-night-700 dark:bg-night-800 dark:text-ink-300"
                }`}>
                  <input type="checkbox" checked={selectedTopics.has(t.id)} onChange={() => toggleTopic(t.id)} className="h-3.5 w-3.5 accent-sage" />
                  {t.name}
                </label>
              ))}
            </div>
          </Section>

          <Section title="Custom RSS feeds">
            <div className="flex gap-2">
              <input value={newFeed} onChange={(e) => setNewFeed(e.target.value)} placeholder="https://example.com/feed.xml"
                className={`${input} flex-1`} />
              <button type="button" onClick={addFeed}
                className="rounded-lg border border-paper-200 bg-white px-3 text-ink-500 transition hover:border-sage hover:text-sage dark:border-night-700 dark:bg-night-800 dark:text-ink-300">
                <Plus className="h-4 w-4" />
              </button>
            </div>
            {customFeeds.length > 0 && (
              <ul className="flex flex-col gap-1.5">
                {customFeeds.map((u, i) => (
                  <li key={i} className="flex items-center justify-between gap-2 rounded-lg bg-paper-100 px-3 py-2 text-xs text-ink-700 dark:bg-night-800 dark:text-ink-300">
                    <span className="truncate">{u}</span>
                    <button type="button" onClick={() => removeFeed(i)} className="text-ink-400 transition hover:text-terra">
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </Section>
        </div>
      </aside>
    </>
  );
}

function Section({ title, children }) {
  return (
    <section className="flex flex-col gap-3">
      <h3 className="text-[11px] font-medium uppercase tracking-[0.15em] text-ink-400">{title}</h3>
      {children}
    </section>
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

function Toggle({ label, checked, onChange }) {
  return (
    <button type="button" onClick={() => onChange(!checked)}
      className="flex items-center justify-between rounded-lg px-2 py-1.5 transition hover:bg-paper-100 dark:hover:bg-night-800">
      <span className="text-sm text-ink-700 dark:text-ink-300">{label}</span>
      <span className={`relative inline-block h-5 w-9 rounded-full transition ${checked ? "bg-sage" : "bg-paper-300 dark:bg-night-700"}`}>
        <span className={`absolute top-0.5 h-4 w-4 rounded-full bg-white shadow transition-transform ${checked ? "translate-x-4" : "translate-x-0.5"}`} />
      </span>
    </button>
  );
}

const input = "rounded-lg border border-paper-200 bg-white px-3 py-2 text-sm text-ink-900 outline-none transition focus:border-sage dark:border-night-700 dark:bg-night-800 dark:text-paper-50";
const secondaryBtn = "inline-flex items-center justify-center gap-1.5 self-start rounded-lg border border-paper-200 bg-white px-3 py-1.5 text-xs font-medium text-ink-700 transition hover:border-sage hover:text-sage dark:border-night-700 dark:bg-night-800 dark:text-ink-300";
const chip = "rounded-md bg-paper-100 px-2.5 py-1 text-xs font-medium text-ink-700 transition hover:bg-paper-200 dark:bg-night-800 dark:text-ink-300 dark:hover:bg-night-700";
