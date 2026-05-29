export type FornecedorAddress = {
  cep: string;
  street: string;
  number: string;
  complement?: string;
  neighborhood?: string;
  city: string;
  state: string;
};

export type FornecedorContact = {
  name: string;
  phone: string;
  email?: string;
};

export type FornecedorFiscal = {
  razaoSocial: string;
  nomeFantasia?: string;
  cnpj: string; // somente dígitos
  ie?: string; // somente dígitos
  ieIsento?: boolean;
  im?: string; // inscrição municipal (somente dígitos)
  regimeTributario?: string;
};

export type FornecedorFinanceiro = {
  prazoPagamentoDias?: number;
  banco?: string;
  agencia?: string;
  conta?: string;
  pixChave?: string;
};

export type FornecedorData = {
  code: string;
  name: string;
  contact: FornecedorContact;
  address: FornecedorAddress;
  fiscal: FornecedorFiscal;
  financeiro?: FornecedorFinanceiro;
  tags: string[];
  notes?: string;
};
