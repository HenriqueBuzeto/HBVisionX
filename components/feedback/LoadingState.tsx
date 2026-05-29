type LoadingStateProps = {
  message?: string;
};

export function LoadingState({ message }: LoadingStateProps) {
  return (
    <div className="flex items-center justify-center rounded-lg border bg-card px-6 py-6 text-sm text-muted-foreground">
      <span className="mr-2 h-4 w-4 animate-spin rounded-full border-2 border-muted-foreground border-t-transparent" />
      <span>{message ?? "Carregando dados..."}</span>
    </div>
  );
}

