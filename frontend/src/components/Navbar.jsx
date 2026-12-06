import { Link, useNavigate, useLocation } from 'react-router-dom'

function Navbar() {
  const navigate = useNavigate()
  useLocation()

  const token = localStorage.getItem('token');
  const role = localStorage.getItem('role');
  const name = localStorage.getItem('name');

  const handleLogout = () => {
    localStorage.clear();
    navigate('/login');
  };

  return (
  <nav className="navbar navbar-expand navbar-dark bg-dark px-3">

    <Link className="navbar-brand" to="/">RMS</Link>
    <Link className="nav-link text-white" to="/">Home</Link>

    {!token && (
      <>
        <Link className="nav-link text-white" to="/login">Login</Link>
        <Link className="nav-link text-white" to="/register">Register</Link>
      </>
    )}

    {/* only registered customers see this */}
    {role === "Customer" && (
      <>
        <Link className="nav-link text-white" to="/menu">Menu</Link>
        <Link className="nav-link text-white" to="/orders">Orders</Link>
        <Link className="nav-link text-white" to="/cart">Cart</Link>
        <Link className="nav-link text-white" to="/profile">Profile</Link>
      </>
    )}

    {/* the admin sees every management page */}
    {role === "Admin" && (
      <>
        <Link className="nav-link text-white" to="/admin/branches">Branches</Link>
        <Link className="nav-link text-white" to="/admin/staff">Staff</Link>
        <Link className="nav-link text-white" to="/admin/customers">Customers</Link>
        <Link className="nav-link text-white" to="/admin/categories">Categories</Link>
        <Link className="nav-link text-white" to="/admin/menu-items">Menu Items</Link>
        <Link className="nav-link text-white" to="/staff/orders">Orders</Link>
        <Link className="nav-link text-white" to="/admin/dashboard">Dashboard</Link>
        <Link className="nav-link text-white" to="/admin/reports">Reports</Link>
      </>
    )}

    {/* the staff sees only the orders of their branch */}
    {role === "Staff" && (
      <>
        <Link className="nav-link text-white" to="/staff/orders">Orders</Link>
      </>
    )}

    {token && (
      <div className="ms-auto text-white">
        <span className="me-3">{name}</span>
        <Link className="btn btn-sm btn-outline-light me-2" to="/security">Security</Link>
        <button className="btn btn-sm btn-light" onClick={handleLogout}>Logout</button>
      </div>
    )}

  </nav>
);
}


export default Navbar;