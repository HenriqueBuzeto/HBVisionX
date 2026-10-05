import { ReactNode } from "react";
import Link from "next/link";
import { ChevronRight } from "lucide-react";

interface BreadcrumbItem {
  label: string;
  href?: string;
}

interface PurchasePageHeaderProps {
  title: string;
  description: string;
  breadcrumbs: BreadcrumbItem[];
  actions?: ReactNode;
}

export function PurchasePageHeader({
  title,
  description,
  breadcrumbs,
  actions
}: PurchasePageHeaderProps) {
  return (
    <div className="flex flex-col gap-4 md:flex-row md:items-start md:justify-between border-b pb-6 mb-6">
      <div className="space-y-3">
        {/* Breadcrumbs */}
        <nav className="flex items-center space-x-1 text-sm text-muted-foreground">
          {breadcrumbs.map((crumb, index) => (
            <div key={index} className="flex items-center">
              {index > 0 && <ChevronRight className="h-4 w-4 mx-1 opacity-50" />}
              {crumb.href ? (
                <Link 
                  href={crumb.href}
                  className="hover:text-orange-600 transition-colors"
                >
                  {crumb.label}
                </Link>
              ) : (
                <span className="text-foreground font-medium">{crumb.label}</span>
              )}
            </div>
          ))}
        </nav>
        
        {/* Title & Description */}
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-foreground">{title}</h1>
          <p className="text-muted-foreground mt-1 text-sm">{description}</p>
        </div>
      </div>

      {/* Actions */}
      {actions && (
        <div className="flex items-center gap-2 pt-2 md:pt-0">
          {actions}
        </div>
      )}
    </div>
  );
}
