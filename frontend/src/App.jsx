import { Routes, Route } from "react-router-dom";
import MfaSetup from "./pages/MfaSetup";
import Navbar from "./components/Navbar";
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
function App() {
  return (
    <div>
      <Navbar />
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route path="/menu" element={<Menu />} />
        <Route path="/orders" element={<Orders />} />
        <Route path="/cart" element={<Cart />} />
        <Route path="/profile" element={<Profile />} />
        <Route path="/checkout" element={<Checkout />} />
        <Route path="/orders/:id" element={<OrderDetails />} />
        <Route path="/admin/branches" element={<Branches />} />
        <Route path="/admin/staff" element={<Staff />} />
        <Route path="/admin/customers" element={<Customers />} />
        <Route path="/admin/categories" element={<Categories />} />
        <Route path="/admin/menu-items" element={<MenuItems />} />
        <Route path="/admin/dashboard" element={<Dashboard />} />
        <Route path="/admin/reports" element={<Reports />} />
        <Route path="/staff/orders" element={<StaffOrders />} />
        <Route path="/security" element={<MfaSetup />} />
      </Routes>
    </div>
  );
}
export default App;