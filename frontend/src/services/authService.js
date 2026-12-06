import { BASE_URL, getHeaders, check } from "./config";

const API_URL = `${BASE_URL}/Auth`;


export async function login(email, password, code) {
  const res = await fetch(`${API_URL}/Login`, {
    method: "POST",
    headers: getHeaders(),
    body: JSON.stringify({ email, password, code }),
  });
  await check(res);
  return res.json();
}

// REGISTER: sends the new customer's details
export async function register(data) {
  const res = await fetch(`${API_URL}/Register`, {
    method: "POST",
    headers: getHeaders(),
    body: JSON.stringify(data),
  });
  await check(res);
  return res.text();
}
// MFA SETUP
export async function setupMfa() {
  const res = await fetch(`${API_URL}/SetupMfa`, {
    method: "POST",
    headers: getHeaders(),
  });
  await check(res);
  return res.json();
}

// MFA ON: confirm with a 6-digit code from the phone
export async function enableMfa(code) {
  const res = await fetch(`${API_URL}/EnableMfa`, {
    method: "POST",
    headers: getHeaders(),
    body: JSON.stringify({ code }),
  });
  await check(res);
  return res.text();
}