// one colour per order status
const styles = {
  Pending: "tw:bg-amber-100 tw:text-amber-800",
  Preparing: "tw:bg-blue-100 tw:text-blue-800",
  Ready: "tw:bg-purple-100 tw:text-purple-800",
  Completed: "tw:bg-green-100 tw:text-green-800",
};

function StatusBadge({ status }) {
  // any status we do not know gets a grey badge
  const color = styles[status] ?? "tw:bg-slate-100 tw:text-slate-700";

  return (
    <span
      className={
        "tw:inline-block tw:rounded-full tw:px-3 tw:py-1 tw:text-xs tw:font-semibold " + color
      }
    >
      {status}
    </span>
  );
}

export default StatusBadge;