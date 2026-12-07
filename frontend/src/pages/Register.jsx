import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import interiorImg from "../assets/restaurant_interior.png";
import { register } from "../services/authService";
import PasswordInput from "../components/PasswordInput";

function Register() {
  const navigate = useNavigate();
  const [form, setForm] = useState({
    fullName: "",
    email: "",
    password: "",
    phone: "",
    address: "",
  });
  const [error, setError] = useState("");

  // one function updates whichever field the user is typing in
  const handleChange = (e) => {
    setForm({ ...form, [e.target.name]: e.target.value });
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");

    try {
      await register(form);
      navigate("/login"); // account created, go and login
    } catch (err) {
      setError(err.message);
    }
  };

   return (
    <div className="tw:flex tw:min-h-[85vh] tw:items-center tw:justify-center tw:bg-[var(--rms-surface)] tw:px-4 tw:py-10">
      <div className="rms-form tw:grid tw:w-full tw:max-w-4xl tw:overflow-hidden tw:rounded-2xl tw:bg-white tw:shadow-lg tw:md:grid-cols-2">

        {/* form side */}
        <div className="tw:p-8">
          <h2 className="tw:mb-1 tw:text-2xl tw:font-bold tw:text-[var(--rms-ink)]">Create your account</h2>
          <p className="tw:mb-6 tw:text-sm tw:text-slate-500">Join RMS to order and track your meals.</p>

          {error && <div className="alert alert-danger">{error}</div>}

          <form onSubmit={handleSubmit}>
            <div className="mb-3">
              <label className="form-label">Full Name</label>
              <input name="fullName" className="form-control" value={form.fullName} onChange={handleChange} required />
            </div>
            <div className="mb-3">
              <label className="form-label">Email</label>
              <input name="email" type="email" className="form-control" value={form.email} onChange={handleChange} required />
            </div>
            <div className="mb-3">
              <label className="form-label">Password</label>
              <PasswordInput name="password" value={form.password} onChange={handleChange} required />
            </div>
            <div className="mb-3">
              <label className="form-label">Phone</label>
              <input name="phone" className="form-control" value={form.phone} onChange={handleChange} />
            </div>
            <div className="mb-3">
              <label className="form-label">Address</label>
              <input name="address" className="form-control" value={form.address} onChange={handleChange} />
            </div>
            <button type="submit" className="rms-btn tw:w-full">Register</button>
          </form>

          <p className="tw:mb-0 tw:mt-4 tw:text-center tw:text-sm tw:text-slate-500">
            Already have an account?{" "}
            <Link
              to="/login"
              className="tw:font-semibold tw:text-[var(--rms-primary)] tw:hover:text-[var(--rms-primary-dark)]"
            >
              Login
            </Link>
          </p>
        </div>

        {/* picture side: fades into the form, hidden on phones */}
        <div className="tw:relative tw:hidden tw:md:block">
          <div
            className="rms-fade-left tw:absolute tw:inset-0 tw:bg-cover tw:bg-center"
            style={{
              backgroundImage: `linear-gradient(to top, rgba(31,41,55,0.75), transparent 55%), url(${interiorImg})`,
            }}
          />
          <div className="tw:absolute tw:inset-x-0 tw:bottom-0 tw:ml-auto tw:max-w-xs tw:p-8 tw:text-right tw:text-white">
            <p className="tw:mb-1 tw:text-lg tw:font-semibold">Good food, one click away.</p>
            <p className="tw:mb-0 tw:text-sm tw:opacity-80">Order from your favourite branch and follow it live.</p>
          </div>
        </div>

      </div>
    </div>
  );
}
export default Register;