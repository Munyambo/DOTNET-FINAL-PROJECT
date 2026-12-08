import { useEffect, useState } from "react";
import { getBranches } from "../services/branchService";
import { getStockForBranch, setStock } from "../services/stockService";

// Admin page: how many portions of each dish a branch can still sell
function Stock() {
  const [branches, setBranches] = useState([]);
  const [branchId, setBranchId] = useState("");
  const [rows, setRows] = useState([]);
  const [error, setError] = useState(null);
  const [message, setMessage] = useState(null);

  // Run once when the page opens: load the branches for the dropdown
  useEffect(() => {
    getBranches()
      .then((data) => setBranches(data))
      .catch((err) => setError(err.message));
  }, []);

  // Load the portions of every dish at the chosen branch
  function loadStock(id) {
    setError(null);
    setMessage(null);
    if (!id) {
      setRows([]);
      return;
    }
    getStockForBranch(id)
      .then((data) => setRows(data))
      .catch((err) => setError(err.message));
  }

  function handleBranchChange(e) {
    setBranchId(e.target.value);
    loadStock(e.target.value);
  }

  // Typing a number only changes the page; "Save" sends it to the API
  function handleQuantityChange(menuItemId, value) {
    setRows(rows.map((r) => (r.menuItemId === menuItemId ? { ...r, quantity: value } : r)));
  }

  async function handleSave(row) {
    setError(null);
    setMessage(null);
    try {
      await setStock({ branchId, menuItemId: row.menuItemId, quantity: Number(row.quantity) });
      setMessage(`${row.menuItemName}: ${row.quantity} portions saved.`);
    } catch (err) {
      setError(err.message);
    }
  }

  function badge(quantity) {
    const q = Number(quantity);
    if (q === 0) return <span className="badge bg-danger">Out of stock</span>;
    if (q < 5) return <span className="badge bg-warning text-dark">Low</span>;
    return <span className="badge bg-success">In stock</span>;
  }

  return (
    <div className="container py-4">
      <h1>Stock</h1>
      <p className="text-muted">How many portions of each dish a branch can still sell. A dish at 0 cannot be ordered at that branch.</p>
      {error && <div className="alert alert-danger">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <select className="form-select mb-4" value={branchId} onChange={handleBranchChange}>
        <option value="">Choose a branch</option>
        {branches.map((b) => (
          <option key={b.id} value={b.id}>{b.name}</option>
        ))}
      </select>

      {branchId && rows.length === 0 && !error && (
        <p className="text-muted">There are no available dishes yet. Add some in Menu Items first.</p>
      )}

      {branchId && rows.length > 0 && (
        <table className="table align-middle">
          <thead>
            <tr>
              <th>Dish</th>
              <th style={{ width: "160px" }}>Portions</th>
              <th>Status</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.menuItemId}>
                <td>{r.menuItemName}</td>
                <td>
                  <input
                    type="number"
                    min="0"
                    className="form-control"
                    value={r.quantity}
                    onChange={(e) => handleQuantityChange(r.menuItemId, e.target.value)}
                  />
                </td>
                <td>{badge(r.quantity)}</td>
                <td>
                  <button className="btn btn-primary btn-sm" onClick={() => handleSave(r)}>
                    Save
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

export default Stock;
