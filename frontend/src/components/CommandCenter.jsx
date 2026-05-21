import { useEffect, useState } from "react";
import { Loader2, Send, Clock, AlertTriangle, Star } from "lucide-react";
import { toast } from "sonner";
import { blastUpdates, fetchPreview, fetchHistory, fetchNextSend } from "../lib/api.js";

const TOPIC_LABEL = {
  dotnet: ".NET", ai: "AI / ML", cloud: "Cloud",
  devtools: "Dev Tools", startups: "Startups", general: "General",
  custom: "Custom",
};

export default function CommandCenter({ user }) {
  const [isLoading, setIsLoading] = useState(false);
  const [statusMsg, setStatusMsg] = useState("");
  const [preview, setPreview] = useState(null);
  const [history, setHistory] = useState(null);
  const [activeTab, setActiveTab] = useState("preview");
  const [nextSend, setNextSend] = useState(null);
  const [countdown, setCountdown] = useState("");

  useEffect(() => { fetchNextSend().then(setNextSend).catch(() => {}); }, [user]);
  useEffect(() => { if (activeTab === "preview") loadPreview(); else loadHistory(); /* eslint-disable-next-line */ }, [activeTab]);

  useEffect(() => {
    if (!nextSend?.nextSendUtc) { setCountdown(""); return; }
    const tick = () => {
      const ms = new Date(nextSend.nextSendUtc).getTime() - Date.now();
      if (ms <= 0) return setCountdown("any moment now");
      const h = Math.floor(ms / 3600000);
      const m = Math.floor((ms % 3600000) / 60000);
      setCountdown(h >= 1 ? `${h}h ${m}m` : `${m}m`);
    };
    tick();
    const id = setInterval(tick, 60000);
    return () => clearInterval(id);
  }, [nextSend]);

  const loadPreview = async () => {
    setPreview(null);
    try { setPreview(await fetchPreview()); } catch (e) { toast.error(e.message); }
  };
  const loadHistory = async () => {
    setHistory(null);
    try { setHistory(await fetchHistory()); } catch (e) { toast.error(e.message); }
  };

  const handleBlast = async () => {
    if (!user.emailVerified) return toast.error("Please verify your email first.");
    setIsLoading(true); setStatusMsg("Sending…");
    try {
      const result = await blastUpdates();
      toast.success(`Sent — ${result.itemCount} stories on their way.`);
      setStatusMsg(`Last sent: ${new Date().toLocaleTimeString()}`);
      fetchNextSend().then(setNextSend).catch(() => {});
      if (activeTab === "history") loadHistory();
    } catch (err) {
      toast.error(err.message);
      setStatusMsg("");
    } finally { setIsLoading(false); }
  };

  const greeting = getGreeting();

  return (
    <section className="flex flex-col gap-10 py-6">
      {/* Greeting */}
      <div className="flex flex-col gap-2">
        <h1 className="font-serif text-3xl font-medium text-ink-900 dark:text-paper-50 sm:text-4xl">
          {greeting}.
        </h1>
        <p className="text-base text-ink-500 dark:text-ink-300">
          Here's what's happening in tech today.
        </p>
      </div>

      {/* Status panel */}
      <div className="flex flex-col gap-4 rounded-2xl bg-white px-6 py-5 shadow-card dark:bg-night-800 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-col gap-1">
          {!user.emailVerified ? (
            <span className="text-sm text-amber dark:text-amber">
              ⚠ Verify your email to start receiving digests.
            </span>
          ) : nextSend?.snoozedUntil ? (
            <span className="text-sm text-ink-500 dark:text-ink-300">
              Snoozed until {new Date(nextSend.snoozedUntil).toLocaleDateString()}.
            </span>
          ) : nextSend?.nextSendUtc ? (
            <>
              <span className="text-xs uppercase tracking-wider text-ink-400">Next digest</span>
              <span className="font-serif text-lg text-ink-900 dark:text-paper-50">in {countdown}</span>
            </>
          ) : (
            <span className="text-sm text-ink-500 dark:text-ink-300">
              Auto-send is off. Use the button to send manually.
            </span>
          )}
        </div>

        <button onClick={handleBlast} disabled={isLoading || !user.emailVerified}
          className="inline-flex items-center justify-center gap-2 rounded-lg bg-sage px-5 py-2.5 text-sm font-medium text-white transition hover:bg-sage-dark disabled:opacity-50">
          {isLoading ? <Loader2 className="h-4 w-4 animate-spin" /> : <Send className="h-4 w-4" />}
          {isLoading ? "Sending" : "Send digest now"}
        </button>
      </div>

      {statusMsg && (
        <p className="-mt-6 text-center text-xs text-ink-400">{statusMsg}</p>
      )}

      {/* Tabs */}
      <div className="flex flex-col gap-4">
        <div className="flex items-center gap-6 border-b border-paper-200 dark:border-night-800">
          <TabButton active={activeTab === "preview"} onClick={() => setActiveTab("preview")}>
            Today's picks
          </TabButton>
          <TabButton active={activeTab === "history"} onClick={() => setActiveTab("history")}>
            Sent history
          </TabButton>
        </div>

        {activeTab === "preview" && <PreviewList posts={preview} />}
        {activeTab === "history" && <HistoryList rows={history} />}
      </div>
    </section>
  );
}

