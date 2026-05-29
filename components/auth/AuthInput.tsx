import { forwardRef, ReactNode } from "react";
import { Input } from "@/components/ui/input";
import { cn } from "@/utils/cn";

type AuthInputProps = React.ComponentPropsWithoutRef<typeof Input> & {
  leftIcon?: ReactNode;
  rightSlot?: ReactNode;
};

export const AuthInput = forwardRef<HTMLInputElement, AuthInputProps>(
  ({ leftIcon, rightSlot, className, ...props }, ref) => {
    return (
      <div className="group relative">
        {leftIcon ? (
          <div className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground transition-colors duration-150 group-focus-within:text-primary">
            {leftIcon}
          </div>
        ) : null}
        <Input
          ref={ref}
          {...props}
          className={cn(
            "h-11 rounded-xl bg-white/90 shadow-[inset_0_1px_0_rgba(255,255,255,0.75),0_10px_26px_rgba(15,23,42,0.07)]",
            "ring-1 ring-border/80",
            "transition-all duration-150",
            "hover:bg-white hover:ring-border hover:shadow-[inset_0_1px_0_rgba(255,255,255,0.78),0_12px_30px_rgba(15,23,42,0.08)]",
            "focus-visible:ring-2 focus-visible:ring-primary/30 focus-visible:border-primary/60 focus-visible:shadow-[inset_0_1px_0_rgba(255,255,255,0.78),0_16px_40px_rgba(234,88,12,0.10)]",
            "placeholder:text-muted-foreground/65",
            leftIcon ? "pl-10" : "",
            rightSlot ? "pr-11" : "",
            className
          )}
        />
        {rightSlot ? (
          <div className="absolute right-2 top-1/2 -translate-y-1/2">{rightSlot}</div>
        ) : null}
      </div>
    );
  }
);

AuthInput.displayName = "AuthInput";
