/**
 * Fundo premium - grid quase invisível, glow sutil, assinatura visual
 */

export function PremiumBackground() {
  return (
    <div
      className="fixed inset-0 -z-10 min-h-screen w-full overflow-hidden pointer-events-none"
      aria-hidden
    >
      {/* Light: gradiente imperceptível */}
      <div className="absolute inset-0 bg-gradient-to-br from-white via-neutral-50/95 to-stone-50/80 dark:opacity-0" />

      {/* Dark: glow laranja assinatura (topo-direita) — muito sutil */}
      <div
        className="absolute -top-1/3 -right-1/4 h-[60%] w-[50%] rounded-full opacity-0 blur-[180px] dark:opacity-100"
        style={{
          background: "radial-gradient(circle, rgba(249,115,22,0.05) 0%, transparent 55%)",
        }}
      />

      {/* Light: glow laranja muito suave (assinatura) */}
      <div
        className="absolute top-0 right-0 h-1/2 w-1/3 rounded-full blur-[120px] dark:opacity-0"
        style={{
          background: "radial-gradient(circle at 100% 0%, rgba(234,88,12,0.03) 0%, transparent 50%)",
        }}
      />

      {/* Grid quase invisível */}
      <div
        className="absolute inset-0 opacity-[0.035] dark:opacity-[0.015]"
        style={{
          backgroundImage: `
            linear-gradient(currentColor 1px, transparent 1px),
            linear-gradient(90deg, currentColor 1px, transparent 1px)
          `,
          backgroundSize: "80px 80px",
        }}
      />
    </div>
  );
}
