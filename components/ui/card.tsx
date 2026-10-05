import * as React from "react"

import { cn } from "@/lib/utils"

function Card({
  className,
  size = "default",
  ...props
}: React.ComponentProps<"div"> & { size?: "default" | "sm" }) {
  // Padronização de bordas, fundos 100% sólidos e cores no topo superior de cada Card
  let colorClass = "";
  if (className?.includes("border-orange") || className?.includes("text-orange")) {
    colorClass = "card-premium-orange";
  } else if (className?.includes("border-blue") || className?.includes("text-blue") || className?.includes("text-indigo")) {
    colorClass = "card-premium-blue";
  } else if (className?.includes("border-emerald") || className?.includes("text-emerald") || className?.includes("text-green")) {
    colorClass = "card-premium-green";
  } else if (className?.includes("border-red") || className?.includes("text-red") || className?.includes("text-rose")) {
    colorClass = "card-premium-red";
  } else if (className?.includes("border-violet") || className?.includes("text-violet") || className?.includes("text-purple")) {
    colorClass = "card-premium-purple";
  } else if (className?.includes("border-amber") || className?.includes("text-amber") || className?.includes("text-yellow")) {
    colorClass = "card-premium-amber";
  } else {
    // Default fallback para manter o topo premium laranja/neutro
    colorClass = "card-premium-orange";
  }

  return (
    <div
      data-slot="card"
      data-size={size}
      className={cn(
        "card-premium",
        colorClass,
        "group/card flex flex-col gap-4 overflow-hidden py-4 text-sm text-card-foreground has-data-[slot=card-footer]:pb-0 has-[>img:first-child]:pt-0 data-[size=sm]:gap-3 data-[size=sm]:py-3 data-[size=sm]:has-data-[slot=card-footer]:pb-0 *:[img:first-child]:rounded-t-xl *:[img:last-child]:rounded-b-xl",
        className
      )}
      {...props}
    />
  )
}

function CardHeader({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-header"
      className={cn(
        "group/card-header @container/card-header grid auto-rows-min items-start gap-1 rounded-t-xl px-4 group-data-[size=sm]/card:px-3 has-data-[slot=card-action]:grid-cols-[1fr_auto] has-data-[slot=card-description]:grid-rows-[auto_auto] [.border-b]:pb-4 group-data-[size=sm]/card:[.border-b]:pb-3",
        className
      )}
      {...props}
    />
  )
}

function CardTitle({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-title"
      className={cn(
        "font-heading text-base leading-snug font-medium group-data-[size=sm]/card:text-sm",
        className
      )}
      {...props}
    />
  )
}

function CardDescription({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-description"
      className={cn("text-sm text-muted-foreground", className)}
      {...props}
    />
  )
}

function CardAction({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-action"
      className={cn(
        "col-start-2 row-span-2 row-start-1 self-start justify-self-end",
        className
      )}
      {...props}
    />
  )
}

function CardContent({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-content"
      className={cn("px-4 group-data-[size=sm]/card:px-3", className)}
      {...props}
    />
  )
}

function CardFooter({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="card-footer"
      className={cn(
        "flex items-center rounded-b-xl border-t bg-muted/50 p-4 group-data-[size=sm]/card:p-3",
        className
      )}
      {...props}
    />
  )
}

export {
  Card,
  CardHeader,
  CardFooter,
  CardTitle,
  CardAction,
  CardDescription,
  CardContent,
}
