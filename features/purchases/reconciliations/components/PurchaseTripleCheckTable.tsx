import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { PurchaseReconciliationItem } from "../types/purchase-reconciliation";
import { formatBRL } from "@/lib/finance/money";

interface PurchaseTripleCheckTableProps {
  items: PurchaseReconciliationItem[];
  isLoading?: boolean;
}

export function PurchaseTripleCheckTable({ items, isLoading }: PurchaseTripleCheckTableProps) {
  if (isLoading) {
    return <div className="text-sm text-muted-foreground p-4 text-center">Carregando itens...</div>;
  }

  if (!items || items.length === 0) {
    return <div className="text-sm text-muted-foreground p-4 text-center border rounded-lg bg-muted/30">Nenhum item vinculado.</div>;
  }

  return (
    <div className="rounded-md border bg-white dark:bg-card overflow-hidden">
      <Table>
        <TableHeader className="bg-muted/50">
          <TableRow>
            <TableHead>SKU / Produto</TableHead>
            <TableHead className="text-right">Preço Pedido</TableHead>
            <TableHead className="text-right">Preço XML</TableHead>
            <TableHead className="text-right">Qtd Faturada</TableHead>
            <TableHead className="text-right">Qtd Recebida (Aceita)</TableHead>
            <TableHead className="text-right">Total Reconhecido</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((item) => (
            <TableRow key={item.id}>
              <TableCell>
                <div className="font-medium text-foreground">{item.sku}</div>
                <div className="text-xs text-muted-foreground">{item.name}</div>
              </TableCell>
              <TableCell className="text-right font-mono text-xs">
                {formatBRL(item.orderPrice * 100)}
              </TableCell>
              <TableCell className="text-right font-mono text-xs">
                {formatBRL(item.invoicePrice * 100)}
              </TableCell>
              <TableCell className="text-right">
                <span className="text-xs bg-muted px-2 py-0.5 rounded font-medium">
                  {item.invoiceUnit}
                </span>
              </TableCell>
              <TableCell className="text-right">
                <div className="flex items-center justify-end gap-2">
                  <span className="font-bold">{item.acceptedQuantity}</span>
                  <span className="text-[10px] text-muted-foreground uppercase">{item.stockUnit}</span>
                </div>
                {item.quarantineQuantity > 0 && (
                  <div className="text-[10px] text-amber-500 mt-0.5">+{item.quarantineQuantity} Quarentena</div>
                )}
                {item.rejectedQuantity > 0 && (
                  <div className="text-[10px] text-rose-500 mt-0.5">+{item.rejectedQuantity} Rejeitado</div>
                )}
              </TableCell>
              <TableCell className="text-right font-bold text-primary">
                {formatBRL(item.invoicePrice * item.acceptedQuantity * 100)}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}
