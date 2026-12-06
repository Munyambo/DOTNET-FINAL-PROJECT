import { useEffect, useState } from "react";
import { getMyProfile, updateMyProfile } from "../services/profileService";

function Profile() {
  const [form, setForm] = useState({
    fullName: "",
    email: "",
    phone: "",
    address: "",
  });
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  // Run once when the page opens: load my profile
  useEffect(() => {
    getMyProfile()
.then((data) =>
  setForm({
    fullName: data.fullName ?? "",
    email: data.email ?? "",
    phone: data.phone ?? "",
    address: data.address ?? "",
  })
) .catch((err) => setError(err.message));
    
  }, []);

  // one function updates whichever field the user is typing in
  const handleChange = (e) => {
    setForm({ ...form, [e.target.name]: e.target.value });
  };

    const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    setMessage("");

    try {
      await updateMyProfile({
        fullName: form.fullName,
        phone: form.phone,
        address: form.address,
      });
      localStorage.setItem("name", form.fullName); // keeps the Navbar name up to date
      setMessage("Profile updated successfully");
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div className="container py-4" style={{ maxWidth: "400px" }}>
      <h2>My Profile</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <form onSubmit={handleSubmit}>
        <div className="mb-3">
          <label className="form-label">Full Name</label>
          <input name="fullName" className="form-control" value={form.fullName} onChange={handleChange} required />
        </div>
        <div className="mb-3">
          <label className="form-label">Email</label>
          <input name="email" className="form-control" value={form.email} disabled />
        </div>
        <div className="mb-3">
          <label className="form-label">Phone</label>
          <input name="phone" className="form-control" value={form.phone} onChange={handleChange} />
        </div>
        <div className="mb-3">
          <label className="form-label">Address</label>
          <input name="address" className="form-control" value={form.address} onChange={handleChange} />
        </div>
        <button type="submit" className="btn btn-primary">Save</button>
      </form>
    </div>
  );
}

export default Profile;