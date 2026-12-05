import { BASE_URL, getHeaders, check } from "./config";

const API_URL = `${BASE_URL}/Category`;

// VIEW ALL (anyone can read the categories)
export async function getCategories() {
  const res = await fetch(`${API_URL}/GetAll`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// VIEW ONE
export async function getCategory(id) {
  const res = await fetch(`${API_URL}/Get/${id}`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// CREATE (Admin only, the API makes the id)
export async function createCategory(category) {
  const res = await fetch(`${API_URL}/Create`, {
    method: "POST",
    headers: getHeaders(),
    body: JSON.stringify(category),
  });
  if (!res.ok) {
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res.json();
}

// UPDATE (Admin only)
export async function updateCategory(category) {
  const res = await fetch(`${API_URL}/Update`, {
    method: "PUT",
    headers: getHeaders(),
    body: JSON.stringify(category),
  });
  if (!res.ok) {
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res.json();
}

// DELETE (Admin only; refused if the category still has menu items, and the API says why)
export async function deleteCategory(id) {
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