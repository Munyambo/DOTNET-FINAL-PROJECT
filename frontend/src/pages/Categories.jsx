import { useState } from "react";

// FAKE DATA for now.
// TODO: when Mushi's API is ready, delete this and use categoryService (getCategories, createCategory, updateCategory, deleteCategory)
const fakeCategories = [
  { id: 1, name: "Drinks" },
  { id: 2, name: "Main Dishes" },
  { id: 3, name: "Desserts" },
];

function Categories() {
  const [categories, setCategories] = useState(fakeCategories);
  const [nextId, setNextId] = useState(4);
  const [error, setError] = useState(null);
  const [name, setName] = useState("");
  const [editingId, setEditingId] = useState(null);

  // Save = create a new category, or update the one being edited
  function handleSubmit(e) {
    e.preventDefault();
    setError(null);
    if (editingId === null) {
      // TODO: later call createCategory({ name }) then reload the list
      setCategories([...categories, { id: nextId, name }]);
      setNextId(nextId + 1);
    } else {
      // TODO: later call updateCategory({ id: editingId, name }) then reload the list
      setCategories(
        categories.map((c) => (c.id === editingId ? { ...c, name } : c))
      );
    }
    setName("");
    setEditingId(null);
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

  // Delete one category
  function handleDelete(id) {
    if (!window.confirm("Are you sure you want to delete this category?")) return;
    // TODO: later call deleteCategory(id) then reload the list
    setCategories(categories.filter((c) => c.id !== id));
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