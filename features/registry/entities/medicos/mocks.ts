import type { RegistryRecord } from "@/features/registry/adapters";
import type { MedicoData } from "./types";

function isoDaysAgo(days: number) {
  const d = new Date();
  d.setDate(d.getDate() - days);
  return d.toISOString();
}

export const mockMedicos: RegistryRecord<MedicoData>[] = [
  {
    id: "med_1001",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(300),
    updatedAt: isoDaysAgo(3),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "Atende principalmente em SP capital.",
    audit: [{ id: "audit_med_1001", date: isoDaysAgo(300), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "1",
      name: "Dr. Paulo Ribeiro",
      crm: "123456",
      crmUf: "SP",
      specialty: "Oftalmologia",
      phone: "11988887777",
      cpf: "",
      email: "paulo.ribeiro@clinica.com",
      address: {
        cep: "01310930",
        street: "Av. Paulista",
        number: "1000",
        complement: "",
        neighborhood: "Bela Vista",
        city: "São Paulo",
        state: "SP"
      },
      tags: ["Parceiro"],
      notes: "Encaminha pacientes para lentes premium."
    }
  },
  {
    id: "med_1002",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(180),
    updatedAt: isoDaysAgo(9),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Centro",
    notes: "Preferência por contato via WhatsApp.",
    audit: [{ id: "audit_med_1002", date: isoDaysAgo(180), userName: "Sistema", action: "CREATE" }],
    attachments: [],
    related: null,
    data: {
      code: "2",
      name: "Dra. Marina Alves",
      crm: "98765",
      crmUf: "RJ",
      specialty: "Retina e Vítreo",
      phone: "21977776666",
      cpf: "",
      email: "",
      address: {
        cep: "20040002",
        street: "Rua do Ouvidor",
        number: "85",
        complement: "",
        neighborhood: "Centro",
        city: "Rio de Janeiro",
        state: "RJ"
      },
      tags: [],
      notes: ""
    }
  }
];

export function getMockMedicoRecordById(id: string) {
  return mockMedicos.find((m) => m.id === id) ?? null;
}
