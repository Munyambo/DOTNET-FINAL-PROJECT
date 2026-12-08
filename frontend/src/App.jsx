import { Routes, Route, Navigate } from "react-router-dom";
import MfaSetup from "./pages/MfaSetup";
import Navbar from "./components/Navbar";
import ProtectedRoute from "./components/ProtectedRoute";
import Home from "./pages/Home";
import Login from "./pages/Login";
import Register from "./pages/Register";
import Menu from "./pages/Menu";
import Orders from "./pages/Orders";
import Cart from "./pages/Cart";
import Profile from "./pages/Profile";
import Branches from "./pages/Branches";
import Checkout from "./pages/Checkout";
import OrderDetails from "./pages/OrderDetails";
import Staff from "./pages/Staff";
import Customers from "./pages/Customers";
import Categories from "./pages/Categories";
import MenuItems from "./pages/MenuItems";
import StaffOrders from "./pages/StaffOrders";
import Dashboard from "./pages/Dashboard";
import Reports from "./pages/Reports";
import Stock from "./pages/Stock";
// who may open which pages (the same rules as the API)
const CUSTOMER = ["Customer"];
const ADMIN = ["Admin"];
const STAFF = ["Admin", "Staff"];

function App() {
  return (
    <div>
      <Navbar />
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />

        {/* customers */}
        <Route path="/orders" element={<ProtectedRoute roles={CUSTOMER}><Orders /></ProtectedRoute>} />
        <Route path="/orders/:id" element={<ProtectedRoute roles={CUSTOMER}><OrderDetails /></ProtectedRoute>} />
        <Route path="/cart" element={<ProtectedRoute roles={CUSTOMER}><Cart /></ProtectedRoute>} />
        <Route path="/checkout" element={<ProtectedRoute roles={CUSTOMER}><Checkout /></ProtectedRoute>} />
        <Route path="/profile" element={<ProtectedRoute roles={CUSTOMER}><Profile /></ProtectedRoute>} />

        {/* admin */}
        <Route path="/admin/branches" element={<ProtectedRoute roles={ADMIN}><Branches /></ProtectedRoute>} />
        <Route path="/admin/staff" element={<ProtectedRoute roles={ADMIN}><Staff /></ProtectedRoute>} />
        <Route path="/admin/customers" element={<ProtectedRoute roles={ADMIN}><Customers /></ProtectedRoute>} />
        <Route path="/admin/categories" element={<ProtectedRoute roles={ADMIN}><Categories /></ProtectedRoute>} />
        <Route path="/admin/menu-items" element={<ProtectedRoute roles={ADMIN}><MenuItems /></ProtectedRoute>} />
        <Route path="/admin/dashboard" element={<ProtectedRoute roles={ADMIN}><Dashboard /></ProtectedRoute>} />
        <Route path="/admin/reports" element={<ProtectedRoute roles={ADMIN}><Reports /></ProtectedRoute>} />
        <Route path="/admin/stock" element={<ProtectedRoute roles={ADMIN}><Stock /></ProtectedRoute>} />

        {/* staff and admin */}
        <Route path="/staff/orders" element={<ProtectedRoute roles={STAFF}><StaffOrders /></ProtectedRoute>} />

        {/* any logged in user */}
        <Route path="/security" element={<ProtectedRoute><MfaSetup /></ProtectedRoute>} />
        <Route path="/menu" element={<ProtectedRoute><Menu /></ProtectedRoute>} />

        {/* unknown address: Login for visitors, Home for logged in users */}
        <Route path="*" element={<ProtectedRoute><Navigate to="/" replace /></ProtectedRoute>} />
      </Routes>
    </div>
  );
}
export default App;