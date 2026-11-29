import { useState } from "react";

// FAKE DATA for now.
// TODO: later load the numbers with getDashboard() from reportService
const fakeDashboard = {
  totalOrders: 24,
  pendingOrders: 5,
  totalSales: 185000,
};

function Dashboard() {
  const [data] = useState(fakeDashboard);

  return (
    <div className="container py-4">
      <h1>Dashboard</h1>

      <div className="row g-3 mt-2">
        <div className="col-md-4">
          <div className="card text-center">
            <div className="card-body">
              <h6 className="text-muted">Total orders</h6>
              <h2>{data.totalOrders}</h2>
            </div>
          </div>
        </div>

        <div className="col-md-4">
          <div className="card text-center">
            <div className="card-body">
              <h6 className="text-muted">Pending orders</h6>
              <h2>{data.pendingOrders}</h2>
            </div>
          </div>
        </div>

        <div className="col-md-4">
          <div className="card text-center">
            <div className="card-body">
              <h6 className="text-muted">Total sales</h6>
              <h2>{data.totalSales}</h2>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

export default Dashboard;