// Forget who is logged in (the cart is kept)
export function endSession() {
  ["token", "role", "name", "userId"].forEach((key) => localStorage.removeItem(key));
}

// True while there is a login token that has not expired
export function isLoggedIn() {
  const token = localStorage.getItem("token");
  if (!token) return false;

  try {
    // the middle part of a JWT holds its expiry time, in seconds
    const payload = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
    return JSON.parse(atob(payload)).exp * 1000 > Date.now();
  } catch {
    return false; // not a real token
  }
}
