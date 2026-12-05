import { useEffect, useState } from "react";
import {
  getMenuItems,
  createMenuItem,
  updateMenuItem,
  deleteMenuItem,
} from "../services/menuItemService";
import { getCategories } from "../services/categoryService";

function MenuItems() {
  const [items, setItems] = useState([]);
  const [categories, setCategories] = useState([]);
  const [error, setError] = useState(null);

  // Form fields
  const [editingId, setEditingId] = useState(null);
  const [name, setName] = useState("");
  const [price, setPrice] = useState("");
  const [description, setDescription] = useState("");
  const [isAvailable, setIsAvailable] = useState(true);
  const [categoryId, setCategoryId] = useState("");

  // Get all items (also the unavailable ones) from the API
  function loadItems() {
    getMenuItems()
      .then((data) => setItems(data))
      .catch((err) => setError(err.message));
  }

  // Run once when the page opens: items and categories (for the dropdown)
  useEffect(() => {
    loadItems();
    getCategories()
      .then((data) => setCategories(data))
      .catch((err) => setError(err.message));
  }, []);

  // Empty the form
  function clearForm() {
    setEditingId(null);
    setName("");
    setPrice("");
    setDescription("");
    setIsAvailable(true);
    setCategoryId("");
  }

  // Save = create a new item, or update the one being edited
  async function handleSubmit(e) {
    e.preventDefault();
    setError(null);
    const item = {
      name,
      price: Number(price),
      description,
      isAvailable,
      categoryId, // a Guid text, so no Number() here
    };
    try {
      if (editingId === null) {
        await createMenuItem(item);
      } else {
        await updateMenuItem({ id: editingId, ...item });
      }
      clearForm();
      loadItems();
    } catch (err) {
      setError(err.message);
    }
  }

  // Edit = put the item values in the form
  function handleEdit(i) {
    setEditingId(i.id);
    setName(i.name);
    setPrice(String(i.price));
    setDescription(i.description || "");
    setIsAvailable(i.isAvailable);
    setCategoryId(i.categoryId);
  }

  // Delete one item (the API refuses if it is in past orders)
  async function handleDelete(id) {
    if (!window.confirm("Are you sure you want to delete this item?")) return;
    setError(null);
    try {
      await deleteMenuItem(id);
    } catch (err) {
      setError(err.message);
    }
    loadItems();
  }

  // Show the category NAME, not its id
  function categoryName(id) {
    const found = categories.find((c) => c.id === id);
    return found ? found.name : "";
  }

  return (
    <div className="container py-4">
      <h1>Menu Items</h1>
      {error && <div className="alert alert-danger">{error}</div>}

      <form onSubmit={handleSubmit} className="row g-2 mb-4">
        <div className="col-md-3">
          <input
            className="form-control"
            placeholder="Name"
            value={name}
            onChange={(e) => setName(e.target.value)}
            required
          />
        </div>
        <div className="col-md-2">
          <input
            type="number"
            min="0"
            className="form-control"
            placeholder="Price"
            value={price}
            onChange={(e) => setPrice(e.target.value)}
            required
          />
        </div>
        <div className="col-md-3">
          <select
            className="form-select"
            value={categoryId}
            onChange={(e) => setCategoryId(e.target.value)}
            required
          >
            <option value="">-- Select category --</option>
            {categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </div>
        <div className="col-md-4">
          <input
            className="form-control"
            placeholder="Description"
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>
        <div className="col-md-3 d-flex align-items-center">
          <input
            type="checkbox"
            className="form-check-input me-2"
            id="isAvailable"
            checked={isAvailable}
            onChange={(e) => setIsAvailable(e.target.checked)}
          />
          <label htmlFor="isAvailable">Available</label>
        </div>
        <div className="col-md-4">
          <button type="submit" className="btn btn-primary me-2">
            {editingId === null ? "New Item" : "Save"}
          </button>
          {editingId !== null && (
            <button type="button" className="btn btn-secondary" onClick={clearForm}>
              Cancel
            </button>
          )}
        </div>
      </form>

      <table className="table">
        <thead>
          <tr>
            <th>Name</th>
            <th>Price</th>
            <th>Category</th>
            <th>Description</th>
            <th>Available</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {items.map((i) => (
            <tr key={i.id}>
              <td>{i.name}</td>
              <td>{i.price}</td>
              <td>{categoryName(i.categoryId)}</td>
              <td>{i.description}</td>
              <td>{i.isAvailable ? "Yes" : "No"}</td>
              <td>
                <button
                  className="btn btn-success btn-sm me-1"
                  onClick={() => handleEdit(i)}
                >
                  Edit
                </button>
                <button
                  className="btn btn-danger btn-sm"
                  onClick={() => handleDelete(i.id)}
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

export default MenuItems;