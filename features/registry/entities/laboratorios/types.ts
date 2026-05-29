export type LaboratorioAddress = {
  cep?: string;
  street?: string;
  number?: string;
  complement?: string;
  neighborhood?: string;
  city?: string;
  state?: string;
};

export type LaboratorioContact = {
  name?: string;
  phone?: string; // somente dígitos
  email?: string;
};

export type LaboratorioData = {
  code: string;
  name: string;
  phone: string; // somente dígitos
  email?: string;
  contact?: LaboratorioContact;
  address?: LaboratorioAddress;
  tags: string[];
  notes?: string;
};
