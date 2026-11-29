import { BASE_URL, getHeaders, check } from "./config";

const API_URL = `${BASE_URL}/MenuItem`;

// VIEW AVAILABLE ITEMS (for the customer menu)
export async function getAvailableMenuItems() {
  const res = await fetch(`${API_URL}/GetAvailable`, { headers: getHeaders() });
  await check(res);
  return res.json();
}