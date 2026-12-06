import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getAvailableMenuItems } from "../services/menuItemService";
import {
  addToCart,
  getCart,
  changeQuantity,
  removeFromCart,
  getTotal,
} from "../services/cartService";

function Menu() {
  const [items, setItems] = useState([]);
  const [cart, setCart] = useState(getCart()); // what is in the cart now
  const [error, setError] = useState("");

  // Run once when the page opens
  useEffect(() => {
    getAvailableMenuItems()
      .then((data) => setItems(data))
      .catch((err) => setError(err.message));
  }, []);

  // category name, or "Other" if an item has none
  const categoryOf = (item) => item.category?.name ?? "Other";

  // List of category names without repeats
  const categories = [...new Set(items.map(categoryOf))];

  // total number of items in the cart (for example 2 burgers + 1 pizza = 3)
  const count = cart.reduce((sum, c) => sum + c.quantity, 0);

  const handleAdd = (item) => {
    addToCart(item);
    setCart(getCart()); // refresh the side panel
  };

  return (
    <div className="tw:min-h-[80vh] tw:bg-[var(--rms-surface)]">
      <div className="tw:mx-auto tw:grid tw:max-w-7xl tw:gap-8 tw:px-4 tw:pb-24 tw:pt-10 tw:lg:grid-cols-[1fr_320px] tw:lg:pb-10">

        {/* ---------- menu ---------- */}
        <div>
          <h2 className="rms-title">Our Menu</h2>

          {error && <div className="alert alert-danger">{error}</div>}

          {categories.map((category) => (
            <div key={category} className="tw:mb-10">
              <h3 className="tw:mb-4 tw:border-l-4 tw:border-[color:var(--rms-primary)] tw:pl-3 tw:text-xl tw:font-semibold tw:text-[color:var(--rms-ink)]">
                {category}
              </h3>

              <div className="tw:grid tw:gap-6 tw:sm:grid-cols-2 tw:xl:grid-cols-3">
                {items
                  .filter((item) => categoryOf(item) === category)
                  .map((item) => (
                    <div
                      key={item.id}
                      className="tw:flex tw:flex-col tw:justify-between tw:rounded-xl tw:bg-white tw:p-5 tw:shadow-md tw:transition tw:hover:-translate-y-1 tw:hover:shadow-lg"
                    >
                      <div>
                        <div className="tw:mb-2 tw:flex tw:items-start tw:justify-between tw:gap-3">
                          <h4 className="tw:mb-0 tw:text-lg tw:font-semibold tw:text-[color:var(--rms-ink)]">
                            {item.name}
                          </h4>
                          <span className="tw:rounded-full tw:bg-orange-100 tw:px-3 tw:py-1 tw:text-sm tw:font-bold tw:text-[color:var(--rms-primary-dark)]">
                            {item.price}
                          </span>
                        </div>
                        <p className="tw:mb-4 tw:text-sm tw:text-slate-600">{item.description}</p>
                      </div>

                      <button className="rms-btn" onClick={() => handleAdd(item)}>
                        Add to cart
                      </button>
                    </div>
                  ))}
              </div>
            </div>
          ))}
        </div>

        {/* ---------- cart side panel (desktop) ---------- */}
        <aside className="tw:hidden tw:lg:block">
          <div className="tw:sticky tw:top-4 tw:rounded-2xl tw:bg-white tw:p-5 tw:shadow-lg">
            <h3 className="tw:mb-4 tw:text-lg tw:font-bold tw:text-[color:var(--rms-ink)]">
              Your cart <span className="tw:text-[color:var(--rms-primary)]">({count})</span>
            </h3>

            {cart.length === 0 ? (
              <p className="tw:mb-0 tw:text-sm tw:text-slate-500">
                Your cart is empty. Add something tasty from the menu.
              </p>
            ) : (
              <>
                <ul className="tw:m-0 tw:max-h-80 tw:list-none tw:overflow-y-auto tw:p-0">
                  {cart.map((c) => (
                    <li key={c.id} className="tw:border-b tw:border-slate-100 tw:py-3">
                      <div className="tw:flex tw:justify-between tw:text-sm tw:font-medium tw:text-[color:var(--rms-ink)]">
                        <span>{c.name}</span>
                        <span>{c.price * c.quantity}</span>
                      </div>

                      <div className="tw:mt-2 tw:flex tw:items-center tw:gap-2">
                        <button
                          onClick={() => setCart(changeQuantity(c.id, c.quantity - 1))}
                          className="tw:h-7 tw:w-7 tw:cursor-pointer tw:rounded-full tw:border-0 tw:bg-slate-200 tw:text-sm tw:font-bold tw:hover:bg-slate-300"
                        >
                          -
                        </button>
                        <span className="tw:w-5 tw:text-center tw:text-sm">{c.quantity}</span>
                        <button
                          onClick={() => setCart(changeQuantity(c.id, c.quantity + 1))}
                          className="tw:h-7 tw:w-7 tw:cursor-pointer tw:rounded-full tw:border-0 tw:bg-slate-200 tw:text-sm tw:font-bold tw:hover:bg-slate-300"
                        >
                          +
                        </button>
                        <button
                          onClick={() => setCart(removeFromCart(c.id))}
                          className="tw:ml-auto tw:cursor-pointer tw:border-0 tw:bg-transparent tw:text-xs tw:text-red-600 tw:hover:underline"
                        >
                          Remove
                        </button>
                      </div>
                    </li>
                  ))}
                </ul>

                <div className="tw:mb-4 tw:mt-4 tw:flex tw:justify-between tw:text-lg tw:font-bold tw:text-[color:var(--rms-ink)]">
                  <span>Total</span>
                  <span className="tw:text-[color:var(--rms-primary)]">{getTotal(cart)}</span>
                </div>

                <Link to="/cart" className="rms-btn tw:block tw:text-center">
                  View Cart
                </Link>
              </>
            )}
          </div>
        </aside>
      </div>

      {/* ---------- cart bar (phones and tablets) ---------- */}
      {count > 0 && (
        <div className="tw:fixed tw:inset-x-0 tw:bottom-0 tw:z-50 tw:flex tw:items-center tw:justify-between tw:bg-[var(--rms-ink)] tw:px-4 tw:py-3 tw:text-white tw:lg:hidden">
          <span className="tw:text-sm">
            {count} item{count > 1 ? "s" : ""} · {getTotal(cart)}
          </span>
          <Link to="/cart" className="rms-btn">View Cart</Link>
        </div>
      )}
    </div>
  );
}

export default Menu;