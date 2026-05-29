import type { RegistryRecord } from "@/features/registry/adapters";
import type { FornecedorData } from "./types";

function isoDaysAgo(days: number) {
  const d = new Date();
  d.setDate(d.getDate() - days);
  return d.toISOString();
}

export const mockFornecedores: RegistryRecord<FornecedorData>[] = [
  {
    id: "for_1001",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(220),
    updatedAt: isoDaysAgo(4),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "Entrega padrão 7 dias.",
    audit: [{ id: "audit_for_1001", date: isoDaysAgo(220), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "1",
      name: "Ótica Distribuidora Sul",
      contact: { name: "Comercial", phone: "11999998888", email: "comercial@distribuidorasul.com" },
      address: {
        cep: "01310930",
        street: "Av. Paulista",
        number: "1578",
        complement: "Conj. 12",
        neighborhood: "Bela Vista",
        city: "São Paulo",
        state: "SP"
      },
      fiscal: {
        razaoSocial: "Ótica Distribuidora Sul Ltda",
        nomeFantasia: "Distribuidora Sul",
        cnpj: "12345678000199",
        ie: "110042490114",
        ieIsento: false,
        im: "",
        regimeTributario: "Simples Nacional"
      },
      financeiro: {
        prazoPagamentoDias: 28,
        banco: "Itaú",
        agencia: "1234",
        conta: "98765-0",
        pixChave: "financeiro@distribuidorasul.com"
      },
      tags: ["Principal"],
      notes: "Fornecedor estratégico."
    }
  },
  {
    id: "for_1002",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(110),
    updatedAt: isoDaysAgo(2),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Centro",
    notes: "IE isento.",
    audit: [{ id: "audit_for_1002", date: isoDaysAgo(110), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "2",
      name: "VisionLux Importadora",
      contact: { name: "Atendimento", phone: "21988887777", email: "atendimento@visionlux.com" },
      address: {
        cep: "20040002",
        street: "Rua do Ouvidor",
        number: "84",
        complement: "",
        neighborhood: "Centro",
        city: "Rio de Janeiro",
        state: "RJ"
      },
      fiscal: {
        razaoSocial: "VisionLux Importadora S.A.",
        nomeFantasia: "VisionLux",
        cnpj: "98765432000110",
        ie: "",
        ieIsento: true,
        im: "",
        regimeTributario: "Lucro Presumido"
      },
      financeiro: {
        prazoPagamentoDias: 14,
        banco: "Bradesco",
        agencia: "4321",
        conta: "12345-6",
        pixChave: "98765432000110"
      },
      tags: ["Importação"],
      notes: "Produtos premium com lead time variável."
    }
  }
];

export function getMockFornecedorRecordById(id: string) {
  return mockFornecedores.find((f) => f.id === id) ?? null;
}
