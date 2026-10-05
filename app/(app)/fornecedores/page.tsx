"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { Badge } from "@/components/ui/badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { toast } from "sonner";
import { Plus, RefreshCcw, Search, Trash, Mail, Phone, MapPin } from "lucide-react";

type Supplier = {
  id: string;
  name: string;
  document?: string | null;
  contact?: string | null; // serialized json string
  address?: string | null; // serialized json string
  notes?: string | null;
  createdAt: string;
};

export default function FornecedoresPage() {
  const [loading, setLoading] = useState(true);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [queryText, setQueryText] = useState("");

  // Modals
  const [openCreate, setOpenCreate] = useState(false);
  const [openDelete, setOpenDelete] = useState(false);
  const [selectedSupplier, setSelectedSupplier] = useState<Supplier | null>(null);

  // Form States (Create)
  const [name, setName] = useState("");
  const [document, setDocument] = useState("");
  const [email, setEmail] = useState("");
  const [phone, setPhone] = useState("");
  const [street, setStreet] = useState("");
  const [number, setNumber] = useState("");
  const [city, setCity] = useState("");
  const [state, setState] = useState("");
  const [notes, setNotes] = useState("");
  const [submittingCreate, setSubmittingCreate] = useState(false);
  const [submittingDelete, setSubmittingDelete] = useState(false);

  async function loadSuppliers() {
    setLoading(true);
    try {
      const url = new URL("/api/financial/suppliers", window.location.origin);
      if (queryText.trim()) {
        url.searchParams.set("query", queryText.trim());
      }
      const res = await fetch(url.toString());
      if (!res.ok) throw new Error("Erro ao obter lista de fornecedores");
      const data = await res.json();
      setSuppliers(data.items || []);
    } catch (e: any) {
      toast.error("Erro ao carregar fornecedores", {
        description: e?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadSuppliers();
  }, [queryText]);

  async function handleCreate() {
    if (!name.trim()) {
      toast.error("O campo Nome é obrigatório");
      return;
    }

    setSubmittingCreate(true);
    try {
      const contactObj = { email: email.trim(), phone: phone.trim() };
      const addressObj = { street: street.trim(), number: number.trim(), city: city.trim(), state: state.trim() };

      const res = await fetch("/api/financial/suppliers", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          name: name.trim(),
          document: document.trim() || null,
          contact: JSON.stringify(contactObj),
          address: JSON.stringify(addressObj),
          notes: notes.trim() || null,
          tags: ["fornecedor"]
        })
      });

      if (!res.ok) throw new Error("Erro ao cadastrar fornecedor no banco de dados");

      toast.success("Fornecedor cadastrado com sucesso!");
      setOpenCreate(false);

      // Reset Form
      setName("");
      setDocument("");
      setEmail("");
      setPhone("");
      setStreet("");
      setNumber("");
      setCity("");
      setState("");
      setNotes("");

      loadSuppliers();
    } catch (e: any) {
      toast.error("Falha ao cadastrar", { description: e?.message ?? "Erro" });
    } finally {
      setSubmittingCreate(false);
    }
  }

  async function handleDelete() {
    if (!selectedSupplier) return;
    setSubmittingDelete(true);
    try {
      const res = await fetch(`/api/financial/suppliers/${selectedSupplier.id}`, {
        method: "DELETE"
      });

      if (!res.ok) throw new Error("Erro ao remover fornecedor");

      toast.success("Fornecedor removido com sucesso!");
      setOpenDelete(false);
      loadSuppliers();
    } catch (e: any) {
      toast.error("Falha ao remover", { description: e?.message ?? "Erro" });
    } finally {
      setSubmittingDelete(false);
    }
  }

  function parseContact(jsonStr?: string | null) {
    if (!jsonStr) return { email: "", phone: "" };
    try {
      return JSON.parse(jsonStr);
    } catch {
      return { email: jsonStr, phone: "" };
    }
  }

  function parseAddress(jsonStr?: string | null) {
    if (!jsonStr) return { street: "", number: "", city: "", state: "" };
    try {
      const parsed = JSON.parse(jsonStr);
      return {
        street: parsed.street || "",
        number: parsed.number || "",
        city: parsed.city || "",
        state: parsed.state || ""
      };
    } catch {
      return { street: jsonStr, number: "", city: "", state: "" };
    }
  }

  return (
    <div className="space-y-6 pb-12">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="space-y-1">
          <Breadcrumbs
            items={[
              { label: "Dashboard", href: "/dashboard" },
              { label: "Cadastros" },
              { label: "Fornecedores" }
            ]}
          />
          <PageTitle
            title="Fornecedores"
            description="Gerenciamento de fornecedores homologados, dados fiscais e contatos comerciais."
          />
        </div>

        <div className="flex items-center gap-2">
          <Button
            variant="outline"
            size="sm"
            onClick={loadSuppliers}
            className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08]"
          >
            <RefreshCcw className="h-4 w-4" />
            Atualizar
          </Button>
          <Button
            size="sm"
            onClick={() => setOpenCreate(true)}
            className="h-9 gap-2 rounded-full px-4"
          >
            <Plus className="h-4 w-4" />
            Novo Fornecedor
          </Button>
        </div>
      </div>

      {/* Filters */}
      <div className="flex items-center gap-3 rounded-2xl border bg-card p-4 shadow-sm">
        <div className="relative w-full sm:w-[320px]">
          <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            value={queryText}
            onChange={(e) => setQueryText(e.target.value)}
            placeholder="Buscar por nome ou CNPJ..."
            style={{ paddingLeft: "2.25rem" }}
            className="h-9 rounded-xl text-xs !pl-10"
          />
        </div>
      </div>

      {/* Table */}
      <div className="rounded-2xl border bg-card overflow-hidden">
        {loading ? (
          <div className="p-6 space-y-3">
            {Array.from({ length: 5 }).map((_, i) => (
              <Skeleton key={i} className="h-10 w-full rounded-xl" />
            ))}
          </div>
        ) : suppliers.length === 0 ? (
          <div className="p-8 text-center text-sm text-muted-foreground">
            Nenhum fornecedor encontrado no sistema.
          </div>
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Fornecedor</TableHead>
                <TableHead>Documento</TableHead>
                <TableHead>Contato</TableHead>
                <TableHead>Endereço</TableHead>
                <TableHead>Observações</TableHead>
                <TableHead className="text-right">Ações</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {suppliers.map((s) => {
                const contact = parseContact(s.contact);
                const addr = parseAddress(s.address);
                return (
                  <TableRow key={s.id}>
                    <TableCell className="font-semibold">{s.name}</TableCell>
                    <TableCell className="tabular-nums text-muted-foreground">
                      {s.document || "—"}
                    </TableCell>
                    <TableCell>
                      <div className="space-y-0.5 text-xs text-muted-foreground">
                        {contact.email && (
                          <div className="flex items-center gap-1">
                            <Mail className="h-3 w-3 text-muted-foreground/60" />
                            <span>{contact.email}</span>
                          </div>
                        )}
                        {contact.phone && (
                          <div className="flex items-center gap-1">
                            <Phone className="h-3 w-3 text-muted-foreground/60" />
                            <span>{contact.phone}</span>
                          </div>
                        )}
                        {!contact.email && !contact.phone && "—"}
                      </div>
                    </TableCell>
                    <TableCell>
                      <div className="flex items-start gap-1 text-xs text-muted-foreground max-w-[280px]">
                        {addr.street && (
                          <>
                            <MapPin className="h-3.5 w-3.5 mt-0.5 text-muted-foreground/60 shrink-0" />
                            <span className="truncate">
                              {addr.street}, {addr.number} - {addr.city}/{addr.state}
                            </span>
                          </>
                        )}
                        {!addr.street && "—"}
                      </div>
                    </TableCell>
                    <TableCell className="max-w-[200px] truncate text-xs text-muted-foreground">
                      {s.notes || "—"}
                    </TableCell>
                    <TableCell className="text-right">
                      <Button
                        size="icon"
                        variant="ghost"
                        onClick={() => {
                          setSelectedSupplier(s);
                          setOpenDelete(true);
                        }}
                        className="h-8 w-8 rounded-full text-rose-500 hover:text-rose-600 hover:bg-rose-500/10"
                      >
                        <Trash className="h-4 w-4" />
                      </Button>
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        )}
      </div>

      {/* Dialog: Create Supplier */}
      <Dialog open={openCreate} onOpenChange={setOpenCreate}>
        <DialogContent className="sm:max-w-[500px]">
          <DialogHeader>
            <DialogTitle>Cadastrar Fornecedor</DialogTitle>
            <DialogDescription>
              Preencha os dados cadastrais e de contato do fornecedor.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-2 text-xs">
            <div className="space-y-1.5">
              <label className="font-semibold text-muted-foreground">Razão Social / Nome *</label>
              <Input
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Ex: Lentes Zeiss do Brasil Ltda"
                className="h-9 rounded-xl"
              />
            </div>

            <div className="space-y-1.5">
              <label className="font-semibold text-muted-foreground">CNPJ / CPF</label>
              <Input
                value={document}
                onChange={(e) => setDocument(e.target.value)}
                placeholder="Ex: 00.000.000/0000-00"
                className="h-9 rounded-xl"
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div className="space-y-1.5">
                <label className="font-semibold text-muted-foreground">E-mail de Contato</label>
                <Input
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="contato@fornecedor.com"
                  className="h-9 rounded-xl"
                />
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold text-muted-foreground">Telefone</label>
                <Input
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                  placeholder="(11) 98888-8888"
                  className="h-9 rounded-xl"
                />
              </div>
            </div>

            <div className="border-t border-border pt-3">
              <span className="font-semibold text-foreground text-xs block mb-3">Endereço Comercial</span>
              <div className="grid grid-cols-3 gap-2">
                <div className="col-span-2 space-y-1.5">
                  <label className="text-muted-foreground">Logradouro / Rua</label>
                  <Input
                    value={street}
                    onChange={(e) => setStreet(e.target.value)}
                    placeholder="Av. Paulista"
                    className="h-9 rounded-xl"
                  />
                </div>
                <div className="space-y-1.5">
                  <label className="text-muted-foreground">Número</label>
                  <Input
                    value={number}
                    onChange={(e) => setNumber(e.target.value)}
                    placeholder="100"
                    className="h-9 rounded-xl"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4 mt-2">
                <div className="space-y-1.5">
                  <label className="text-muted-foreground">Cidade</label>
                  <Input
                    value={city}
                    onChange={(e) => setCity(e.target.value)}
                    placeholder="São Paulo"
                    className="h-9 rounded-xl"
                  />
                </div>
                <div className="space-y-1.5">
                  <label className="text-muted-foreground">Estado (UF)</label>
                  <Input
                    value={state}
                    onChange={(e) => setState(e.target.value)}
                    placeholder="SP"
                    className="h-9 rounded-xl"
                  />
                </div>
              </div>
            </div>

            <div className="space-y-1.5">
              <label className="font-semibold text-muted-foreground">Observações internas</label>
              <Input
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                placeholder="Prazo médio de entrega, observações especiais..."
                className="h-9 rounded-xl"
              />
            </div>
          </div>

          <DialogFooter>
            <Button
              variant="outline"
              onClick={() => setOpenCreate(false)}
              disabled={submittingCreate}
              className="rounded-xl h-9"
            >
              Cancelar
            </Button>
            <Button
              onClick={handleCreate}
              disabled={submittingCreate}
              className="rounded-xl h-9 px-6"
            >
              {submittingCreate ? "Salvando..." : "Confirmar Cadastro"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Dialog: Delete Supplier */}
      <Dialog open={openDelete} onOpenChange={setOpenDelete}>
        <DialogContent className="sm:max-w-[400px]">
          <DialogHeader>
            <DialogTitle className="text-rose-500">Excluir Fornecedor</DialogTitle>
            <DialogDescription>
              Tem certeza que deseja excluir o fornecedor{" "}
              <span className="font-semibold text-foreground">
                {selectedSupplier?.name}
              </span>
              ? Esta ação não pode ser desfeita.
            </DialogDescription>
          </DialogHeader>

          <DialogFooter>
            <Button
              variant="outline"
              onClick={() => setOpenDelete(false)}
              disabled={submittingDelete}
              className="rounded-xl h-9"
            >
              Cancelar
            </Button>
            <Button
              onClick={handleDelete}
              disabled={submittingDelete}
              className="rounded-xl h-9 px-6 bg-rose-600 hover:bg-rose-700 text-white"
            >
              {submittingDelete ? "Excluindo..." : "Excluir Fornecedor"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
