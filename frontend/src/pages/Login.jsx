import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { login } from "../services/authService";

function Login() {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [needCode, setNeedCode] = useState(false); 
  const [error, setError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault(); 
    setError("");

    try {
      const data = await login(email, password, needCode ? code : null);

      // MFA is on for this user: ask for the 6-digit code
      if (data.mfaRequired) {
        setNeedCode(true);
        return;
      }

      // save who is logged in
      localStorage.setItem("token", data.token);
      localStorage.setItem("role", data.role);
      localStorage.setItem("name", data.name);
      localStorage.setItem("userId", data.userId);

      // send the user to the right page
      if (data.role === "Customer") {
        navigate("/menu");
      } else {
        navigate("/");
      }
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div className="container py-4" style={{ maxWidth: "400px" }}>
      <h2>Login</h2>
      {error && <div className="alert alert-danger">{error}</div>}

      <form onSubmit={handleSubmit}>
        {!needCode ? (
          <>
            <div className="mb-3">
              <label className="form-label">Email</label>
              <input
                type="email"
                className="form-control"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>
            <div className="mb-3">
              <label className="form-label">Password</label>
              <input
                type="password"
                className="form-control"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
              />
            </div>
          </>
        ) : (
          <div className="mb-3">
            <label className="form-label">6-digit code from your authenticator app</label>
            <input
              className="form-control"
              value={code}
              maxLength={6}
              inputMode="numeric"
              onChange={(e) => setCode(e.target.value)}
              required
              autoFocus
            />
          </div>
        )}
        <button type="submit" className="btn btn-primary">
          {needCode ? "Verify" : "Login"}
        </button>
      </form>
    </div>
  );
}

export default Login;