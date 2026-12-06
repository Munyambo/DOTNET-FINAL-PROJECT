import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { getBranches } from "../services/branchService";
import { getCart, clearCart, getTotal } from "../services/cartService";
import { checkout } from "../services/orderService";

// true = use the fake branches and skip the API, false = use the real API
const USE_FAKE_DATA = false;

const fakeBranches = [
  { id: 1, name: "Kigali Main" },
  { id: 2, name: "Nyamirambo" },
];

function Checkout() {
  const navigate = useNavigate();
  const cart = getCart();
  const [branches, setBranches] = useState([]);
  const [branchId, setBranchId] = useState("");
  const [instructions, setInstructions] = useState("");
  const [error, setError] = useState("");

  // Run once when the page opens: load the branches
  useEffect(() => {
    if (USE_FAKE_DATA) {
      setBranches(fakeBranches);
    } else {
      getBranches()
        .then((data) => setBranches(data))
        .catch((err) => setError(err.message));
    }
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
      if (!USE_FAKE_DATA) {
        await checkout(order);
      }
      clearCart();
      navigate("/orders");
    } catch (err) {
      setError(err.message);
    }
  };

  // Nothing to checkout
  if (cart.length === 0) {
    return (
      <div className="container py-4">
        <h2>Checkout</h2>
        <p>Your cart is empty.</p>
        <Link to="/menu" className="btn btn-primary">Go to Menu</Link>
      </div>
    );
  }

  return (
    <div className="container py-4" style={{ maxWidth: "500px" }}>
      <h2>Checkout</h2>
      {error && <div className="alert alert-danger">{error}</div>}

      <ul className="list-group mb-3">
        {cart.map((c) => (
          <li key={c.id} className="list-group-item d-flex justify-content-between">
            <span>{c.name} x {c.quantity}</span>
            <span>{c.price * c.quantity}</span>
          </li>
        ))}
        <li className="list-group-item d-flex justify-content-between fw-bold">
          <span>Total</span>
          <span>{getTotal(cart)}</span>
        </li>
      </ul>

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
            value={instructions}
            onChange={(e) => setInstructions(e.target.value)}
          />
        </div>
        <button type="submit" className="btn btn-success">Place Order</button>
      </form>
    </div>
  );
}

export default Checkout;