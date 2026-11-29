import { useState } from "react";
import { Link } from "react-router-dom";
import {
  getCart,
  changeQuantity,
  removeFromCart,
  clearCart,
  getTotal,
} from "../services/cartService";

function Cart() {
  const [cart, setCart] = useState(getCart());

  const handleClear = () => {
    clearCart();
    setCart([]);
  };

  // Empty cart
  if (cart.length === 0) {
    return (
      <div className="container py-4">
        <h2>Cart</h2>
        <p>Your cart is empty.</p>
        <Link to="/menu" className="btn btn-primary">Go to Menu</Link>
      </div>
    );
  }

  return (
    <div className="container py-4">
      <h2>Cart</h2>

      <table className="table">
        <thead>
          <tr>
            <th>Item</th>
            <th>Price</th>
            <th>Quantity</th>
            <th>Subtotal</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {cart.map((c) => (
            <tr key={c.id}>
              <td>{c.name}</td>
              <td>{c.price}</td>
              <td>
                <button
                  className="btn btn-outline-secondary btn-sm"
                  onClick={() => setCart(changeQuantity(c.id, c.quantity - 1))}
                >
                  -
                </button>
                <span className="mx-2">{c.quantity}</span>
                <button
                  className="btn btn-outline-secondary btn-sm"
                  onClick={() => setCart(changeQuantity(c.id, c.quantity + 1))}
                >
                  +
                </button>
              </td>
              <td>{c.price * c.quantity}</td>
              <td>
                <button
                  className="btn btn-danger btn-sm"
                  onClick={() => setCart(removeFromCart(c.id))}
                >
                  Remove
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <h4>Total: {getTotal(cart)}</h4>

      <button className="btn btn-outline-danger me-2" onClick={handleClear}>
        Clear cart
      </button>
      <Link to="/checkout" className="btn btn-success">
        Proceed to Checkout
      </Link>
    </div>
  );
}

export default Cart;