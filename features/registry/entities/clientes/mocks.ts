import type { RegistryRecord, RegistryEntityStatus } from "@/features/registry/adapters";
import type { ClienteData } from "./types";

function isoDaysAgo(days: number) {
  const d = new Date();
  d.setDate(d.getDate() - days);
  return d.toISOString();
}

const audit = (action: string, suffix: string) => [
  {
    id: `audit_${action}_${suffix}`,
    date: isoDaysAgo(3),
    userName: "Sistema",
    action
  }
];

export const mockClientes: RegistryRecord<ClienteData>[] = [
  {
    id: "cli_1001",
    version: 1,
    status: "active" satisfies RegistryEntityStatus,
    createdAt: isoDaysAgo(365),
    updatedAt: isoDaysAgo(2),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "Cliente prefere contato por WhatsApp.",
    audit: audit("CREATE", "1001"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1001",
      name: "Maria Aparecida Souza",
      document: "12345678901",
      rg: "335551112",
      contact: { name: "Maria Aparecida", phone: "11987654321", email: "maria.souza@email.com" },
      address: {
        cep: "01310930",
        street: "Av. Paulista",
        number: "1578",
        complement: "Conj. 42",
        neighborhood: "Bela Vista",
        city: "São Paulo",
        state: "SP"
      },
      gender: "feminino",
      birthDate: "1989-04-15",
      tags: ["VIP", "Óculos de grau"],
      lastPurchase: isoDaysAgo(2),
      convenio: "Unimed",
      tipo: "vip"
    }
  },
  {
    id: "cli_1002",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(180),
    updatedAt: isoDaysAgo(1),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Centro",
    notes: "Possui histórico de lentes antirreflexo.",
    audit: audit("CREATE", "1002"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1002",
      name: "João Pedro Martins",
      document: "98765432100",
      rg: "449998887",
      contact: { name: "João Pedro", phone: "21976543210", email: "joao.martins@email.com" },
      address: {
        cep: "20040002",
        street: "Rua do Ouvidor",
        number: "84",
        complement: "",
        neighborhood: "Centro",
        city: "Rio de Janeiro",
        state: "RJ"
      },
      gender: "masculino",
      birthDate: "1977-10-01",
      tags: ["Retorno 30d"],
      lastPurchase: isoDaysAgo(1),
      convenio: null,
      tipo: "pf"
    }
  },
  {
    id: "cli_1003",
    version: 1,
    status: "inactive",
    createdAt: isoDaysAgo(400),
    updatedAt: isoDaysAgo(20),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "",
    audit: audit("CREATE", "1003"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1003",
      name: "Carla Nogueira Lima",
      document: "12345678000199",
      ie: "0623079040081",
      ieIsento: false,
      contact: { name: "Carla Nogueira", phone: "31999998888", email: "carla.lima@email.com" },
      address: {
        cep: "30130010",
        street: "Av. Afonso Pena",
        number: "1200",
        complement: "Sala 903",
        neighborhood: "Centro",
        city: "Belo Horizonte",
        state: "MG"
      },
      gender: "feminino",
      birthDate: "1992-02-08",
      tags: [],
      lastPurchase: isoDaysAgo(45),
      convenio: "Amil",
      tipo: "pj"
    }
  },
  {
    id: "cli_1004",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(90),
    updatedAt: isoDaysAgo(5),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Sul",
    notes: "Novo cliente, primeira compra recente.",
    audit: audit("CREATE", "1004"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1004",
      name: "Roberto Silva Santos",
      document: "11223344556",
      rg: "221234567",
      contact: { name: "Roberto Silva", phone: "11999887766", email: "roberto.santos@email.com" },
      address: {
        cep: "04543011",
        street: "Rua Funchal",
        number: "500",
        complement: "Apto 121",
        neighborhood: "Vila Olímpia",
        city: "São Paulo",
        state: "SP"
      },
      gender: "masculino",
      birthDate: "1985-11-20",
      tags: ["Novo"],
      lastPurchase: isoDaysAgo(5),
      convenio: "Bradesco Saúde",
      tipo: "pf"
    }
  },
  {
    id: "cli_1005",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(60),
    updatedAt: isoDaysAgo(12),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "Retorno agendado para revisão.",
    audit: audit("CREATE", "1005"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1005",
      name: "Fernanda Costa Oliveira",
      document: "55667788990",
      contact: { name: "Fernanda Costa", phone: "21988776655", email: "fernanda.oliveira@email.com" },
      address: {
        cep: "22041080",
        street: "Av. Nossa Senhora de Copacabana",
        number: "1205",
        complement: "",
        neighborhood: "Copacabana",
        city: "Rio de Janeiro",
        state: "RJ"
      },
      gender: "feminino",
      birthDate: "1990-07-03",
      tags: ["Retorno 30d"],
      lastPurchase: isoDaysAgo(12),
      convenio: null,
      tipo: "pf"
    }
  },
  {
    id: "cli_1006",
    version: 1,
    status: "blocked",
    createdAt: isoDaysAgo(200),
    updatedAt: isoDaysAgo(60),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Centro",
    notes: "Bloqueado por inadimplência.",
    audit: audit("CREATE", "1006"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1006",
      name: "Lucas Mendes Ferreira",
      document: "99887766554",
      contact: { name: "Lucas Mendes", phone: "31977665544", email: "lucas.ferreira@email.com" },
      address: {
        cep: "30130100",
        street: "Rua da Bahia",
        number: "2000",
        complement: "Sala 501",
        neighborhood: "Centro",
        city: "Belo Horizonte",
        state: "MG"
      },
      gender: "masculino",
      birthDate: "1982-03-15",
      tags: [],
      lastPurchase: isoDaysAgo(90),
      convenio: "SulAmérica",
      tipo: "pf"
    }
  },
  {
    id: "cli_1007",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(25),
    updatedAt: isoDaysAgo(3),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Unidade Sul",
    notes: "",
    audit: audit("CREATE", "1007"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1007",
      name: "Patricia Almeida Rocha",
      document: "44332211001",
      contact: { name: "Patricia Almeida", phone: "11966554433", email: "patricia.rocha@email.com" },
      address: {
        cep: "01310100",
        street: "Av. Paulista",
        number: "2000",
        complement: "",
        neighborhood: "Bela Vista",
        city: "São Paulo",
        state: "SP"
      },
      gender: "feminino",
      birthDate: "1975-09-28",
      tags: ["VIP", "Novo"],
      lastPurchase: isoDaysAgo(3),
      convenio: "Unimed",
      tipo: "vip"
    }
  },
  {
    id: "cli_1008",
    version: 1,
    status: "active",
    createdAt: isoDaysAgo(120),
    updatedAt: isoDaysAgo(8),
    createdBy: "Sistema",
    updatedBy: "Sistema",
    branchName: "Matriz",
    notes: "Cliente corporativo.",
    audit: audit("CREATE", "1008"),
    attachments: [],
    related: null,
    data: {
      code: "CLI-1008",
      name: "Ótica Visão Ltda",
      document: "12345678000188",
      ie: "",
      ieIsento: true,
      contact: { name: "Contato Comercial", phone: "11955443322", email: "contato@oticavisao.com.br" },
      address: {
        cep: "01309000",
        street: "Rua Augusta",
        number: "1500",
        complement: "Sala 10",
        neighborhood: "Consolação",
        city: "São Paulo",
        state: "SP"
      },
      tags: [],
      lastPurchase: isoDaysAgo(8),
      convenio: null,
      tipo: "pj"
    }
  }
];

export function getMockClienteRecordById(id: string) {
  return mockClientes.find((c) => c.id === id) ?? null;
}
