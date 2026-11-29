import { useState } from "react";

const statuses = ["Pending", "Confirmed", "Preparing", "Ready", "Completed", "Cancelled"];

// FAKE DATA for now.
// TODO: later load the orders with getOrders() from orderService
const fakeOrders = [
  {
    id: 1,
    customerName: "Kamali Kamanzi",
    branchName: "Kigali Main",
    orderDate: "2026-11-28T10:30:00",
    status: "Pending",
    totalAmount: 12500,
    items: [
      { id: 1, name: "Grilled Chicken", quantity: 1, unitPrice: 8500, specialInstructions: "No salt" },
      { id: 2, name: "Orange Juice", quantity: 2, unitPrice: 2000, specialInstructions: "" },
    ],
  },
  {
    id: 2,
    customerName: "test1",
    branchName: "Kigali Main",
    orderDate: "2026-11-28T11:15:00",
    status: "Preparing",
    totalAmount: 3000,
    items: [{ id: 3, name: "Ice Cream", quantity: 1, unitPrice: 3000, specialInstructions: "" }],
  },
];

function StaffOrders() {
  const [orders, setOrders] = useState(fakeOrders);
  const [selected, setSelected] = useState(null); // the order shown in the details panel
  const [newStatus, setNewStatus] = useState("");
  const [error, setError] = useState(null);
  const [message, setMessage] = useState(null);

  // Details button = show the order and its items
  function handleView(o) {
    // TODO: later call getOrder(o.id) from orderService to get the full order
    setSelected(o);
    setNewStatus(o.status);
    setMessage(null);
    setError(null);
  }

  // Update the status of the selected order
  function handleUpdateStatus() {
    // TODO: later call updateOrderStatus(selected.id, newStatus), then reload the list
    setOrders(orders.map((o) => (o.id === selected.id ? { ...o, status: newStatus } : o)));
    setSelected({ ...selected, status: newStatus });
    setMessage("Status updated to " + newStatus + ".");
  }

  function handleClose() {
    setSelected(null);
    setMessage(null);
  }

  return (
    <div className="container py-4">
      <h1>Orders</h1>
      {error && <div className="alert alert-danger">{error}</div>}

      <table className="table">
        <thead>
          <tr>
            <th>#</th>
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
              <td>{o.id}</td>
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
            <h4>Order #{selected.id}</h4>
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
                    <td>{i.name}</td>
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

            <div className="row g-2">
              <div className="col-md-4">
                <select
                  className="form-select"
                  value={newStatus}
                  onChange={(e) => setNewStatus(e.target.value)}
                >
                  {statuses.map((s) => (
                    <option key={s} value={s}>
                      {s}
                    </option>
                  ))}
                </select>
              </div>
              <div className="col-md-4">
                <button className="btn btn-success me-2" onClick={handleUpdateStatus}>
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