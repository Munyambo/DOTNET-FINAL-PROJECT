import { useState } from "react";
import { Link, NavLink, useNavigate, useLocation } from "react-router-dom";

// the admin's management pages, grouped under "Manage" so the navbar stays on one line
const MANAGE_LINKS = [
  { to: "/admin/branches", label: "Branches" },
  { to: "/admin/staff", label: "Staff" },
  { to: "/admin/customers", label: "Customers" },
  { to: "/admin/categories", label: "Categories" },
  { to: "/admin/menu-items", label: "Menu Items" },
  { to: "/admin/stock", label: "Stock" },
];

function Navbar() {
  const navigate = useNavigate();
  const location = useLocation(); // re-reads localStorage on every page change
  const [open, setOpen] = useState(false); // phone menu open or closed
  const [manageOpen, setManageOpen] = useState(false); // admin "Manage" list open or closed

  const token = localStorage.getItem("token");
  const role = localStorage.getItem("role");
  const name = localStorage.getItem("name");

  const close = () => {
    setOpen(false);
    setManageOpen(false);
  };

  const handleLogout = () => {
    localStorage.clear();
    close();
    navigate("/login");
  };

  // one place that decides how every link looks (active link = orange)
  const linkClass = ({ isActive }) =>
    "tw:block tw:whitespace-nowrap tw:rounded-md tw:px-3 tw:py-2 tw:text-sm tw:font-medium tw:no-underline tw:transition-colors " +
    (isActive
      ? "tw:bg-[var(--rms-primary)] tw:text-white"
      : "tw:text-slate-300 tw:hover:bg-slate-700 tw:hover:text-white");

  // "Manage" is orange when one of its pages is open
  const manageActive = MANAGE_LINKS.some((l) => location.pathname.startsWith(l.to));

  return (
    <nav className="tw:relative tw:z-40 tw:bg-[var(--rms-ink)] tw:shadow-md">
      <div className="tw:mx-auto tw:flex tw:max-w-7xl tw:flex-wrap tw:items-center tw:justify-between tw:px-4 tw:py-3 tw:xl:flex-nowrap">
        {/* brand */}
        <Link to="/" onClick={close} className="tw:whitespace-nowrap tw:text-xl tw:font-bold tw:text-white tw:no-underline">
          <span className="tw:text-[var(--rms-primary)]">RMS</span> Restaurant
        </Link>

        {/* menu button: phones and small screens only */}
        <button
          onClick={() => setOpen(!open)}
          aria-label="Toggle menu"
          className="tw:cursor-pointer tw:rounded-md tw:border-0 tw:bg-slate-700 tw:px-3 tw:py-1 tw:text-white tw:xl:hidden"
        >
          ☰
        </button>

        {/* links */}
        <div
          className={
            (open ? "tw:flex" : "tw:hidden") +
            " tw:w-full tw:flex-col tw:gap-1 tw:pt-3 tw:xl:flex tw:xl:w-auto tw:xl:flex-row tw:xl:items-center tw:xl:pt-0"
          }
        >
          <NavLink to="/" end onClick={close} className={linkClass}>Home</NavLink>

          {/* visitors and customers order from the menu */}
          {(!token || role === "Customer") && (
            <NavLink to="/menu" onClick={close} className={linkClass}>Menu</NavLink>
          )}

          {!token && (
            <>
              <NavLink to="/login" onClick={close} className={linkClass}>Login</NavLink>
              <NavLink to="/register" onClick={close} className={linkClass}>Register</NavLink>
            </>
          )}

          {/* only registered customers see this */}
          {role === "Customer" && (
            <>
              <NavLink to="/orders" onClick={close} className={linkClass}>Orders</NavLink>
              <NavLink to="/cart" onClick={close} className={linkClass}>Cart</NavLink>
              <NavLink to="/profile" onClick={close} className={linkClass}>Profile</NavLink>
            </>
          )}

          {/* the admin: daily pages on the bar, management pages under "Manage" */}
          {role === "Admin" && (
            <>
              <NavLink to="/admin/dashboard" onClick={close} className={linkClass}>Dashboard</NavLink>
              <NavLink to="/staff/orders" onClick={close} className={linkClass}>Orders</NavLink>
              <NavLink to="/admin/reports" onClick={close} className={linkClass}>Reports</NavLink>

              <div className="tw:relative">
                <button
                  onClick={() => setManageOpen(!manageOpen)}
                  aria-expanded={manageOpen}
                  className={
                    linkClass({ isActive: manageActive }) +
                    " tw:w-full tw:cursor-pointer tw:border-0 tw:bg-transparent tw:text-left"
                  }
                >
                  Manage ▾
                </button>

                {manageOpen && (
                  <div className="tw:flex tw:flex-col tw:gap-1 tw:pl-4 tw:xl:absolute tw:xl:right-0 tw:xl:top-full tw:xl:mt-2 tw:xl:w-48 tw:xl:rounded-md tw:xl:bg-[var(--rms-ink)] tw:xl:p-2 tw:xl:shadow-lg">
                    {MANAGE_LINKS.map((l) => (
                      <NavLink key={l.to} to={l.to} onClick={close} className={linkClass}>
                        {l.label}
                      </NavLink>
                    ))}
                  </div>
                )}
              </div>
            </>
          )}

          {/* the staff sees only the orders of their branch */}
          {role === "Staff" && (
            <NavLink to="/staff/orders" onClick={close} className={linkClass}>Orders</NavLink>
          )}

          {token && (
            <div className="tw:mt-2 tw:flex tw:items-center tw:gap-2 tw:xl:ml-4 tw:xl:mt-0">
              <span className="tw:max-w-[180px] tw:truncate tw:text-sm tw:text-slate-300" title={name ?? ""}>
                {name}
              </span>
              <Link
                to="/security"
                onClick={close}
                className="tw:whitespace-nowrap tw:rounded-md tw:bg-slate-700 tw:px-3 tw:py-2 tw:text-sm tw:text-white tw:no-underline tw:hover:bg-slate-600"
              >
                Security
              </Link>
              <button
                onClick={handleLogout}
                className="tw:cursor-pointer tw:whitespace-nowrap tw:rounded-md tw:border-0 tw:bg-[var(--rms-primary)] tw:px-3 tw:py-2 tw:text-sm tw:font-medium tw:text-white tw:hover:bg-[var(--rms-primary-dark)]"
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
