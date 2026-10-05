import { ReactNode } from "react";
import { AlertCircle, FileSearch } from "lucide-react";
import { Button } from "@/components/ui/button";

interface PurchaseEmptyStateProps {
  title?: string;
  description?: string;
  icon?: ReactNode;
  action?: {
    label: string;
    onClick: () => void;
    icon?: ReactNode;
  };
}

export function PurchaseEmptyState({
  title = "Nenhum registro encontrado",
  description = "Ajuste os filtros ou crie um novo registro.",
  icon = <FileSearch className="h-10 w-10 text-muted-foreground/50" />,
  action
}: PurchaseEmptyStateProps) {
  return (
    <div className="flex flex-col items-center justify-center min-h-[300px] p-8 text-center border border-dashed rounded-xl bg-card">
      <div className="flex items-center justify-center w-16 h-16 mb-4 rounded-full bg-muted/50">
        {icon}
      </div>
      <h3 className="text-lg font-semibold">{title}</h3>
      <p className="mt-2 text-sm text-muted-foreground max-w-[300px]">{description}</p>
      
      {action && (
        <Button onClick={action.onClick} variant="default" className="mt-6">
          {action.icon}
          {action.label}
        </Button>
      )}
    </div>
  );
}

interface PurchaseErrorStateProps {
  title?: string;
  description?: string;
  onRetry?: () => void;
}

export function PurchaseErrorState({
  title = "Erro ao carregar dados",
  description = "Não foi possível carregar as informações. Verifique sua conexão ou tente novamente.",
  onRetry
}: PurchaseErrorStateProps) {
  return (
    <div className="flex flex-col items-center justify-center min-h-[300px] p-8 text-center border border-dashed border-rose-200 dark:border-rose-900/50 rounded-xl bg-rose-50 dark:bg-rose-950/10">
      <div className="flex items-center justify-center w-16 h-16 mb-4 rounded-full bg-rose-100 dark:bg-rose-900/30 text-rose-600 dark:text-rose-400">
        <AlertCircle className="h-8 w-8" />
      </div>
      <h3 className="text-lg font-semibold text-rose-800 dark:text-rose-300">{title}</h3>
      <p className="mt-2 text-sm text-rose-600 dark:text-rose-400 max-w-[400px]">{description}</p>
      
      {onRetry && (
        <Button onClick={onRetry} variant="outline" className="mt-6 border-rose-200 hover:bg-rose-100 text-rose-700 dark:border-rose-800 dark:hover:bg-rose-900 dark:text-rose-300">
          Tentar Novamente
        </Button>
      )}
    </div>
  );
}
