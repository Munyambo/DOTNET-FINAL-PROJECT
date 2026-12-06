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
      <div className="tw:flex tw:min-h-[70vh] tw:items-center tw:justify-center tw:bg-[var(--rms-surface)] tw:px-4">
        <div className="tw:w-full tw:max-w-md tw:rounded-2xl tw:bg-white tw:p-8 tw:text-center tw:shadow-lg">
          <h2 className="tw:mb-2 tw:text-2xl tw:font-bold tw:text-[color:var(--rms-ink)]">Your Cart</h2>
          <p className="tw:mb-6 tw:text-slate-500">Your cart is empty.</p>
          <Link to="/menu" className="rms-btn">Go to Menu</Link>
        </div>
      </div>
    );
  }

  return (
    <div className="tw:min-h-[80vh] tw:bg-[var(--rms-surface)] tw:px-4 tw:py-10">
      <div className="tw:mx-auto tw:max-w-4xl">
        <h2 className="rms-title">Your Cart</h2>

        <div className="tw:rounded-2xl tw:bg-white tw:p-6 tw:shadow-lg">
          <div className="tw:overflow-x-auto">
            <table className="table align-middle mb-0">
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
                    <td className="tw:font-medium tw:text-[color:var(--rms-ink)]">{c.name}</td>
                    <td>{c.price}</td>
                    <td>
                      <div className="tw:flex tw:items-center tw:gap-2">
                        <button
                          onClick={() => setCart(changeQuantity(c.id, c.quantity - 1))}
                          className="tw:h-8 tw:w-8 tw:cursor-pointer tw:rounded-full tw:border-0 tw:bg-slate-200 tw:font-bold tw:hover:bg-slate-300"
                        >
                          -
                        </button>
                        <span className="tw:w-6 tw:text-center">{c.quantity}</span>
                        <button
                          onClick={() => setCart(changeQuantity(c.id, c.quantity + 1))}
                          className="tw:h-8 tw:w-8 tw:cursor-pointer tw:rounded-full tw:border-0 tw:bg-slate-200 tw:font-bold tw:hover:bg-slate-300"
                        >
                          +
                        </button>
                      </div>
                    </td>
                    <td className="tw:font-semibold">{c.price * c.quantity}</td>
                    <td>
                      <button
                        onClick={() => setCart(removeFromCart(c.id))}
                        className="tw:cursor-pointer tw:border-0 tw:bg-transparent tw:text-sm tw:text-red-600 tw:hover:underline"
                      >
                        Remove
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="tw:mt-6 tw:flex tw:justify-end tw:text-xl tw:font-bold tw:text-[color:var(--rms-ink)]">
            <span className="tw:mr-3">Total</span>
            <span className="tw:text-[color:var(--rms-primary)]">{getTotal(cart)}</span>
          </div>

          <div className="tw:mt-6 tw:flex tw:flex-wrap tw:items-center tw:justify-between tw:gap-3">
            <Link
              to="/menu"
              className="tw:rounded-lg tw:border tw:border-slate-300 tw:px-4 tw:py-2 tw:text-sm tw:font-semibold tw:text-slate-700 tw:no-underline tw:hover:bg-slate-100"
            >
              Continue shopping
            </Link>

            <div className="tw:flex tw:items-center tw:gap-3">
              <button
                onClick={handleClear}
                className="tw:cursor-pointer tw:rounded-lg tw:border tw:border-red-300 tw:bg-transparent tw:px-4 tw:py-2 tw:text-sm tw:font-semibold tw:text-red-600 tw:hover:bg-red-50"
              >
                Clear cart
              </button>
              <Link to="/checkout" className="rms-btn">Proceed to Checkout</Link>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

export default Cart;