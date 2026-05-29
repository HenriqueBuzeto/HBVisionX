"use client";

import * as React from "react";
import { cn } from "@/utils/cn";

type TicketCheckoutProps = React.HTMLAttributes<HTMLDivElement> & {
  /**
   * Classe de fundo usada nos recortes laterais (deve "casar" com o fundo da página).
   * Padrão pensado para o AppShell (`bg-muted/40`).
   */
  cutoutBgClassName?: string;
  /**
   * Controla a largura típica do ticket (checkout lateral).
   * Você pode sobrescrever via className.
   */
  size?: "sm" | "md";
  /**
   * Exibe a linha de perfuração (tracejada) na altura dos recortes.
   */
  perforation?: boolean;
};

export function TicketCheckout({
  className,
  children,
  cutoutBgClassName = "bg-muted/40",
  size = "md",
  perforation = true,
  ...props
}: TicketCheckoutProps) {
  return (
    <div
      className={cn(
        // corpo do cupom (igual ao mock)
        "relative overflow-hidden",
        "rounded-[44px]",
        "shadow-[0_24px_60px_rgba(0,0,0,0.55)]",
        "bg-[#4b4b4b] text-white",
        size === "sm" ? "w-[320px]" : "w-[380px]",
        className
      )}
      {...props}
    >
      {/* recortes laterais (ticket) */}
      <div
        aria-hidden
        className={cn(
          "pointer-events-none absolute left-0 top-1/2 z-20 h-16 w-16 -translate-x-1/2 -translate-y-1/2 rounded-full",
          cutoutBgClassName
        )}
      />
      <div
        aria-hidden
        className={cn(
          "pointer-events-none absolute right-0 top-1/2 z-20 h-16 w-16 translate-x-1/2 -translate-y-1/2 rounded-full",
          cutoutBgClassName
        )}
      />

      {/* brilho sutil (topo) */}
      <div
        aria-hidden
        className="pointer-events-none absolute inset-0 bg-gradient-to-b from-white/10 via-transparent to-transparent"
      />

      {/* perfuração (linha tracejada) */}
      {perforation ? (
        <div
          aria-hidden
          className="pointer-events-none absolute left-8 right-8 top-1/2 z-10 -translate-y-1/2 border-t border-dashed border-black/25"
        />
      ) : null}

      {children}
    </div>
  );
}

export function TicketHeader({
  className,
  ...props
}: React.HTMLAttributes<HTMLDivElement>) {
  return (
    <header
      className={cn("relative z-10 px-5 pt-5 pb-4", className)}
      {...props}
    />
  );
}

export function TicketItems({
  className,
  ...props
}: React.HTMLAttributes<HTMLDivElement>) {
  return (
    <div
      className={cn(
        "relative z-10 px-5 pb-4",
        "max-h-[46vh] overflow-auto",
        "ticket-scroll",
        className
      )}
      {...props}
    />
  );
}

export function TicketDivider({
  className,
  ...props
}: React.HTMLAttributes<HTMLDivElement>) {
  return (
    <div className={cn("relative z-10 px-5", className)} {...props}>
      <div className="border-t border-dashed border-black/40" />
    </div>
  );
}

export function TicketSummary({
  className,
  ...props
}: React.HTMLAttributes<HTMLDivElement>) {
  return (
    <section
      className={cn("relative z-10 px-5 py-4", className)}
      {...props}
    />
  );
}

export function TicketFooter({
  className,
  ...props
}: React.HTMLAttributes<HTMLDivElement>) {
  return (
    <footer
      className={cn(
        "relative z-10 p-5",
        "bg-transparent",
        className
      )}
      {...props}
    />
  );
}

export function TicketFooterPill({
  className,
  ...props
}: React.HTMLAttributes<HTMLDivElement>) {
  return (
    <div
      className={cn(
        "rounded-[28px] bg-[#2b2b2b]",
        "shadow-[0_14px_30px_rgba(0,0,0,0.55),inset_0_1px_0_rgba(255,255,255,0.05)]",
        "px-4 py-4",
        className
      )}
      {...props}
    />
  );
}

