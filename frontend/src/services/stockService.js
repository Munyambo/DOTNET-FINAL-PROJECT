import { BASE_URL, getHeaders, check } from "./config";

const API_URL = `${BASE_URL}/Stock`;

// Portions of every available dish at one branch (a dish with no stock row shows 0)
export async function getStockForBranch(branchId) {
  const res = await fetch(`${API_URL}/GetForBranch/${branchId}`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// SET (Admin only): how many portions of a dish a branch has
export async function setStock(stock) {
  const res = await fetch(`${API_URL}/Set`, {
    method: "PUT",
    headers: getHeaders(),
    body: JSON.stringify(stock),
  });
  await check(res);
  return res.json();
}
