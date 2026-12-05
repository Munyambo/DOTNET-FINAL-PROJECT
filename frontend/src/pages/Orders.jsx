import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getMyOrders } from "../services/orderService";

// true = use the fake list below, false = use the real API
const USE_FAKE_DATA = false;

const fakeOrders = [
  { id: 1, orderDate: "2026-11-28T12:30:00", branchName: "Kigali Main", status: "Preparing", totalAmount: 14000 },
  { id: 2, orderDate: "2026-11-25T18:10:00", branchName: "Nyamirambo", status: "Completed", totalAmount: 6000 },
];

function Orders() {
  const [orders, setOrders] = useState([]);
  const [error, setError] = useState("");

  // Run once when the page opens
  useEffect(() => {
    if (USE_FAKE_DATA) {
      setOrders(fakeOrders);
    } else {
      getMyOrders()
        .then((data) => setOrders(data))
        .catch((err) => setError(err.message));
    }
  }, []);

  return (
    <div className="container py-4">
      <h2>My Orders</h2>
      {error && <div className="alert alert-danger">{error}</div>}

      {orders.length === 0 ? (
        <p>You have no orders yet.</p>
      ) : (
        <table className="table">
          <thead>
            <tr>
              <th>Order #</th>
              <th>Date</th>
              <th>Branch</th>
              <th>Status</th>
              <th>Total</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {orders.map((o) => (
              <tr key={o.id}>
                <td>{o.id}</td>
                <td>{new Date(o.orderDate).toLocaleDateString()}</td>
                <td>{o.branchName}</td>
                <td>{o.status}</td>
                <td>{o.totalAmount}</td>
                <td>
                  <Link to={`/orders/${o.id}`} className="btn btn-primary btn-sm">View</Link>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

export default Orders;