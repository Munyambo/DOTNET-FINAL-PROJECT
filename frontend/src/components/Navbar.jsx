import { useState } from "react";
import { Link, NavLink, useNavigate, useLocation } from "react-router-dom";

function Navbar() {
  const navigate = useNavigate();
  useLocation(); // re-reads localStorage on every page change
  const [open, setOpen] = useState(false); // phone menu open or closed

  const token = localStorage.getItem("token");
  const role = localStorage.getItem("role");
  const name = localStorage.getItem("name");

  const close = () => setOpen(false);

  const handleLogout = () => {
    localStorage.clear();
    close();
    navigate("/login");
  };

  // one place that decides how every link looks (active link = orange)
  const linkClass = ({ isActive }) =>
    "tw:block tw:rounded-md tw:px-3 tw:py-2 tw:text-sm tw:font-medium tw:no-underline tw:transition-colors " +
    (isActive
      ? "tw:bg-[var(--rms-primary)] tw:text-white"
      : "tw:text-slate-300 tw:hover:bg-slate-700 tw:hover:text-white");

  return (
    <nav className="tw:bg-[var(--rms-ink)] tw:shadow-md">
      <div className="tw:mx-auto tw:flex tw:max-w-6xl tw:flex-wrap tw:items-center tw:justify-between tw:px-4 tw:py-3">
        {/* brand */}
        <Link to="/" onClick={close} className="tw:text-xl tw:font-bold tw:text-white tw:no-underline">
          <span className="tw:text-[var(--rms-primary)]">RMS</span> Restaurant
        </Link>

        {/* menu button: phones only */}
        <button
          onClick={() => setOpen(!open)}
          aria-label="Toggle menu"
          className="tw:cursor-pointer tw:rounded-md tw:border-0 tw:bg-slate-700 tw:px-3 tw:py-1 tw:text-white tw:md:hidden"
        >
          ☰
        </button>

        {/* links */}
        <div
          className={
            (open ? "tw:flex" : "tw:hidden") +
            " tw:w-full tw:flex-col tw:gap-1 tw:pt-3 tw:md:flex tw:md:w-auto tw:md:flex-row tw:md:items-center tw:md:pt-0"
          }
        >
          <NavLink to="/" end onClick={close} className={linkClass}>Home</NavLink>

          {!token && (
            <>
              <NavLink to="/login" onClick={close} className={linkClass}>Login</NavLink>
              <NavLink to="/register" onClick={close} className={linkClass}>Register</NavLink>
            </>
          )}

          {/* only registered customers see this */}
          {role === "Customer" && (
            <>
              <NavLink to="/menu" onClick={close} className={linkClass}>Menu</NavLink>
              <NavLink to="/orders" onClick={close} className={linkClass}>Orders</NavLink>
              <NavLink to="/cart" onClick={close} className={linkClass}>Cart</NavLink>
              <NavLink to="/profile" onClick={close} className={linkClass}>Profile</NavLink>
            </>
          )}

          {role === "Admin" && (
            <>
              <NavLink to="/admin/branches" onClick={close} className={linkClass}>Branches</NavLink>
            </>
          )}

          {token && (
            <div className="tw:mt-2 tw:flex tw:items-center tw:gap-2 tw:md:ml-4 tw:md:mt-0">
              <span className="tw:text-sm tw:text-slate-300">{name}</span>
              <Link
                to="/security"
                onClick={close}
                className="tw:rounded-md tw:bg-slate-700 tw:px-3 tw:py-2 tw:text-sm tw:text-white tw:no-underline tw:hover:bg-slate-600"
              >
                Security
              </Link>
              <button
                onClick={handleLogout}
                className="tw:cursor-pointer tw:rounded-md tw:border-0 tw:bg-[var(--rms-primary)] tw:px-3 tw:py-2 tw:text-sm tw:font-medium tw:text-white tw:hover:bg-[var(--rms-primary-dark)]"
              >
                Logout
              </button>
            </div>
          )}
        </div>
      </div>
    </nav>
  );
}

export default Navbar;