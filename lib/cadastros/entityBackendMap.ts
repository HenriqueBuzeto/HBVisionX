export type CadastroEntity =
  | "clientes"
  | "produtos"
  | "medicos"
  | "fornecedores"
  | "laboratorios"
  | "convenios"
  | "usuarios"
  | "funcionarios"
  | "empresas"
  | "filiais"
  | "categorias"
  | "marcas"
  | "colecoes"
  | "tabelas-preco"
  | "servicos"
  | "variacoes-produto"
  | "armacoes"
  | "lentes"
  | "tratamentos"
  | "materiais"
  | "cores"
  | "tipos-lentes";

const MAP: Partial<Record<string, string>> = {
  clientes: "/customers",
  produtos: "/products",
  medicos: "/doctors",
  fornecedores: "/suppliers",
  laboratorios: "/labs",
  convenios: "/agreements",
  usuarios: "/users",
  empresas: "/companies",
  filiais: "/branches"
};

export function mapCadastroEntityToBackendPath(entity: string): string | null {
  const key = String(entity ?? "").trim().toLowerCase();
  return MAP[key] ?? null;
}
