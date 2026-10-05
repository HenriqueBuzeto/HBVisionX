"use client"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select"
import { Textarea } from "@/components/ui/textarea"
import { useRouter } from "next/navigation"
import { useState } from "react"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"

export default function NovaDevolucaoPage() {
  const router = useRouter()
  const [saleNumber, setSaleNumber] = useState("")

  return (
    <div className="flex-1 space-y-4 p-8 pt-6">
      <div className="flex items-center justify-between space-y-2">
        <h2 className="text-3xl font-bold tracking-tight">Nova Devolução</h2>
        <div className="flex items-center space-x-2">
          <Button variant="outline" onClick={() => router.back()}>Cancelar</Button>
          <Button>Salvar Devolução</Button>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-3">
        <Card className="col-span-1">
          <CardHeader>
            <CardTitle>Venda Original</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            <div className="space-y-2">
              <Label>Buscar por Nº da Venda ou Cliente</Label>
              <Input 
                placeholder="Ex: PV-2026-000123" 
                value={saleNumber}
                onChange={e => setSaleNumber(e.target.value)}
              />
              <Button className="w-full mt-2" variant="secondary">Buscar Venda</Button>
            </div>

            <div className="space-y-2 pt-4">
              <Label>Motivo da Devolução *</Label>
              <Select>
                <SelectTrigger>
                  <SelectValue placeholder="Selecione o motivo..." />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="DEFECT">Defeito de Fabricação</SelectItem>
                  <SelectItem value="ADAPTATION">Não Adaptação</SelectItem>
                  <SelectItem value="CUSTOMER_REGRET">Arrependimento</SelectItem>
                  <SelectItem value="WRONG_ITEM">Item Incorreto</SelectItem>
                </SelectContent>
              </Select>
            </div>

            <div className="space-y-2">
              <Label>Observações</Label>
              <Textarea placeholder="Detalhes adicionais..." />
            </div>
          </CardContent>
        </Card>

        <Card className="col-span-2">
          <CardHeader>
            <CardTitle>Itens da Venda</CardTitle>
          </CardHeader>
          <CardContent>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Produto</TableHead>
                  <TableHead>Vendido</TableHead>
                  <TableHead>Devolvido</TableHead>
                  <TableHead>Devolver Agora</TableHead>
                  <TableHead>Destino Estoque</TableHead>
                  <TableHead>Subtotal Reembolso</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow>
                  <TableCell colSpan={6} className="text-center text-muted-foreground py-8">
                    Busque uma venda para listar os itens.
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      </div>
    </div>
  )
}
