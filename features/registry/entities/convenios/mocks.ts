import type { RegistryRecord } from "@/features/registry/adapters";
import type { ConvenioData } from "./types";

function isoDaysAgo(days: number) {
  const d = new Date();
  d.setDate(d.getDate() - days);
  return d.toISOString();
}

export const mockConvenios: RegistryRecord<ConvenioData>[] = [
  {
    id: "con_1001",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(500),
    updatedAt: isoDaysAgo(6),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "Repasse em 30 dias.",
    audit: [{ id: "audit_con_1001", date: isoDaysAgo(500), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "1",
      name: "Convênio Bem Viver",
      phone: "1132221100",
      email: "relacionamento@bemviver.com",
      contact: { name: "Relacionamento", phone: "1132221100", email: "relacionamento@bemviver.com" },
      address: {
        cep: "01001000",
        street: "Praça da Sé",
        number: "100",
        complement: "",
        neighborhood: "Sé",
        city: "São Paulo",
        state: "SP"
      },
      tags: ["Ativo"],
      notes: ""
    }
  },
  {
    id: "con_1002",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(220),
    updatedAt: isoDaysAgo(1),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Centro",
    notes: "Autorização obrigatória para lentes especiais.",
    audit: [{ id: "audit_con_1002", date: isoDaysAgo(220), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "2",
      name: "Convênio Saúde+",
      phone: "21911112222",
      email: "",
      contact: { name: "", phone: "", email: "" },
      address: {
        cep: "",
        street: "",
        number: "",
        complement: "",
        neighborhood: "",
        city: "",
        state: ""
      },
      tags: ["Regras"],
      notes: ""
    }
  }
];

export function getMockConvenioRecordById(id: string) {
  return mockConvenios.find((m) => m.id === id) ?? null;
}
