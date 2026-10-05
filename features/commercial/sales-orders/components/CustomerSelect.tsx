import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

export function CustomerSelect({ value, onValueChange, disabled }: { value?: string, onValueChange: (v: string) => void, disabled?: boolean }) {
  const { data, isLoading } = useQuery({
    queryKey: ["customers-select"],
    queryFn: async () => {
      // Tenta usar endpoint de clientes
      const res = (await apiFetch("/api/customers?pageSize=100")) as any;
      if (!res.ok) return { items: [] };
      return res.json();
    }
  });

  const customers = data?.items || [];

  return (
    <Select value={value || ""} onValueChange={onValueChange} disabled={disabled || isLoading}>
      <SelectTrigger>
        <SelectValue placeholder={isLoading ? "Carregando clientes..." : "Selecione o Cliente"} />
      </SelectTrigger>
      <SelectContent>
        {customers.map((c: any) => (
          <SelectItem key={c.id} value={c.id}>{c.name || c.nome}</SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
