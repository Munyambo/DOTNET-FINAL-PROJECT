import { BASE_URL, getHeaders, check } from "./config";

const API_URL = `${BASE_URL}/MenuItem`;

// VIEW AVAILABLE ITEMS (for the customer menu)
export async function getAvailableMenuItems() {
  const res = await fetch(`${API_URL}/GetAvailable`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// ----- ADMIN FUNCTIONS (added by Sarto for the Menu Items admin screen) -----

// VIEW ALL, including items that are not available (Admin and Staff)
export async function getMenuItems() {
  const res = await fetch(`${API_URL}/GetAll`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// CREATE (the API makes the id; categoryId is the category's id text)
export async function createMenuItem(item) {
  const res = await fetch(`${API_URL}/Create`, {
    method: "POST",
    headers: getHeaders(),
    body: JSON.stringify(item),
  });
  if (!res.ok) {
    // show the API's own message, like "This category does not exist."
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res.json();
}

// UPDATE
export async function updateMenuItem(item) {
  const res = await fetch(`${API_URL}/Update`, {
    method: "PUT",
    headers: getHeaders(),
    body: JSON.stringify(item),
  });
  if (!res.ok) {
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res.json();
}

// DELETE (the API refuses if the item is in past orders, and says why)
export async function deleteMenuItem(id) {
  const res = await fetch(`${API_URL}/Delete/${id}`, {
    method: "DELETE",
    headers: getHeaders(),
  });
  if (!res.ok) {
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res.json();
}

