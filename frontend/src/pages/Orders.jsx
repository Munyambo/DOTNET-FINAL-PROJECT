import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getMyOrders } from "../services/orderService";
import StatusBadge from "../components/StatusBadge";

// the last 6 characters of the long id, shown as the order number
const shortId = (id) => String(id).slice(-6).toUpperCase();

function Orders() {
  const [orders, setOrders] = useState([]);
  const [error, setError] = useState("");

  // Run once when the page opens
  useEffect(() => {
    getMyOrders()
      .then((data) => setOrders(data))
      .catch((err) => setError(err.message));
  }, []);

  return (
    <div className="tw:min-h-[80vh] tw:bg-[var(--rms-surface)] tw:px-4 tw:py-10">
      <div className="tw:mx-auto tw:max-w-5xl">
        <h2 className="rms-title">My Orders</h2>

        {error && <div className="alert alert-danger">{error}</div>}

        {orders.length === 0 ? (
          <div className="tw:rounded-2xl tw:bg-white tw:p-8 tw:text-center tw:shadow-lg">
            <p className="tw:mb-6 tw:text-slate-500">You have no orders yet.</p>
            <Link to="/menu" className="rms-btn">Go to Menu</Link>
          </div>
        ) : (
          <div className="tw:overflow-x-auto tw:rounded-2xl tw:bg-white tw:p-6 tw:shadow-lg">
            <table className="table align-middle mb-0">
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
                    <td className="tw:font-semibold tw:text-[color:var(--rms-ink)]">#{shortId(o.id)}</td>
                    <td>{new Date(o.orderDate).toLocaleDateString()}</td>
                    <td>{o.branchName}</td>
                    <td><StatusBadge status={o.status} /></td>
                    <td className="tw:font-semibold">{o.totalAmount}</td>
                    <td>
                      <Link
                        to={`/orders/${o.id}`}
                        className="tw:rounded-md tw:bg-[var(--rms-primary)] tw:px-3 tw:py-1 tw:text-sm tw:font-semibold tw:text-white tw:no-underline tw:hover:bg-[var(--rms-primary-dark)]"
                      >
                        View
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

export default Orders;