import { useEffect, useState } from "react";
import { getOrders, getOrder, updateOrderStatus } from "../services/orderService";

// The only statuses the API accepts
const statuses = ["Pending", "Preparing", "Ready", "Completed", "Cancelled"];

function StaffOrders() {
  const [orders, setOrders] = useState([]);
  const [selected, setSelected] = useState(null); // the order shown in the details panel
  const [newStatus, setNewStatus] = useState("");
  const [error, setError] = useState(null);
  const [message, setMessage] = useState(null);

  // Get the orders from the API (staff only get their own branch)
  function loadOrders() {
    getOrders()
      .then((data) => setOrders(data))
      .catch((err) => setError(err.message));
  }

  // Run once when the page opens
  useEffect(() => {
    loadOrders();
  }, []);

  // Details button = load the order and show its items
  async function handleView(o) {
    setError(null);
    setMessage(null);
    try {
      const full = await getOrder(o.id);
      setSelected(full);
      setNewStatus(full.status);
    } catch (err) {
      setError(err.message);
    }
  }

  // Update the status of the selected order
  async function handleUpdateStatus() {
    setError(null);
    setMessage(null);
    try {
      const updated = await updateOrderStatus(selected.id, newStatus);
      setSelected(updated);
      setMessage("Status updated to " + updated.status + ".");
      loadOrders();
    } catch (err) {
      setError(err.message);
    }
  }

  function handleClose() {
    setSelected(null);
    setMessage(null);
  }

  // Completed and Cancelled orders can no longer change
  const isFinal = selected && (selected.status === "Completed" || selected.status === "Cancelled");

  return (
    <div className="container py-4">
      <h1>Orders</h1>
      {error && <div className="alert alert-danger">{error}</div>}

      <table className="table">
        <thead>
          <tr>
            <th>Customer</th>
            <th>Branch</th>
            <th>Date</th>
            <th>Status</th>
            <th>Total</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {orders.map((o) => (
            <tr key={o.id}>
              <td>{o.customerName}</td>
              <td>{o.branchName}</td>
              <td>{new Date(o.orderDate).toLocaleString()}</td>
              <td>{o.status}</td>
              <td>{o.totalAmount}</td>
              <td>
                <button className="btn btn-primary btn-sm" onClick={() => handleView(o)}>
                  Details
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {selected && (
        <div className="card mt-4">
          <div className="card-body">
            <h4>Order details</h4>
            <p>
              {selected.customerName} — {selected.branchName} —{" "}
              {new Date(selected.orderDate).toLocaleString()}
            </p>

            <table className="table">
              <thead>
                <tr>
                  <th>Item</th>
                  <th>Quantity</th>
                  <th>Unit price</th>
                  <th>Special instructions</th>
                </tr>
              </thead>
              <tbody>
                {selected.items.map((i) => (
                  <tr key={i.id}>
                    <td>{i.menuItemName}</td>
                    <td>{i.quantity}</td>
                    <td>{i.unitPrice}</td>
                    <td>{i.specialInstructions}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            <p>
              <strong>Total: {selected.totalAmount}</strong>
            </p>

            {message && <div className="alert alert-success">{message}</div>}
            {isFinal && (
              <div className="alert alert-secondary">
                This order is {selected.status} and can no longer be changed.
              </div>
            )}

            <div className="row g-2">
              <div className="col-md-4">
                <select
                  className="form-select"
                  value={newStatus}
                  onChange={(e) => setNewStatus(e.target.value)}
                  disabled={isFinal}
                >
                  {statuses.map((s) => (
                    <option key={s} value={s}>
                      {s}
                    </option>
                  ))}
                </select>
              </div>
              <div className="col-md-4">
                <button
                  className="btn btn-success me-2"
                  onClick={handleUpdateStatus}
                  disabled={isFinal}
                >
                  Update status
                </button>
                <button className="btn btn-secondary" onClick={handleClose}>
                  Close
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

export default StaffOrders;