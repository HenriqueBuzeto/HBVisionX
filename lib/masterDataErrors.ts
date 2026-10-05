export interface BackendErrorResponse {
  code?: string;
  message?: string;
  status?: number;
  currentVersion?: number;
  providedVersion?: number;
}

export const ERROR_MAPPINGS: Record<string, string> = {
  MASTER_DATA_ALREADY_EXISTS: "Já existe um registro cadastrado com esse identificador ou nome neste tenant.",
  MASTER_DATA_IN_USE: "Este cadastro já está sendo utilizado e não pode ser excluído. Inative-o para impedir novos vínculos sem perder o histórico.",
  CONCURRENCY_CONFLICT: "Este cadastro foi alterado por outro usuário. Recarregue os dados para visualizar a versão mais recente.",
  INVALID_TAXONOMY_PARENT: "Hierarquia de taxonomia comercial inválida. Categorias exigem Grupo pai e Subgrupos exigem Categoria pai.",
  MODEL_DOES_NOT_BELONG_TO_BRAND: "O modelo selecionado não pertence à marca indicada.",
  LENS_LINE_DOES_NOT_BELONG_TO_MANUFACTURER: "A linha de lente informada não pertence ao fabricante selecionado.",
  CANNOT_INACTIVATE_ROOT_WITH_ACTIVE_CHILDREN: "Não é possível inativar este nó pois existem elementos filhos ativos associados a ele.",
  DUPLICATE_NAME: "Nome já cadastrado.",
  VALIDATION_ERROR: "Dados inválidos fornecidos no formulário.",
  FORBIDDEN: "Você não tem permissão para realizar esta operação.",
  UNAUTHORIZED: "Sessão expirada ou não autenticada."
};

export function getFriendlyErrorMessage(err: unknown, fallbackMessage = "Ocorreu um erro ao processar a operação."): string {
  if (!err) return fallbackMessage;

  const errorObj = err as any;
  const code: string | undefined = errorObj?.code || errorObj?.data?.code;
  const message: string | undefined = errorObj?.message || errorObj?.data?.message;

  if (code && ERROR_MAPPINGS[code]) {
    return ERROR_MAPPINGS[code];
  }

  if (message && !message.includes("status code") && !message.includes("PostgresException") && !message.includes("SQL")) {
    return message;
  }

  return fallbackMessage;
}
