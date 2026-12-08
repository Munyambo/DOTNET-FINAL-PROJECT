import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { getBranches } from "../services/branchService";
import { getCart, clearCart, getTotal } from "../services/cartService";
import { checkout } from "../services/orderService";
import { getStockForBranch } from "../services/stockService";

function Checkout() {
  const navigate = useNavigate();
  const cart = getCart();
  const [branches, setBranches] = useState([]);
  const [branchId, setBranchId] = useState("");
  const [instructions, setInstructions] = useState("");
  const [error, setError] = useState("");
  const [stock, setStock] = useState(null); // portions left at the chosen branch, by dish id

  // Run once when the page opens: load the branches
  useEffect(() => {
    getBranches()
      .then((data) => setBranches(data))
      .catch((err) => setError(err.message));
  }, []);

  // Choosing a branch also loads how many portions it has left of each dish
  const handleBranchChange = (id) => {
    setBranchId(id);
    setStock(null);
    if (!id) return;
    getStockForBranch(id)
      .then((rows) => setStock(Object.fromEntries(rows.map((r) => [r.menuItemId, r.quantity]))))
      .catch((err) => setError(err.message));
  };

  // How many portions of a dish are left (null = no branch chosen yet)
  const portionsLeft = (id) => (stock ? (stock[id] ?? 0) : null);

  // Any dish in the cart that this branch cannot make enough of?
  const notEnough = stock !== null && cart.some((c) => portionsLeft(c.id) < c.quantity);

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
                  <span>
                    {c.name} x {c.quantity}
                    {portionsLeft(c.id) !== null && (
                      <span
                        className={
                          "tw:ml-2 tw:text-xs tw:font-semibold " +
                          (portionsLeft(c.id) >= c.quantity ? "tw:text-green-600" : "tw:text-red-600")
                        }
                      >
                        {portionsLeft(c.id) === 0 ? "out of stock" : `${portionsLeft(c.id)} left`}
                      </span>
                    )}
                  </span>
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
                  onChange={(e) => handleBranchChange(e.target.value)}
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

              {notEnough && (
                <div className="alert alert-warning">
                  This branch does not have enough of some dishes. Lower the quantity in your cart or choose another branch.
                </div>
              )}

              <button type="submit" className="rms-btn tw:w-full" disabled={notEnough}>Place Order</button>
            </form>
          </div>
        </div>
      </div>
    </div>
  );
}

export default Checkout;