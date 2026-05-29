import type { ReactNode } from "react";

export default function AccessLayout({
  children
}: {
  children: ReactNode;
}) {
  return (
    <main className="fixed inset-0 overflow-hidden bg-[#faf8f5] [background-image:radial-gradient(900px_circle_at_15%_0%,rgba(234,88,12,0.08),transparent_55%),radial-gradient(900px_circle_at_100%_10%,rgba(15,23,42,0.05),transparent_58%),linear-gradient(to_right,rgba(15,23,42,0.03)_1px,transparent_1px),linear-gradient(to_bottom,rgba(15,23,42,0.03)_1px,transparent_1px)] [background-size:auto,auto,52px_52px,52px_52px]">
      {children}
    </main>
  );
}
