import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { getBranches } from "../services/branchService";
import { getCart, clearCart, getTotal } from "../services/cartService";
import { checkout } from "../services/orderService";

function Checkout() {
  const navigate = useNavigate();
  const cart = getCart();
  const [branches, setBranches] = useState([]);
  const [branchId, setBranchId] = useState("");
  const [instructions, setInstructions] = useState("");
  const [error, setError] = useState("");

  // Run once when the page opens: load the branches
  useEffect(() => {
    getBranches()
      .then((data) => setBranches(data))
      .catch((err) => setError(err.message));
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");

    // send only ids and quantities, never prices
    const order = {
      branchId: branchId,
      items: cart.map((c) => ({
        menuItemId: c.id,
        quantity: c.quantity,
        specialInstructions: instructions,
      })),
    };

    try {
      await checkout(order);
      clearCart();
      navigate("/orders");
    } catch (err) {
      setError(err.message);
    }
  };

  // Nothing to checkout
  if (cart.length === 0) {
    return (
      <div className="tw:flex tw:min-h-[70vh] tw:items-center tw:justify-center tw:bg-[var(--rms-surface)] tw:px-4">
        <div className="tw:w-full tw:max-w-md tw:rounded-2xl tw:bg-white tw:p-8 tw:text-center tw:shadow-lg">
          <h2 className="tw:mb-2 tw:text-2xl tw:font-bold tw:text-[color:var(--rms-ink)]">Checkout</h2>
          <p className="tw:mb-6 tw:text-slate-500">Your cart is empty.</p>
          <Link to="/menu" className="rms-btn">Go to Menu</Link>
        </div>
      </div>
    );
  }

  return (
    <div className="tw:min-h-[80vh] tw:bg-[var(--rms-surface)] tw:px-4 tw:py-10">
      <div className="rms-form tw:mx-auto tw:max-w-4xl">
        <h2 className="rms-title">Checkout</h2>

        {error && <div className="alert alert-danger">{error}</div>}

        <div className="tw:grid tw:gap-6 tw:md:grid-cols-2">
          {/* order summary */}
          <div className="tw:rounded-2xl tw:bg-white tw:p-6 tw:shadow-lg">
            <h3 className="tw:mb-4 tw:text-lg tw:font-semibold tw:text-[color:var(--rms-ink)]">Your order</h3>

            <ul className="tw:m-0 tw:list-none tw:p-0">
              {cart.map((c) => (
                <li
                  key={c.id}
                  className="tw:flex tw:justify-between tw:border-b tw:border-slate-100 tw:py-2 tw:text-sm tw:text-slate-700"
                >
                  <span>{c.name} x {c.quantity}</span>
                  <span>{c.price * c.quantity}</span>
                </li>
              ))}
            </ul>

            <div className="tw:mt-4 tw:flex tw:justify-between tw:text-lg tw:font-bold tw:text-[color:var(--rms-ink)]">
              <span>Total</span>
              <span className="tw:text-[color:var(--rms-primary)]">{getTotal(cart)}</span>
            </div>
          </div>

          {/* delivery details */}
          <div className="tw:rounded-2xl tw:bg-white tw:p-6 tw:shadow-lg">
            <h3 className="tw:mb-4 tw:text-lg tw:font-semibold tw:text-[color:var(--rms-ink)]">Order details</h3>

            <form onSubmit={handleSubmit}>
              <div className="mb-3">
                <label className="form-label">Branch</label>
                <select
                  className="form-select"
                  value={branchId}
                  onChange={(e) => setBranchId(e.target.value)}
                  required
                >
                  <option value="">Choose a branch...</option>
                  {branches.map((b) => (
                    <option key={b.id} value={b.id}>{b.name}</option>
                  ))}
                </select>
              </div>

              <div className="mb-3">
                <label className="form-label">Special instructions</label>
                <textarea
                  className="form-control"
                  rows={3}
                  value={instructions}
                  onChange={(e) => setInstructions(e.target.value)}
                />
              </div>

              <button type="submit" className="rms-btn tw:w-full">Place Order</button>
            </form>
          </div>
        </div>
      </div>
    </div>
  );
}

export default Checkout;