import { useEffect, useState } from "react";
import { getDashboard } from "../services/reportService";

function Dashboard() {
  const [data, setData] = useState(null);
  const [error, setError] = useState(null);

  // Get the three numbers from the API when the page opens
  useEffect(() => {
    getDashboard()
      .then((d) => setData(d))
      .catch((err) => setError(err.message));
  }, []);

  return (
    <div className="container py-4">
      <h1>Dashboard</h1>
      {error && <div className="alert alert-danger">{error}</div>}

      <div className="row g-3 mt-2">
        <div className="col-md-4">
          <div className="card text-center">
            <div className="card-body">
              <h6 className="text-muted">Total orders</h6>
              <h2>{data ? data.totalOrders : "-"}</h2>
            </div>
          </div>
        </div>

        <div className="col-md-4">
          <div className="card text-center">
            <div className="card-body">
              <h6 className="text-muted">Pending orders</h6>
              <h2>{data ? data.pendingOrders : "-"}</h2>
            </div>
          </div>
        </div>

        <div className="col-md-4">
          <div className="card text-center">
            <div className="card-body">
              <h6 className="text-muted">Total sales (completed orders)</h6>
              <h2>{data ? data.totalSales : "-"}</h2>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

export default Dashboard;