// ---- subcomponents ----

function TabButton({ active, onClick, children }) {
  return (
    <button onClick={onClick}
      className={`relative -mb-px pb-3 text-sm font-medium transition ${
        active
          ? "text-ink-900 dark:text-paper-50"
          : "text-ink-400 hover:text-ink-700 dark:text-ink-400 dark:hover:text-ink-300"
      }`}>
      {children}
      {active && <span className="absolute bottom-0 left-0 right-0 h-0.5 bg-sage" />}
    </button>
  );
}

function PreviewList({ posts }) {
  if (posts === null) return <Skeleton count={3} />;
  if (posts.length === 0) return <Empty msg="No posts found in your selected feeds." />;
  return (
    <div className="flex flex-col gap-4">
      {posts.map((p, i) => <PostCard key={i} p={p} />)}
    </div>
  );
}

function HistoryList({ rows }) {
  if (rows === null) return <Skeleton count={2} />;
  if (rows.length === 0) return <Empty msg="No digests sent yet — click 'Send digest now' to send your first." />;
  return (
    <div className="flex flex-col gap-4">
      {rows.map((h) => (
        <div key={h.id} className="rounded-xl bg-white px-5 py-4 shadow-card dark:bg-night-800">
          <div className="mb-2 flex items-center justify-between text-xs text-ink-400">
            <span className="inline-flex items-center gap-1.5">
              <Clock className="h-3 w-3" />{new Date(h.sentAt).toLocaleString()}
            </span>
            <span className={`rounded-full px-2 py-0.5 text-[10px] font-medium ${
              h.success ? "bg-sage-tint text-sage-dark dark:bg-sage/20 dark:text-sage-light" : "bg-terra-tint text-terra"
            }`}>
              {h.success ? "Sent" : "Failed"}
            </span>
          </div>
          <h4 className="font-serif text-base text-ink-900 dark:text-paper-50">{h.subject}</h4>
          <p className="mt-1 text-xs text-ink-400">{h.postCount} posts · {h.deliveryChannels}</p>
          {h.posts && h.posts.length > 0 && (
            <ul className="mt-3 flex flex-col gap-1.5">
              {h.posts.slice(0, 5).map((p, i) => (
                <li key={i} className="flex items-center gap-2">
                  <ImportanceDot importance={p.importance} />
                  <a href={p.link} target="_blank" rel="noreferrer"
                    className="text-sm text-ink-700 transition hover:text-sage dark:text-ink-300">
                    {p.title}
                  </a>
                </li>
              ))}
            </ul>
          )}
        </div>
      ))}
    </div>
  );
}

