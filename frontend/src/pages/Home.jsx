import { Link } from "react-router-dom";
import heroImg from "../assets/Hero.jpeg";
import burgerImg from "../assets/burger.jpeg";
import pizzaImg from "../assets/pizza.jpeg";
import interiorImg from "../assets/restaurant_interior.PNG";

const services = [
  { title: "Browse the Menu", text: "See every available dish and drink, grouped by category." },
  { title: "Choose Your Branch", text: "Order from the branch that is most convenient for you." },
  { title: "Track Your Order", text: "Follow your order from Pending to Completed." },
  { title: "Secure Accounts", text: "Protect your account with two-factor authentication." },
];

const favourites = [
  { img: burgerImg, name: "Beef Burger" },
  { img: pizzaImg, name: "Chicken Pizza" },
];

const steps = [
  { title: "Create an account", text: "Register for free and log in." },
  { title: "Fill your cart", text: "Add your favourite food from the menu." },
  { title: "Place your order", text: "Choose a branch, confirm and watch the status update." },
];

function Home() {
  // only used to choose which buttons to show
  const token = localStorage.getItem("token");
  const role = localStorage.getItem("role");

  return (
    <div>
      {/* 1. Hero */}
      <section
        className="tw:flex tw:min-h-[70vh] tw:items-center tw:bg-cover tw:bg-center"
        style={{
          backgroundImage: `linear-gradient(rgba(17,24,39,0.65), rgba(17,24,39,0.65)), url(${heroImg})`,
        }}
      >
        <div className="tw:mx-auto tw:max-w-3xl tw:px-4 tw:text-center tw:text-white">
          <h1 className="tw:mb-4 tw:text-4xl tw:font-bold tw:md:text-6xl">
            Welcome to <span className="tw:text-[var(--rms-primary)]">RMS</span> Restaurant
          </h1>
          <p className="tw:mb-8 tw:text-lg tw:text-slate-200">
            Fresh food, ordered in a few clicks. Pick your branch, choose your meal
            and follow your order until it is ready.
          </p>

          <div className="tw:flex tw:flex-wrap tw:justify-center tw:gap-3">
            {!token && (
              <>
                <Link to="/register" className="rms-btn">Create an account</Link>
                <Link to="/login" className="rms-btn-outline">Login</Link>
              </>
            )}
            {role === "Customer" && (
              <Link to="/menu" className="rms-btn">View Menu</Link>
            )}
          </div>
        </div>
      </section>

      {/* 2. About */}
      <section className="tw:mx-auto tw:grid tw:max-w-6xl tw:items-center tw:gap-10 tw:px-4 tw:py-16 tw:md:grid-cols-2">
        <img
          src={interiorImg}
          alt="Inside our restaurant"
          className="tw:h-72 tw:w-full tw:rounded-2xl tw:object-cover tw:shadow-lg"
        />
        <div>
          <h2 className="tw:mb-4 tw:text-3xl tw:font-bold tw:text-[var(--rms-ink)]">What is RMS?</h2>
          <p className="tw:mb-0 tw:text-slate-600">
            RMS is a Restaurant Management System. Customers browse the menu, order
            from the branch closest to them and track every order. Our staff manage
            orders and menus from one secure place.
          </p>
        </div>
      </section>

      {/* 3. Services */}
      <section className="tw:bg-[var(--rms-surface)] tw:py-16">
        <div className="tw:mx-auto tw:max-w-6xl tw:px-4">
          <h2 className="rms-title">Our Services</h2>
          <div className="tw:grid tw:gap-6 tw:sm:grid-cols-2 tw:lg:grid-cols-4">
            {services.map((s) => (
              <div
                key={s.title}
                className="tw:rounded-xl tw:bg-white tw:p-6 tw:text-center tw:shadow-md tw:transition tw:hover:-translate-y-1 tw:hover:shadow-lg"
              >
                <h3 className="tw:mb-2 tw:text-lg tw:font-semibold tw:text-[var(--rms-primary)]">{s.title}</h3>
                <p className="tw:mb-0 tw:text-sm tw:text-slate-600">{s.text}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* 4. Favourites */}
      <section className="tw:mx-auto tw:max-w-6xl tw:px-4 tw:py-16">
        <h2 className="rms-title">From Our Kitchen</h2>
        <div className="tw:grid tw:gap-6 tw:sm:grid-cols-2">
          {favourites.map((f) => (
            <div key={f.name} className="tw:relative tw:overflow-hidden tw:rounded-2xl tw:shadow-lg">
              <img src={f.img} alt={f.name} className="tw:h-72 tw:w-full tw:object-cover" />
              <div
                className="tw:absolute tw:inset-x-0 tw:bottom-0 tw:p-4 tw:text-lg tw:font-semibold tw:text-white"
                style={{ background: "linear-gradient(to top, rgba(17,24,39,0.8), transparent)" }}
              >
                {f.name}
              </div>
            </div>
          ))}
        </div>
      </section>

      {/* 5. How it works */}
      <section className="tw:bg-[var(--rms-surface)] tw:py-16">
        <div className="tw:mx-auto tw:max-w-6xl tw:px-4">
          <h2 className="rms-title">How It Works</h2>
          <div className="tw:grid tw:gap-8 tw:text-center tw:md:grid-cols-3">
            {steps.map((s, index) => (
              <div key={s.title}>
                <div className="tw:mx-auto tw:mb-3 tw:flex tw:h-14 tw:w-14 tw:items-center tw:justify-center tw:rounded-full tw:bg-[var(--rms-primary)] tw:text-xl tw:font-bold tw:text-white">
                  {index + 1}
                </div>
                <h3 className="tw:mb-1 tw:text-lg tw:font-semibold tw:text-[var(--rms-ink)]">{s.title}</h3>
                <p className="tw:mb-0 tw:text-sm tw:text-slate-600">{s.text}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* 6. Call to action: guests only */}
      {!token && (
        <section className="tw:bg-[var(--rms-ink)] tw:py-14 tw:text-center tw:text-white">
          <h2 className="tw:mb-3 tw:text-3xl tw:font-bold">Hungry? Let us cook for you.</h2>
          <p className="tw:mb-6 tw:text-slate-300">Create a free account and place your first order today.</p>
          <Link to="/register" className="rms-btn">Get started</Link>
        </section>
      )}

      {/* 7. Footer */}
      <footer className="tw:bg-[var(--rms-ink)] tw:py-6 tw:text-center tw:text-sm tw:text-slate-400">
        © 2026 RMS Restaurant
      </footer>
    </div>
  );
}

export default Home;