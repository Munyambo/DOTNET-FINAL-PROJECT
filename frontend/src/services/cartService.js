const KEY = "cart";

// Read the cart from localStorage (empty list if nothing saved yet)
export function getCart() {
  const saved = localStorage.getItem(KEY);
  return saved ? JSON.parse(saved) : [];
}

// Save the cart to localStorage
function saveCart(cart) {
  localStorage.setItem(KEY, JSON.stringify(cart));
}

// Add one item (or +1 if it is already in the cart)
export function addToCart(item) {
  const cart = getCart();
  const existing = cart.find((c) => c.id === item.id);

  if (existing) {
    existing.quantity += 1;
  } else {
    cart.push({ id: item.id, name: item.name, price: item.price, quantity: 1 });
  }
  saveCart(cart);
}

// Set a new quantity. If it drops to 0, the item is removed
export function changeQuantity(id, quantity) {
  let cart = getCart();

  if (quantity <= 0) {
    cart = cart.filter((c) => c.id !== id);
  } else {
    cart = cart.map((c) => (c.id === id ? { ...c, quantity } : c));
  }
  saveCart(cart);
  return cart; // returns the new cart so the page can show it
}

// Remove one item
export function removeFromCart(id) {
  const cart = getCart().filter((c) => c.id !== id);
  saveCart(cart);
  return cart;
}

// Empty the cart (used after a successful checkout)
export function clearCart() {
  saveCart([]);
}

// Total price of the cart
export function getTotal(cart) {
  return cart.reduce((sum, c) => sum + c.price * c.quantity, 0);
}