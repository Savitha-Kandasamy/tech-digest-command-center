const BASE_URL = import.meta.env.VITE_API_URL ?? "http://localhost:5231";
const TOKEN_KEY = "tech-digest-token";

export const getToken = () => localStorage.getItem(TOKEN_KEY);
export const setToken = (t) =>
  t ? localStorage.setItem(TOKEN_KEY, t) : localStorage.removeItem(TOKEN_KEY);

async function request(path, { method = "GET", body, auth = false } = {}) {
  const headers = { "Content-Type": "application/json" };
  if (auth) {
    const t = getToken();
    if (t) headers.Authorization = `Bearer ${t}`;
  }
  const res = await fetch(`${BASE_URL}${path}`, {
    method,
    headers,
    body: body ? JSON.stringify(body) : undefined,
  });
  const text = await res.text();
  let data;
  try { data = text ? JSON.parse(text) : null; } catch { data = { error: text }; }
  if (!res.ok) {
    if (res.status === 429) throw new Error("Too many attempts. Try again in 15 minutes.");
    throw new Error(data?.error ?? `Request failed (${res.status})`);
  }
  return data;
}

// Auth
export const register = (email, password) => request("/api/auth/register", { method: "POST", body: { email, password } });
export const verifyEmail = (email, code) => request("/api/auth/verify-email", { method: "POST", body: { email, code } });
export const resendCode = (email) => request("/api/auth/resend-code", { method: "POST", body: { email } });
export const login = (email, password) => request("/api/auth/login", { method: "POST", body: { email, password } });
export const forgotPassword = (email) => request("/api/auth/forgot-password", { method: "POST", body: { email } });
export const resetPassword = (token, newPassword) => request("/api/auth/reset-password", { method: "POST", body: { token, newPassword } });
export const fetchMe = () => request("/api/auth/me", { auth: true });
export const listTopics = () => request("/api/auth/topics");
export const updateSettings = (payload) => request("/api/auth/settings", { method: "PUT", auth: true, body: payload });
export const snooze = (days) => request("/api/auth/snooze", { method: "POST", auth: true, body: { days } });
export const completeOnboarding = () => request("/api/auth/complete-onboarding", { method: "POST", auth: true });
export const sendTestEmail = () => request("/api/auth/test-email", { method: "POST", auth: true });

// Digest
export const blastUpdates = ({ maxItems } = {}) =>
  request("/api/notify", { method: "POST", auth: true, body: { maxItems } });
export const fetchPreview = (maxItems) => {
  const qs = maxItems ? `?maxItems=${maxItems}` : "";
  return request(`/api/notify/preview${qs}`, { auth: true });
};
export const fetchHistory = () => request("/api/notify/history", { auth: true });
export const fetchNextSend = () => request("/api/notify/next-send", { auth: true });
