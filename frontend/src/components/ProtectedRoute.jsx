import { Navigate } from "react-router-dom";
import { endSession, isLoggedIn } from "../services/session";

// Shows the page only to a logged in user with one of the allowed roles.
// Leave "roles" out to allow any logged in user.
// This only controls what is shown: the API checks every request itself.
function ProtectedRoute({ roles, children }) {
  if (!isLoggedIn()) {
    endSession(); // so the Navbar does not keep showing an expired login
    return <Navigate to="/login" replace />;
  }

  if (roles && !roles.includes(localStorage.getItem("role"))) {
    return <Navigate to="/" replace />;
  }

  return children;
}

export default ProtectedRoute;
