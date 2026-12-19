"use client";

import Link from "next/link";
import { Suspense, useEffect, useState } from "react";
import { useSearchParams } from "next/navigation";

interface OrderStatus {
  id: string;
  status: string;
  amountCents: number;
  currency: string;
  quantity: number;
  payHerePaymentId?: string;
  productName?: string;
  paidAtUtc?: string;
}

const API_BASE =
  process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5216";

function SuccessContent() {
  const searchParams = useSearchParams();
  const orderId = searchParams.get("order_id");
  const [order, setOrder] = useState<OrderStatus | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!orderId) return;

    let cancelled = false;
    let attempts = 0;

    async function fetchOrder() {
      try {
        const res = await fetch(
          `${API_BASE}/api/checkout/orders/${encodeURIComponent(orderId!)}`
        );
        if (!res.ok) throw new Error("Order not found");
        const data: OrderStatus = await res.json();
        if (cancelled) return;
        setOrder(data);

        if (data.status === "PENDING" && attempts < 15) {
          attempts += 1;
          setTimeout(fetchOrder, 2000);
        }
      } catch (err: unknown) {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : "Failed to load order");
        }
      }
    }

    fetchOrder();
    return () => {
      cancelled = true;
    };
  }, [orderId]);

  return (
    <main className="mx-auto max-w-xl px-6 py-20">
      <div className="rounded-xl border border-slate-800 bg-slate-900/70 p-8">
        <h1 className="text-2xl font-bold text-white">Checkout Complete</h1>
        <p className="mt-2 text-sm text-slate-400">
          Order status is verified asynchronously by the .NET PayHere{" "}
          <code className="text-slate-200">notify_url</code> webhook and stored
          in MSSQL.
        </p>

        {error && <p className="mt-4 text-sm text-red-400">{error}</p>}

        {order && (
          <dl className="mt-6 space-y-2 border-t border-slate-800 pt-4 text-sm">
            <div className="flex justify-between">
              <dt className="text-slate-400">Order ID</dt>
              <dd className="font-mono text-slate-200">{order.id}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-slate-400">Product</dt>
              <dd className="text-slate-200">{order.productName ?? "—"}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-slate-400">Amount</dt>
              <dd className="text-slate-200">
                {order.currency.toUpperCase()}{" "}
                {(order.amountCents / 100).toFixed(2)}
              </dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-slate-400">DB Status</dt>
              <dd
                className={
                  order.status === "PAID"
                    ? "font-semibold text-emerald-400"
                    : "font-semibold text-amber-400"
                }
              >
                {order.status}
              </dd>
            </div>
          </dl>
        )}

        <Link
          href="/"
          className="mt-8 inline-block rounded-lg bg-slate-800 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700"
        >
          Back to Store
        </Link>
      </div>
    </main>
  );
}

export default function SuccessPage() {
  return (
    <Suspense
      fallback={
        <main className="mx-auto max-w-xl px-6 py-20 text-slate-400">
          Loading order status...
        </main>
      }
    >
      <SuccessContent />
    </Suspense>
  );
}
