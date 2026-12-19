"use client";

import { useEffect, useState } from "react";

interface Product {
  id: number;
  name: string;
  description: string;
  priceCents: number;
  currency: string;
}

interface CheckoutResponse {
  orderId: string;
  checkoutUrl: string;
  fields: Record<string, string>;
}

const API_BASE =
  process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5216";

export default function HomePage() {
  const [products, setProducts] = useState<Product[]>([]);
  const [loading, setLoading] = useState(true);
  const [payingId, setPayingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetch(`${API_BASE}/api/products`)
      .then((res) => {
        if (!res.ok) throw new Error("Failed to load products from .NET API");
        return res.json();
      })
      .then((data: Product[]) => setProducts(data))
      .catch((err: unknown) => {
        setError(
          err instanceof Error ? err.message : "Could not reach backend API"
        );
      })
      .finally(() => setLoading(false));
  }, []);

  async function handleCheckout(productId: number) {
    setPayingId(productId);
    setError(null);
    try {
      const res = await fetch(`${API_BASE}/api/checkout`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ productId, quantity: 1 }),
      });

      const data = (await res.json()) as CheckoutResponse & { error?: string };
      if (!res.ok) {
        throw new Error(data.error ?? "Checkout failed");
      }

      // PayHere Checkout expects a standard form POST with signed fields.
      const form = document.createElement("form");
      form.method = "POST";
      form.action = data.checkoutUrl;

      for (const [key, value] of Object.entries(data.fields)) {
        const input = document.createElement("input");
        input.type = "hidden";
        input.name = key;
        input.value = value;
        form.appendChild(input);
      }

      document.body.appendChild(form);
      form.submit();
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : "Checkout error");
      setPayingId(null);
    }
  }

  return (
    <main className="mx-auto max-w-4xl px-6 py-16">
      <header className="mb-12">
        <span className="inline-block rounded-full bg-indigo-500/10 px-3 py-1 text-xs font-medium text-indigo-300 ring-1 ring-indigo-500/30">
          Next.js + .NET 8 + MSSQL + PayHere Sandbox
        </span>
        <h1 className="mt-4 text-3xl font-bold tracking-tight text-white">
          Payment Gateway Demo
        </h1>
        <p className="mt-2 text-slate-400">
          Prices are read from MSSQL on the .NET 8 backend. Clicking pay creates
          a <code className="text-slate-200">PENDING</code> order, signs the
          PayHere MD5 hash on the server, and submits to PayHere Sandbox.
        </p>
      </header>

      {error && (
        <div className="mb-8 rounded-lg border border-red-500/30 bg-red-500/10 p-4 text-sm text-red-300">
          {error}
        </div>
      )}

      {loading ? (
        <p className="text-slate-400">Loading products from .NET API...</p>
      ) : (
        <div className="grid gap-6 sm:grid-cols-3">
          {products.map((product) => (
            <div
              key={product.id}
              className="flex flex-col justify-between rounded-xl border border-slate-800 bg-slate-900/70 p-6"
            >
              <div>
                <h2 className="text-lg font-semibold text-white">
                  {product.name}
                </h2>
                <p className="mt-2 text-sm text-slate-400">
                  {product.description}
                </p>
              </div>
              <div className="mt-6">
                <p className="text-2xl font-bold text-white">
                  {product.currency.toUpperCase()}{" "}
                  {(product.priceCents / 100).toLocaleString("en-US", {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2,
                  })}
                </p>
                <button
                  onClick={() => handleCheckout(product.id)}
                  disabled={payingId !== null}
                  className="mt-4 w-full rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-medium text-white transition hover:bg-indigo-500 disabled:cursor-not-allowed disabled:opacity-50"
                >
                  {payingId === product.id
                    ? "Redirecting to PayHere..."
                    : "Pay with PayHere"}
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </main>
  );
}
