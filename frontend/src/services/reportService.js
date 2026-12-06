import { BASE_URL, getHeaders } from "./config";

const API_URL = `${BASE_URL}/Reports`;

// One small function used by the three reports that have a date filter.
// "from" and "to" are optional and look like 2026-12-01.
async function getReport(action, from, to) {
  const params = new URLSearchParams();
  if (from) params.append("from", from);
  if (to) params.append("to", to);
  const query = params.toString() ? `?${params.toString()}` : "";

  const res = await fetch(`${API_URL}/${action}${query}`, { headers: getHeaders() });
  if (!res.ok) {
    // show the API's own message, like "'from' must not be after 'to'."
    const message = await res.text();
    throw new Error(message || `API error ${res.status}`);
  }
  return res.json();
}

// DASHBOARD: totalOrders, pendingOrders, totalSales (Admin only)
export async function getDashboard() {
  const res = await fetch(`${API_URL}/Dashboard`, { headers: getHeaders() });
  if (!res.ok) throw new Error(`API error ${res.status}`);
  return res.json();
}

// SALES PER BRANCH: [{ branchId, branchName, orders, sales }]
export function getSalesPerBranch(from, to) {
  return getReport("SalesPerBranch", from, to);
}

// TOP 5 ITEMS: [{ menuItemId, menuItemName, quantitySold, revenue }]
export function getTopItems(from, to) {
  return getReport("TopItems", from, to);
}

// ORDERS BY STATUS: [{ status, count }]
export function getOrdersByStatus(from, to) {
  return getReport("OrdersByStatus", from, to);
}