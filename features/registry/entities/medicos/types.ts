export type MedicoAddress = {
  cep?: string;
  street?: string;
  number?: string;
  complement?: string;
  neighborhood?: string;
  city?: string;
  state?: string;
};

export type MedicoData = {
  code: string;
  name: string;
  crm: string;
  crmUf: string;
  specialty: string;
  phone: string; // somente dígitos
  cpf?: string; // somente dígitos
  email?: string;
  address?: MedicoAddress;
  tags: string[];
  notes?: string;
};
