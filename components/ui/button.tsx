import * as React from "react"
import { cva, type VariantProps } from "class-variance-authority"
import { Slot } from "radix-ui"

import { cn } from "@/lib/utils"

const buttonVariants = cva(
  "group/button inline-flex shrink-0 items-center justify-center rounded-lg border border-transparent bg-clip-padding text-sm font-medium whitespace-nowrap transition-all outline-none select-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 active:translate-y-0 disabled:pointer-events-none disabled:opacity-50 aria-invalid:border-destructive aria-invalid:ring-3 aria-invalid:ring-destructive/20 dark:aria-invalid:border-destructive/50 dark:aria-invalid:ring-destructive/40 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
  {
    variants: {
      variant: {
        default:
          "bg-primary text-primary-foreground shadow-[0_12px_24px_rgba(0,0,0,0.10)] hover:-translate-y-px hover:shadow-[0_16px_32px_rgba(0,0,0,0.12)] active:scale-[0.98] active:translate-y-0 active:shadow-[0_13px_26px_rgba(0,0,0,0.11)] dark:shadow-[0_10px_22px_rgba(0,0,0,0.35)] dark:hover:shadow-[0_14px_28px_rgba(0,0,0,0.45)] dark:active:shadow-[0_12px_24px_rgba(0,0,0,0.4)] [a]:hover:bg-primary/80",
        outline:
          "border-border bg-background shadow-[0_10px_20px_rgba(0,0,0,0.06)] hover:-translate-y-px hover:shadow-[0_14px_26px_rgba(0,0,0,0.08)] active:scale-[0.98] active:translate-y-0 active:shadow-[0_12px_22px_rgba(0,0,0,0.07)] hover:bg-muted hover:text-foreground aria-expanded:bg-muted aria-expanded:text-foreground dark:border-input dark:bg-input/30 dark:hover:bg-input/50 dark:shadow-none dark:hover:shadow-[0_10px_20px_rgba(0,0,0,0.35)] dark:active:shadow-[0_10px_18px_rgba(0,0,0,0.3)]",
        secondary:
          "bg-secondary text-secondary-foreground shadow-[0_10px_20px_rgba(0,0,0,0.06)] hover:-translate-y-px hover:shadow-[0_14px_26px_rgba(0,0,0,0.08)] active:scale-[0.98] active:translate-y-0 active:shadow-[0_12px_22px_rgba(0,0,0,0.07)] hover:bg-secondary/80 aria-expanded:bg-secondary aria-expanded:text-secondary-foreground dark:shadow-none dark:hover:shadow-[0_10px_20px_rgba(0,0,0,0.35)] dark:active:shadow-[0_10px_18px_rgba(0,0,0,0.3)]",
        ghost:
          "hover:bg-muted hover:text-foreground aria-expanded:bg-muted aria-expanded:text-foreground dark:hover:bg-muted/50",
        destructive:
          "bg-destructive/10 text-destructive shadow-[0_10px_20px_rgba(0,0,0,0.06)] hover:-translate-y-px hover:shadow-[0_14px_26px_rgba(0,0,0,0.08)] active:scale-[0.98] active:translate-y-0 active:shadow-[0_12px_22px_rgba(0,0,0,0.07)] hover:bg-destructive/20 focus-visible:border-destructive/40 focus-visible:ring-destructive/20 dark:bg-destructive/20 dark:hover:bg-destructive/30 dark:shadow-none dark:hover:shadow-[0_10px_20px_rgba(0,0,0,0.35)] dark:active:shadow-[0_10px_18px_rgba(0,0,0,0.3)] dark:focus-visible:ring-destructive/40",
        link: "text-primary underline-offset-4 hover:underline",
      },
      size: {
        default:
          "h-8 gap-1.5 px-2.5 has-data-[icon=inline-end]:pr-2 has-data-[icon=inline-start]:pl-2",
        xs: "h-6 gap-1 rounded-[min(var(--radius-md),10px)] px-2 text-xs in-data-[slot=button-group]:rounded-lg has-data-[icon=inline-end]:pr-1.5 has-data-[icon=inline-start]:pl-1.5 [&_svg:not([class*='size-'])]:size-3",
        sm: "h-7 gap-1 rounded-[min(var(--radius-md),12px)] px-2.5 text-[0.8rem] in-data-[slot=button-group]:rounded-lg has-data-[icon=inline-end]:pr-1.5 has-data-[icon=inline-start]:pl-1.5 [&_svg:not([class*='size-'])]:size-3.5",
        lg: "h-9 gap-1.5 px-2.5 has-data-[icon=inline-end]:pr-3 has-data-[icon=inline-start]:pl-3",
        icon: "size-8",
        "icon-xs":
          "size-6 rounded-[min(var(--radius-md),10px)] in-data-[slot=button-group]:rounded-lg [&_svg:not([class*='size-'])]:size-3",
        "icon-sm":
          "size-7 rounded-[min(var(--radius-md),12px)] in-data-[slot=button-group]:rounded-lg",
        "icon-lg": "size-9",
      },
    },
    defaultVariants: {
      variant: "default",
      size: "default",
    },
  }
)

function Button({
  className,
  variant = "default",
  size = "default",
  asChild = false,
  ...props
}: React.ComponentProps<"button"> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean
  }) {
  const Comp = asChild ? Slot.Root : "button"

  return (
    <Comp
      data-slot="button"
      data-variant={variant}
      data-size={size}
      className={cn(buttonVariants({ variant, size, className }))}
      {...props}
    />
  )
}

export { Button, buttonVariants }
