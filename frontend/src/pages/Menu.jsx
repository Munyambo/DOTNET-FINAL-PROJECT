import { useEffect, useState } from "react";
import { getAvailableMenuItems } from "../services/menuItemService";
import { addToCart } from "../services/cartService";

// true = use the fake list below, false = use the real API
const USE_FAKE_DATA = false;

function Menu() {
  const [items, setItems] = useState([]);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  // Run once when the page opens
  useEffect(() => {
    if (USE_FAKE_DATA) {
      setItems(fakeItems);
    } else {
      getAvailableMenuItems()
        .then((data) => setItems(data))
        .catch((err) => setError(err.message));
    }
  }, []);

  // List of category names without repeats
  const categories = [...new Set(items.map((i) => i.category.name))];
  const handleAdd = (item) => {
    addToCart(item);
    setMessage(item.name + " added to cart");
  };

  return (
    <div className="container py-4">
      <h2>Menu</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {categories.map((category) => (
        <div key={category} className="mb-4">
          <h4>{category}</h4>
          <div className="row">
            {items
                .filter((item) => item.category.name === category)
              .map((item) => (
                <div key={item.id} className="col-md-4 mb-3">
                  <div className="card h-100">
                    <div className="card-body">
                      <h5 className="card-title">{item.name}</h5>
                      <p className="card-text">{item.description}</p>
                      <p className="fw-bold">{item.price}</p>
                      <button className="btn btn-primary" onClick={() => handleAdd(item)}>
                        Add to cart
                      </button>
                    </div>
                  </div>
                </div>
              ))}
          </div>
        </div>
      ))}
    </div>
  );
}

export default Menu;