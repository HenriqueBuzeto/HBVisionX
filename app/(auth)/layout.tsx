import type { ReactNode } from "react";

export default function AuthLayout({
  children
}: {
  children: ReactNode;
}) {
  return (
    <main className="min-h-screen w-full bg-neutral-50 [background-image:radial-gradient(900px_circle_at_15%_0%,hsl(var(--primary)/0.10),transparent_55%),radial-gradient(900px_circle_at_100%_10%,rgba(0,0,0,0.05),transparent_55%),linear-gradient(to_right,rgba(15,23,42,0.04)_1px,transparent_1px),linear-gradient(to_bottom,rgba(15,23,42,0.04)_1px,transparent_1px)] [background-size:auto,auto,44px_44px,44px_44px]">
      {children}
    </main>
  );
}
