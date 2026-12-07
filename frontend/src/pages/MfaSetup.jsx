import { useEffect, useState } from "react";
import { Navigate } from "react-router-dom";
import { QRCodeSVG } from "qrcode.react";
import { getMe, setupMfa, enableMfa, disableMfa } from "../services/authService";

function MfaSetup() {
  const [data, setData] = useState(null); // { secret, qrUri }
  const [code, setCode] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [isOn, setIsOn] = useState(null); // null = still checking
  const [password, setPassword] = useState("");

  // Is MFA already on for this user?
  useEffect(() => {
    if (!localStorage.getItem("token")) return;
    getMe()
      .then((me) => setIsOn(me.mfaEnabled))
      .catch((err) => setError(err.message));
  }, []);

  // guests cannot open this page
  if (!localStorage.getItem("token")) {
    return <Navigate to="/login" />;
  }

  // Step A: ask the API for a secret and a QR address
  const handleStart = async () => {
    setError("");
    setMessage("");
    try {
      setData(await setupMfa());
    } catch (err) {
      setError(err.message);
    }
  };

  // Step B: confirm with the 6-digit code from the phone
  const handleEnable = async (e) => {
    e.preventDefault();
    setError("");
    try {
      setMessage(await enableMfa(code));
      setIsOn(true);
      setData(null);
      setCode("");
    } catch (err) {
      setError(err.message);
    }
  };

  // Turn MFA off again
  const handleDisable = async (e) => {
    e.preventDefault();
    setError("");
    setMessage("");
    try {
      setMessage(await disableMfa(password, code));
      setIsOn(false);
      setPassword("");
      setCode("");
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div className="container py-4" style={{ maxWidth: "420px" }}>
      <h2>Two-factor authentication</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {isOn === true && (
        <form onSubmit={handleDisable}>
          <p>
            MFA is <strong>on</strong>. To turn it off, enter your password and a new code from your app.
          </p>
          <input
            type="password"
            className="form-control mb-2"
            placeholder="Password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
          />
          <input
            className="form-control mb-2"
            placeholder="6-digit code"
            value={code}
            maxLength={6}
            inputMode="numeric"
            onChange={(e) => setCode(e.target.value)}
            required
          />
          <button className="btn btn-danger">Turn off MFA</button>
        </form>
      )}

      {isOn === false && !data && (
        <>
          <p>Protect your account with a code from Google or Microsoft Authenticator.</p>
          <button className="btn btn-primary" onClick={handleStart}>
            Set up MFA
          </button>
        </>
      )}

      {isOn === false && data && (
        <>
          <p>1. Scan this QR code with your authenticator app:</p>
          <QRCodeSVG value={data.qrUri} size={200} />
          <p className="mt-2 small">
            Or enter this key: <code>{data.secret}</code>
          </p>

          <form onSubmit={handleEnable}>
            <p>2. Type the 6-digit code from the app:</p>
            <input
              className="form-control mb-2"
              value={code}
              maxLength={6}
              inputMode="numeric"
              onChange={(e) => setCode(e.target.value)}
              required
            />
            <button className="btn btn-success">Turn on MFA</button>
          </form>
        </>
      )}
    </div>
  );
}

export default MfaSetup;