import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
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

  // Leave the code screen and start again
  const handleBack = () => {
    setNeedCode(false);
    setCode("");
    setPassword("");
    setError("");
  };

    return (
    <div className="tw:flex tw:min-h-[80vh] tw:items-center tw:justify-center tw:bg-[var(--rms-surface)] tw:px-4 tw:py-10">
      <div className="rms-form tw:w-full tw:max-w-md tw:rounded-2xl tw:bg-white tw:p-8 tw:shadow-lg">
        <h2 className="tw:mb-1 tw:text-2xl tw:font-bold tw:text-[var(--rms-ink)]">Welcome back</h2>
        <p className="tw:mb-6 tw:text-sm tw:text-slate-500">Login to order your favourite meals.</p>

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
          <button type="submit" className="rms-btn tw:w-full">
            {needCode ? "Verify" : "Login"}
          </button>
          {needCode && (
            <button type="button" className="btn btn-link tw:mt-2 tw:w-full" onClick={handleBack}>
              Back to login
            </button>
          )}
        </form>

        {!needCode && (
          <p className="tw:mb-0 tw:mt-4 tw:text-center tw:text-sm tw:text-slate-500">
            No account yet?{" "}
            <Link
              to="/register"
              className="tw:font-semibold tw:text-[var(--rms-primary)] tw:hover:text-[var(--rms-primary-dark)]"
            >
              Register
            </Link>
          </p>
        )}
      </div>
    </div>
  );
}

export default Login;