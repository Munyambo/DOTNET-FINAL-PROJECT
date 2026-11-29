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