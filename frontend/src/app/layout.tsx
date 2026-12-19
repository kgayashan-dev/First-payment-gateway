import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Next.js + .NET 8 + MSSQL Payment Gateway",
  description: "Stripe Checkout demo with Next.js frontend, .NET 8 API, and MSSQL",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="en" suppressHydrationWarning>
      <body
        suppressHydrationWarning
        className="min-h-screen bg-slate-950 text-slate-100 antialiased"
      >
        {children}
      </body>
    </html>
  );
}
