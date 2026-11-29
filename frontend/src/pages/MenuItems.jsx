import { useState } from "react";

// FAKE DATA for now.
// TODO: later load the categories with getCategories() from categoryService
const fakeCategories = [
  { id: 1, name: "Drinks" },
  { id: 2, name: "Main Dishes" },
  { id: 3, name: "Desserts" },
];

// TODO: later load the items with getMenuItems() from menuItemService
const fakeItems = [
  { id: 1, name: "Orange Juice", price: 2000, description: "Fresh juice", isAvailable: true, categoryId: 1 },
  { id: 2, name: "Grilled Chicken", price: 8500, description: "With chips", isAvailable: true, categoryId: 2 },
  { id: 3, name: "Ice Cream", price: 3000, description: "Vanilla", isAvailable: false, categoryId: 3 },
];

function MenuItems() {
  const [items, setItems] = useState(fakeItems);
  const [categories] = useState(fakeCategories);
  const [nextId, setNextId] = useState(4);
  const [error, setError] = useState(null);

  // Form fields
  const [editingId, setEditingId] = useState(null);
  const [name, setName] = useState("");
  const [price, setPrice] = useState("");
  const [description, setDescription] = useState("");
  const [isAvailable, setIsAvailable] = useState(true);
  const [categoryId, setCategoryId] = useState("");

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
  function handleSubmit(e) {
    e.preventDefault();
    setError(null);
    const item = {
      name,
      price: Number(price),
      description,
      isAvailable,
      categoryId: Number(categoryId),
    };
    if (editingId === null) {
      // TODO: later call createMenuItem(item) then reload the list
      setItems([...items, { id: nextId, ...item }]);
      setNextId(nextId + 1);
    } else {
      // TODO: later call updateMenuItem({ id: editingId, ...item }) then reload the list
      setItems(items.map((i) => (i.id === editingId ? { id: editingId, ...item } : i)));
    }
    clearForm();
  }

  // Edit = put the item values in the form
  function handleEdit(i) {
    setEditingId(i.id);
    setName(i.name);
    setPrice(String(i.price));
    setDescription(i.description || "");
    setIsAvailable(i.isAvailable);
    setCategoryId(String(i.categoryId));
  }

  // Delete one item
  function handleDelete(id) {
    if (!window.confirm("Are you sure you want to delete this item?")) return;
    // TODO: later call deleteMenuItem(id) then reload the list
    setItems(items.filter((i) => i.id !== id));
  }

  // Show the category NAME, not its number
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