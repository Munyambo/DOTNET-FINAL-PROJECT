import { useEffect, useState } from "react";
import {
  getCategories,
  createCategory,
  updateCategory,
  deleteCategory,
} from "../services/categoryService";

function Categories() {
  const [categories, setCategories] = useState([]);
  const [error, setError] = useState(null);
  const [name, setName] = useState("");
  const [editingId, setEditingId] = useState(null);

  // Get all categories from the API
  function loadCategories() {
    getCategories()
      .then((data) => setCategories(data))
      .catch((err) => setError(err.message));
  }

  // Run once when the page opens
  useEffect(() => {
    loadCategories();
  }, []);

  // Save = create a new category, or update the one being edited
  async function handleSubmit(e) {
    e.preventDefault();
    setError(null);
    try {
      if (editingId === null) {
        await createCategory({ name });
      } else {
        await updateCategory({ id: editingId, name });
      }
      setName("");
      setEditingId(null);
      loadCategories();
    } catch (err) {
      setError(err.message);
    }
  }

  // Edit = put the category name in the form
  function handleEdit(c) {
    setEditingId(c.id);
    setName(c.name);
  }

  // Cancel the edit
  function handleCancel() {
    setEditingId(null);
    setName("");
  }

  // Delete one category (the API refuses if it still has menu items)
  async function handleDelete(id) {
    if (!window.confirm("Are you sure you want to delete this category?")) return;
    setError(null);
    try {
      await deleteCategory(id);
    } catch (err) {
      setError(err.message);
    }
    loadCategories();
  }

  return (
    <div className="container py-4">
      <h1>Categories</h1>
      {error && <div className="alert alert-danger">{error}</div>}

      <form onSubmit={handleSubmit} className="row g-2 mb-4">
        <div className="col-md-6">
          <input
            className="form-control"
            placeholder="Category name"
            value={name}
            onChange={(e) => setName(e.target.value)}
            required
          />
        </div>
        <div className="col-md-4">
          <button type="submit" className="btn btn-primary me-2">
            {editingId === null ? "New Category" : "Save"}
          </button>
          {editingId !== null && (
            <button type="button" className="btn btn-secondary" onClick={handleCancel}>
              Cancel
            </button>
          )}
        </div>
      </form>

      <table className="table">
        <thead>
          <tr>
            <th>Name</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {categories.map((c) => (
            <tr key={c.id}>
              <td>{c.name}</td>
              <td>
                <button
                  className="btn btn-success btn-sm me-1"
                  onClick={() => handleEdit(c)}
                >
                  Edit
                </button>
                <button
                  className="btn btn-danger btn-sm"
                  onClick={() => handleDelete(c.id)}
                >
                  Delete
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default Categories;