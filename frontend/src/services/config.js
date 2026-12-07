import { endSession } from "./session";

// The address of our C# API (from launchSettings.json)
export const BASE_URL = "/api";

// Headers for every request (adds the login token once we have JWT)
export function getHeaders() {
  const token = localStorage.getItem("token");
  return {
    "Content-Type": "application/json",
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  };
}

// Throws a clear error if the API said no (shows the API's own message)
export async function check(res) {
  if (!res.ok) {
    // the login is no longer accepted (for example it expired): log in again
    // (a 401 from Login itself just means a wrong password or code)
    if (res.status === 401 && !res.url.endsWith("/Auth/Login")) {
      endSession();
      window.location.assign("/login");
    }
    if (res.status === 429) throw new Error("Too many tries. Wait a minute and try again.");
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res;
}