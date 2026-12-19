import Link from "next/link";

export default function CancelPage() {
  return (
    <main className="mx-auto max-w-xl px-6 py-20">
      <div className="rounded-xl border border-slate-800 bg-slate-900/70 p-8">
        <h1 className="text-2xl font-bold text-white">Payment Cancelled</h1>
        <p className="mt-2 text-sm text-slate-400">
          You cancelled the PayHere Checkout session. No charge was made.
        </p>
        <Link
          href="/"
          className="mt-6 inline-block rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
        >
          Return to Store
        </Link>
      </div>
    </main>
  );
}
