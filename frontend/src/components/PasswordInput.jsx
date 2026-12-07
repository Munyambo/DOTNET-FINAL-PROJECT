import { useState } from "react";

// A password box with a button to show or hide what was typed.
// It takes the same props as a normal input (value, onChange, name, ...).
function PasswordInput(props) {
  const [show, setShow] = useState(false);

  return (
    <div className="input-group">
      <input {...props} type={show ? "text" : "password"} className="form-control" />
      {/* type="button" so clicking it does not submit the form */}
      <button
        type="button"
        className="btn btn-outline-secondary"
        onClick={() => setShow(!show)}
        aria-label={show ? "Hide password" : "Show password"}
      >
        {show ? "Hide" : "Show"}
      </button>
    </div>
  );
}

export default PasswordInput;
