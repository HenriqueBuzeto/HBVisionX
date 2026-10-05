const entityBackendMap: Record<string, string> = {
  clientes: "/customers",
  produtos: "/catalog/products",
  medicos: "/doctors",
  fornecedores: "/suppliers",
  laboratorios: "/catalog/laboratories",
  convenios: "/insurances",
  usuarios: "/users",
};

export function mapCadastroEntityToBackendPath(entity: string) {
  const key = String(entity ?? "").trim().toLowerCase();
  return entityBackendMap[key] ?? null;
}
