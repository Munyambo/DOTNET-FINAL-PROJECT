import { BASE_URL, getHeaders, check } from "./config";

const API_URL = `${BASE_URL}/Profile`;

// VIEW MY PROFILE (the API knows who I am from the token)
export async function getMyProfile() {
  const res = await fetch(`${API_URL}/GetMine`, { headers: getHeaders() });
  await check(res);
  return res.json();
}

// UPDATE MY PROFILE
export async function updateMyProfile(profile) {
  const res = await fetch(`${API_URL}/UpdateMine`, {
    method: "PUT",
    headers: getHeaders(),
    body: JSON.stringify(profile),
  });
  await check(res);
  return res.text();
}