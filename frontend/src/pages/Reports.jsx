import { useEffect, useState } from "react";
import {
  getSalesPerBranch,
  getTopItems,
  getOrdersByStatus,
} from "../services/reportService";

function Reports() {
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [sales, setSales] = useState([]);
  const [topItems, setTopItems] = useState([]);
  const [statuses, setStatuses] = useState([]);
  const [error, setError] = useState(null);

  // Get the 3 reports for the chosen dates (empty dates = everything)
  function fetchReports(fromDate, toDate) {
    return Promise.all([
      getSalesPerBranch(fromDate, toDate),
      getTopItems(fromDate, toDate),
      getOrdersByStatus(fromDate, toDate),
    ]);
  }

  // Put the 3 results on the page
  function showReports([salesData, topItemsData, statusData]) {
    setSales(salesData);
    setTopItems(topItemsData);
    setStatuses(statusData);
  }

  // Used by the Show and Clear buttons
  function loadReports(fromDate, toDate) {
    setError(null);
    fetchReports(fromDate, toDate)
      .then(showReports)
      .catch((err) => setError(err.message));
  }

  // Run once when the page opens
  useEffect(() => {
    fetchReports("", "")
      .then(showReports)
      .catch((err) => setError(err.message));
  }, []);

  // Show report button
  function handleShow(e) {
    e.preventDefault();
    loadReports(from, to);
  }

  // Clear button
  function handleClear() {
    setFrom("");
    setTo("");
    loadReports("", "");
  }

  return (
    <div className="container py-4">
      <h1>Reports</h1>
      {error && <div className="alert alert-danger">{error}</div>}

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

      <h4 className="mt-4">Sales per branch</h4>
      <table className="table">
        <thead>
          <tr>
            <th>Branch</th>
            <th>Orders</th>
            <th>Sales</th>
          </tr>
        </thead>
        <tbody>
          {sales.map((b) => (
            <tr key={b.branchId}>
              <td>{b.branchName}</td>
              <td>{b.orders}</td>
              <td>{b.sales}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <h4 className="mt-4">Top 5 ordered items</h4>
      <table className="table">
        <thead>
          <tr>
            <th>Item</th>
            <th>Quantity sold</th>
            <th>Revenue</th>
          </tr>
        </thead>
        <tbody>
          {topItems.map((i) => (
            <tr key={i.menuItemId}>
              <td>{i.menuItemName}</td>
              <td>{i.quantitySold}</td>
              <td>{i.revenue}</td>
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
          {statuses.map((s) => (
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