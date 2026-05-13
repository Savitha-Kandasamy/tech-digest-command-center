const BASE_URL = import.meta.env.VITE_API_URL ?? "http://localhost:5231";

export async function blastUpdates({ email, whatsAppNumber, maxItems = 5 }) {
  const res = await fetch(`${BASE_URL}/api/notify`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email, whatsAppNumber, maxItems }),
  });

  const raw = await res.text();
  let body;
  try {
    body = raw ? JSON.parse(raw) : null;
  } catch {
    body = { error: raw };
  }

  if (!res.ok) {
    const message = body?.error ?? `Request failed (${res.status})`;
    throw new Error(message);
  }
  return body;
}

export async function fetchPreview(maxItems = 5) {
  const res = await fetch(`${BASE_URL}/api/notify/feed?maxItems=${maxItems}`);
  if (!res.ok) throw new Error(`Preview fetch failed (${res.status})`);
  return res.json();
}
