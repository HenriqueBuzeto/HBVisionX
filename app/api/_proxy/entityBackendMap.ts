const entityBackendMap: Record<string, string> = {
  clientes: "/customers",
  produtos: "/catalog/products",
  medicos: "/doctors",
  fornecedores: "/suppliers",
  laboratorios: "/catalog/laboratories",
  convenios: "/api/conventions",
  usuarios: "/users",
};

export function mapCadastroEntityToBackendPath(entity: string) {
  const key = String(entity ?? "").trim().toLowerCase();
  return entityBackendMap[key] ?? null;
}
