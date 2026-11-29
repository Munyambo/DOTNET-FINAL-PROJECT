import { useState } from "react";

// FAKE DATA for now.
// TODO: later load these 3 lists with getReports(from, to) from reportService
const fakeSalesPerBranch = [
  { branchName: "Kigali Main", orders: 18, totalSales: 142000 },
  { branchName: "Musanze Branch", orders: 6, totalSales: 43000 },
];

const fakeTopItems = [
  { name: "Grilled Chicken", quantity: 30 },
  { name: "Orange Juice", quantity: 26 },
  { name: "Ice Cream", quantity: 19 },
  { name: "Coffee", quantity: 15 },
  { name: "Burger", quantity: 11 },
];

const fakeOrdersByStatus = [
  { status: "Pending", count: 5 },
  { status: "Confirmed", count: 4 },
  { status: "Preparing", count: 3 },
  { status: "Ready", count: 2 },
  { status: "Completed", count: 9 },
  { status: "Cancelled", count: 1 },
];

function Reports() {
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [shown, setShown] = useState(""); // the period text shown above the tables

  // Show report button
  function handleShow(e) {
    e.preventDefault();
    // TODO: later send the dates to the API and fill the 3 lists with the answer
    setShown(from || to ? "Period: " + (from || "start") + " to " + (to || "today") : "");
  }

  // Clear button
  function handleClear() {
    setFrom("");
    setTo("");
    setShown("");
  }

  return (
    <div className="container py-4">
      <h1>Reports</h1>

      <form onSubmit={handleShow} className="row g-2 mb-3">
        <div className="col-md-3">
          <label className="form-label">From</label>
          <input
            type="date"
            className="form-control"
            value={from}
            onChange={(e) => setFrom(e.target.value)}
          />
        </div>
        <div className="col-md-3">
          <label className="form-label">To</label>
          <input
            type="date"
            className="form-control"
            value={to}
            onChange={(e) => setTo(e.target.value)}
          />
        </div>
        <div className="col-md-4 d-flex align-items-end">
          <button type="submit" className="btn btn-primary me-2">
            Show report
          </button>
          <button type="button" className="btn btn-secondary" onClick={handleClear}>
            Clear
          </button>
        </div>
      </form>

      {shown && <div className="alert alert-info">{shown}</div>}

      <h4 className="mt-4">Sales per branch</h4>
      <table className="table">
        <thead>
          <tr>
            <th>Branch</th>
            <th>Orders</th>
            <th>Total sales</th>
          </tr>
        </thead>
        <tbody>
          {fakeSalesPerBranch.map((b) => (
            <tr key={b.branchName}>
              <td>{b.branchName}</td>
              <td>{b.orders}</td>
              <td>{b.totalSales}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <h4 className="mt-4">Top 5 ordered items</h4>
      <table className="table">
        <thead>
          <tr>
            <th>Item</th>
            <th>Quantity</th>
          </tr>
        </thead>
        <tbody>
          {fakeTopItems.map((i) => (
            <tr key={i.name}>
              <td>{i.name}</td>
              <td>{i.quantity}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <h4 className="mt-4">Orders by status</h4>
      <table className="table">
        <thead>
          <tr>
            <th>Status</th>
            <th>Orders</th>
          </tr>
        </thead>
        <tbody>
          {fakeOrdersByStatus.map((s) => (
            <tr key={s.status}>
              <td>{s.status}</td>
              <td>{s.count}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default Reports;