function PostCard({ p }) {
  const favicon = getFavicon(p.link);
  return (
    <a href={p.link} target="_blank" rel="noreferrer"
      className="group flex flex-col gap-3 rounded-xl bg-white px-6 py-5 shadow-card transition hover:shadow-card-hover dark:bg-night-800">

      {/* Top row: badges */}
      <div className="flex items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          <ImportanceBadge importance={p.importance} />
          {p.topicId && (
            <span className="rounded-md bg-paper-100 px-2 py-0.5 text-[10px] font-medium uppercase tracking-wider text-ink-500 dark:bg-night-700 dark:text-ink-300">
              {TOPIC_LABEL[p.topicId] ?? p.topicId}
            </span>
          )}
        </div>
        <span className="text-xs text-ink-400">{p.readingTimeMinutes} min read</span>
      </div>

      {/* Thumbnail */}
      {p.thumbnail && (
        <img src={p.thumbnail} alt="" loading="lazy"
          onError={(e) => (e.currentTarget.style.display = "none")}
          className="h-40 w-full rounded-lg object-cover" />
      )}

      {/* Title */}
      <h3 className="font-serif text-xl font-medium text-ink-900 transition group-hover:text-sage dark:text-paper-50">
        {p.title}
      </h3>

      {/* Summary */}
      {p.aiSummary ? (
        <p className="text-sm leading-relaxed text-ink-700 dark:text-ink-300">{p.aiSummary}</p>
      ) : (
        <p className="text-sm leading-relaxed text-ink-700 line-clamp-3 dark:text-ink-300">{p.summary}</p>
      )}

      {/* Source footer */}
      <div className="flex items-center gap-2 text-xs text-ink-400">
        {favicon && <img src={favicon} alt="" className="h-3.5 w-3.5 rounded" />}
        <span>{p.sourceName}</span>
        <span>·</span>
        <span>{new Date(p.published).toLocaleDateString()}</span>
      </div>
    </a>
  );
}

function ImportanceBadge({ importance }) {
  if (importance === "urgent")
    return <span className="inline-flex items-center gap-1 rounded-md bg-terra-tint px-2 py-0.5 text-[10px] font-medium text-terra"><AlertTriangle className="h-3 w-3" /> Urgent</span>;
  if (importance === "important")
    return <span className="inline-flex items-center gap-1 rounded-md bg-amber-tint px-2 py-0.5 text-[10px] font-medium text-amber"><Star className="h-3 w-3" /> Important</span>;
  return <span />;
}

function ImportanceDot({ importance }) {
  const c = importance === "urgent" ? "bg-terra" : importance === "important" ? "bg-amber" : "bg-paper-300 dark:bg-night-700";
  return <span className={`h-1.5 w-1.5 rounded-full ${c}`} />;
}

function Skeleton({ count }) {
  return (
    <div className="flex flex-col gap-4" aria-busy="true">
      {Array.from({ length: count }).map((_, i) => (
        <div key={i} className="animate-pulse rounded-xl bg-white px-6 py-5 shadow-card dark:bg-night-800">
          <div className="mb-3 flex gap-2">
            <div className="h-4 w-16 rounded bg-paper-100 dark:bg-night-700" />
            <div className="h-4 w-12 rounded bg-paper-100 dark:bg-night-700" />
          </div>
          <div className="mb-3 h-32 w-full rounded-lg bg-paper-100 dark:bg-night-700" />
          <div className="mb-2 h-4 w-3/4 rounded bg-paper-100 dark:bg-night-700" />
          <div className="h-3 w-1/2 rounded bg-paper-100 dark:bg-night-700" />
        </div>
      ))}
    </div>
  );
}

function Empty({ msg }) {
  return (
    <div className="flex flex-col items-center gap-3 rounded-xl bg-paper-100/50 px-6 py-12 text-center dark:bg-night-800/50">
      <div className="text-3xl opacity-40">📭</div>
      <p className="text-sm text-ink-500 dark:text-ink-400">{msg}</p>
    </div>
  );
}

function getGreeting() {
  const h = new Date().getHours();
  if (h < 5) return "Up late";
  if (h < 12) return "Good morning";
  if (h < 17) return "Good afternoon";
  return "Good evening";
}

function getFavicon(link) {
  try { return `https://www.google.com/s2/favicons?domain=${new URL(link).hostname}&sz=32`; }
  catch { return null; }
}
