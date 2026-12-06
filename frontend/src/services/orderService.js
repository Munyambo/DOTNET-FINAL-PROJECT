import { BASE_URL, getHeaders, check } from "./config";

const API_URL = `${BASE_URL}/Order`;

// CHECKOUT: send the cart to the API (prices come from the database)
export async function checkout(order) {
  const res = await fetch(`${API_URL}/Checkout`, {
    method: "POST",
    headers: getHeaders(),
    body: JSON.stringify(order),
  });
  await check(res);
  return res.text();
}

// VIEW ALL MY ORDERS
export async function getMyOrders() {
  const res = await fetch(`${API_URL}/GetMine`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// VIEW ONE OF MY ORDERS
export async function getMyOrderById(id) {
  const res = await fetch(`${API_URL}/GetMineById/${id}`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// ----- ADMIN AND STAFF FUNCTIONS (added by Sarto for the Staff Orders screen) -----

// VIEW ALL ORDERS (staff see only their own branch, admin sees all; the API decides)
export async function getOrders() {
  const res = await fetch(`${API_URL}/GetAll`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// VIEW ONE ORDER
export async function getOrder(id) {
  const res = await fetch(`${API_URL}/Get/${id}`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// CHANGE THE STATUS (Pending, Preparing, Ready, Completed or Cancelled)
export async function updateOrderStatus(id, status) {
  const res = await fetch(`${API_URL}/UpdateStatus/${id}`, {
    method: "PUT",
    headers: getHeaders(),
    body: JSON.stringify({ status }),
  });
  if (!res.ok) {
    // show the API's own message, like "This order is Completed and can no longer be changed."
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res.json();
}