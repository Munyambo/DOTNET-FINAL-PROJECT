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

// WHO AM I (also says whether MFA is on)
export async function getMe() {
  const res = await fetch(`${API_URL}/Me`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// MFA OFF: needs the password and a current code
export async function disableMfa(password, code) {
  const res = await fetch(`${API_URL}/DisableMfa`, {
    method: "POST",
    headers: getHeaders(),
    body: JSON.stringify({ password, code }),
  });
  await check(res);
  return res.text();
}

// ADMIN: turn off MFA for a customer or staff member
export async function resetMfa(userId) {
  const res = await fetch(`${API_URL}/ResetMfa/${userId}`, {
    method: "PUT",
    headers: getHeaders(),
  });
  await check(res);
  return res.text();
}
