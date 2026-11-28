import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { getMyOrderById } from "../services/orderService";

// true = use the fake order below, false = use the real API
const USE_FAKE_DATA = true;

const fakeOrder = {
  id: 1,
  orderDate: "2026-11-28T12:30:00",
  branchName: "Kigali Main",
  status: "Preparing",
  specialInstructions: "No onions please",
  totalAmount: 14000,
  items: [
    { menuItemName: "Beef Burger", quantity: 2, price: 6000 },
    { menuItemName: "Fresh Juice", quantity: 1, price: 1500 },
  ],
};

// the steps of an order, in order
const steps = ["Pending", "Preparing", "Ready", "Completed"];

function OrderDetails() {
  const { id } = useParams(); // the number in /orders/:id
  const [order, setOrder] = useState(null);
  const [error, setError] = useState("");

  // Run when the page opens (and again if the id changes)
  useEffect(() => {
    if (USE_FAKE_DATA) {
      setOrder({ ...fakeOrder, id: id });
    } else {
      getMyOrderById(id)
        .then((data) => setOrder(data))
        .catch((err) => setError(err.message));
    }
  }, [id]);

  if (error) {
    return <div className="container py-4"><div className="alert alert-danger">{error}</div></div>;
  }
  if (order === null) {
    return <div className="container py-4">Loading...</div>;
  }

  // how far along is the order? (-1 means the status is not in our list)
  const stepIndex = steps.indexOf(order.status);
  const percent = stepIndex === -1 ? 0 : ((stepIndex + 1) / steps.length) * 100;

  return (
    <div className="container py-4">
      <h2>Order #{order.id}</h2>
      <p>
        {new Date(order.orderDate).toLocaleDateString()} - {order.branchName}
      </p>

      <div className="progress mb-2">
        <div className="progress-bar" style={{ width: percent + "%" }}>
          {order.status}
        </div>
      </div>
      <div className="d-flex justify-content-between mb-4">
        {steps.map((s) => (
          <small key={s}>{s}</small>
        ))}
      </div>

      <table className="table">
        <thead>
          <tr>
            <th>Item</th>
            <th>Quantity</th>
            <th>Price</th>
            <th>Subtotal</th>
          </tr>
        </thead>
        <tbody>
          {order.items.map((i, index) => (
            <tr key={index}>
              <td>{i.menuItemName}</td>
              <td>{i.quantity}</td>
              <td>{i.price}</td>
              <td>{i.price * i.quantity}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <h4>Total: {order.totalAmount}</h4>
      {order.specialInstructions && <p>Instructions: {order.specialInstructions}</p>}

      <Link to="/orders" className="btn btn-secondary">Back to My Orders</Link>
    </div>
  );
}

export default OrderDetails;