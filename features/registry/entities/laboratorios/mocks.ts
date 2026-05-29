import type { RegistryRecord } from "@/features/registry/adapters";
import type { LaboratorioData } from "./types";

function isoDaysAgo(days: number) {
  const d = new Date();
  d.setDate(d.getDate() - days);
  return d.toISOString();
}

export const mockLaboratorios: RegistryRecord<LaboratorioData>[] = [
  {
    id: "lab_1001",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(250),
    updatedAt: isoDaysAgo(2),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "Prazo padrão 7-10 dias.",
    audit: [{ id: "audit_lab_1001", date: isoDaysAgo(250), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "1",
      name: "Lab Vision Prime",
      phone: "1133332222",
      email: "contato@visionprime.com",
      contact: { name: "Comercial", phone: "11999990000", email: "comercial@visionprime.com" },
      address: {
        cep: "04001000",
        street: "Rua Vergueiro",
        number: "1500",
        complement: "",
        neighborhood: "Vila Mariana",
        city: "São Paulo",
        state: "SP"
      },
      tags: ["Premium"],
      notes: ""
    }
  },
  {
    id: "lab_1002",
    version: 1,
    status: "inactive",
    createdAt: isoDaysAgo(400),
    updatedAt: isoDaysAgo(30),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Centro",
    notes: "Sem atendimento no momento.",
    audit: [{ id: "audit_lab_1002", date: isoDaysAgo(400), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "2",
      name: "Laboratório Óptico Alfa",
      phone: "21944443333",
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
      tags: [],
      notes: ""
    }
  }
];

export function getMockLaboratorioRecordById(id: string) {
  return mockLaboratorios.find((m) => m.id === id) ?? null;
}
