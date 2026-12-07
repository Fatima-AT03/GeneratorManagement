import { Navigate, useLocation } from "react-router-dom";

function ProtectedRoute({ children, allowedRoles }) {
  const location = useLocation();
  const signedIn = localStorage.getItem("signedIn") === "true";
  const role = localStorage.getItem("role");

  if (!signedIn) {
    return <Navigate to="/login" replace />;
  }

  if (
    localStorage.getItem("mustChangePassword") === "true" &&
    location.pathname !== "/settings"
  ) {
    return <Navigate to="/settings" replace />;
  }

  if (allowedRoles && !allowedRoles.includes(role)) {
    return <Navigate to="/dashboard" replace />;
  }

  return children;
}

export default ProtectedRoute;
