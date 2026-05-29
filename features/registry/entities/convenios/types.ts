export type ConvenioAddress = {
  cep?: string;
  street?: string;
  number?: string;
  complement?: string;
  neighborhood?: string;
  city?: string;
  state?: string;
};

export type ConvenioContact = {
  name?: string;
  phone?: string; // somente dígitos
  email?: string;
};

export type ConvenioData = {
  code: string;
  name: string;
  phone: string; // somente dígitos
  email?: string;
  contact?: ConvenioContact;
  address?: ConvenioAddress;
  tags: string[];
  notes?: string;
};
