import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { getMyOrderById } from "../services/orderService";
import StatusBadge from "../components/StatusBadge";

// the steps of an order, in order
const steps = ["Pending", "Preparing", "Ready", "Completed"];

// the last 6 characters of the long id, shown as the order number
const shortId = (id) => String(id).slice(-6).toUpperCase();

function OrderDetails() {
  const { id } = useParams(); // the id in /orders/:id
  const [order, setOrder] = useState(null);
  const [error, setError] = useState("");

  // Run when the page opens (and again if the id changes)
  useEffect(() => {
    getMyOrderById(id)
      .then((data) => setOrder(data))
      .catch((err) => setError(err.message));
  }, [id]);

  if (error) {
    return (
      <div className="tw:mx-auto tw:max-w-4xl tw:px-4 tw:py-10">
        <div className="alert alert-danger">{error}</div>
      </div>
    );
  }
  if (order === null) {
    return (
      <div className="tw:mx-auto tw:max-w-4xl tw:px-4 tw:py-10 tw:text-slate-500">Loading...</div>
    );
  }

  // how far along is the order? (-1 means the status is not in our list)
  const stepIndex = steps.indexOf(order.status);
  const percent = stepIndex === -1 ? 0 : ((stepIndex + 1) / steps.length) * 100;

  return (
    <div className="tw:min-h-[80vh] tw:bg-[var(--rms-surface)] tw:px-4 tw:py-10">
      <div className="tw:mx-auto tw:max-w-4xl">

        {/* header */}
        <div className="tw:mb-6 tw:flex tw:flex-wrap tw:items-center tw:justify-between tw:gap-3">
          <div>
            <h2 className="tw:mb-1 tw:text-2xl tw:font-bold tw:text-[color:var(--rms-ink)]">
              Order #{shortId(order.id)}
            </h2>
            <p className="tw:mb-0 tw:text-sm tw:text-slate-500">
              {new Date(order.orderDate).toLocaleDateString()} · {order.branchName}
            </p>
          </div>
          <StatusBadge status={order.status} />
        </div>

        {/* progress */}
        <div className="tw:mb-6 tw:rounded-2xl tw:bg-white tw:p-6 tw:shadow-lg">
          <div className="tw:mb-3 tw:h-3 tw:w-full tw:rounded-full tw:bg-slate-200">
            <div
              className="tw:h-3 tw:rounded-full tw:bg-[var(--rms-primary)] tw:transition-all"
              style={{ width: percent + "%" }}
            />
          </div>
          <div className="tw:flex tw:justify-between tw:text-xs">
            {steps.map((s, index) => (
              <span
                key={s}
                className={
                  index <= stepIndex
                    ? "tw:font-semibold tw:text-[color:var(--rms-primary)]"
                    : "tw:text-slate-400"
                }
              >
                {s}
              </span>
            ))}
          </div>
        </div>

        {/* items */}
        <div className="tw:rounded-2xl tw:bg-white tw:p-6 tw:shadow-lg">
          <div className="tw:overflow-x-auto">
            <table className="table align-middle mb-0">
              <thead>
                <tr>
                  <th>Item</th>
                  <th>Quantity</th>
                  <th>Price</th>
                  <th>Subtotal</th>
                  <th>Note</th>
                </tr>
              </thead>
              <tbody>
                {order.items.map((i, index) => (
                  <tr key={index}>
                    <td className="tw:font-medium tw:text-[color:var(--rms-ink)]">{i.menuItemName}</td>
                    <td>{i.quantity}</td>
                    <td>{i.unitPrice}</td>
                    <td className="tw:font-semibold">{i.unitPrice * i.quantity}</td>
                    <td className="tw:text-slate-500">{i.specialInstructions}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="tw:mt-6 tw:flex tw:justify-end tw:text-xl tw:font-bold tw:text-[color:var(--rms-ink)]">
            <span className="tw:mr-3">Total</span>
            <span className="tw:text-[color:var(--rms-primary)]">{order.totalAmount}</span>
          </div>
        </div>

        <Link
          to="/orders"
          className="tw:mt-6 tw:inline-block tw:rounded-lg tw:border tw:border-slate-300 tw:px-4 tw:py-2 tw:text-sm tw:font-semibold tw:text-slate-700 tw:no-underline tw:hover:bg-slate-100"
        >
          Back to My Orders
        </Link>
      </div>
    </div>
  );
}

export default OrderDetails;