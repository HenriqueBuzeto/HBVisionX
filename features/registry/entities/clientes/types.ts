export type ClienteGender = "feminino" | "masculino" | "outro";

export type ClienteAddress = {
  cep: string;
  street: string;
  number: string;
  complement?: string;
  neighborhood?: string;
  city: string;
  state: string;
};

export type ClienteContact = {
  name: string;
  phone: string; // somente dígitos
  email?: string;
};

export type ClienteTipo = "pf" | "pj" | "vip";
export type ClienteConvenio = string | null;

export type ClienteData = {
  code: string;
  name: string;
  document: string; // somente dígitos (CPF/CNPJ)
  rg?: string; // somente dígitos (PF)
  ie?: string; // Inscrição Estadual (PJ) - pode ser vazia quando isento
  ieIsento?: boolean;
  contact: ClienteContact;
  address: ClienteAddress;
  gender?: ClienteGender;
  birthDate?: string;
  tags: string[];
  notes?: string;
  /** Data ISO da última compra (para exibição) */
  lastPurchase?: string;
  /** Nome do convênio, se houver */
  convenio?: ClienteConvenio;
  /** Tipo de cliente */
  tipo?: ClienteTipo;
};

