import { cn } from "@/utils/cn";

export function AuthBrand({
  className,
  showText = false
}: {
  className?: string;
  showText?: boolean;
}) {
  return (
    <div className={cn("flex items-center gap-3", className)}>
      <div className="grid h-10 w-10 place-items-center rounded-xl bg-primary text-primary-foreground shadow-sm">
        <span className="text-sm font-bold">Ó</span>
      </div>
      {showText ? (
        <div className="leading-tight">
          <p className="text-sm font-semibold text-foreground">Ótica SaaS</p>
          <p className="text-[12px] text-muted-foreground">Gestão premium para óticas</p>
        </div>
      ) : null}
    </div>
  );
}
