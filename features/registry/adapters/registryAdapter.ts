export type RegistryEntityStatus = "active" | "inactive" | "blocked";

export type RegistryAuditEntry = {
  id: string;
  date: string;
  userName: string;
  action: string;
  note?: string;
};

export type RegistryAttachment = {
  id: string;
  name: string;
  mimeType?: string;
  sizeBytes?: number;
  createdAt?: string;
  url?: string;
};

export type RegistryRecord<TData = any> = {
  id: string;
  version: number;
  status: RegistryEntityStatus;
  createdAt: string;
  updatedAt: string;
  createdBy?: string;
  updatedBy?: string;
  branchName?: string;
  notes?: string;
  audit: RegistryAuditEntry[];
  attachments: RegistryAttachment[];
  related?: unknown;
  data: TData;
};

export type RegistryListResponse<TData = any> = {
  items: RegistryRecord<TData>[];
  total: number;
  page: number;
  pageSize: number;
};

export type RegistryConflictError<TData = any> = {
  status: 409;
  message: string;
  current?: RegistryRecord<TData>;
};

function asError(err: unknown): Error {
  if (err instanceof Error) return err;
  return new Error("Erro inesperado");
}

async function throwErrorResponse(res: Response, defaultMessage: string): Promise<never> {
  const body = await res.json().catch(() => ({}));
  const msg = typeof body === "string" ? body : (body?.message || body?.error || `${defaultMessage}: ${res.status}`);
  throw new Error(msg);
}

export function createRegistryAdapter<TData = any>(
  entity: string,
  baseUrl = "",
  opts?: { headers?: Record<string, string> }
) {
  const base = `${baseUrl}/api/cadastros/${entity}`;
  const defaultHeaders = opts?.headers ?? {};

  return {
    async list(params?: {
      page?: number;
      pageSize?: number;
      q?: string;
      status?: RegistryEntityStatus;
    }): Promise<RegistryListResponse<TData>> {
      const url = new URL(base, typeof window !== "undefined" ? window.location.origin : "http://localhost");
      url.searchParams.set("page", String(params?.page ?? 1));
      url.searchParams.set("pageSize", String(params?.pageSize ?? 20));
      if (params?.q) url.searchParams.set("q", params.q);
      if (params?.status) url.searchParams.set("status", params.status);

      const res = await fetch(url.toString(), { headers: defaultHeaders });
      if (!res.ok) await throwErrorResponse(res, "Falha ao listar");
      return (await res.json()) as RegistryListResponse<TData>;
    },

    async getById(id: string): Promise<RegistryRecord<TData>> {
      const res = await fetch(`${base}/${id}`, { headers: defaultHeaders });
      if (res.status === 404) throw new Error("Não encontrado");
      if (!res.ok) await throwErrorResponse(res, "Falha ao buscar");
      return (await res.json()) as RegistryRecord<TData>;
    },

    async create(payload: {
      data: TData;
      status?: RegistryEntityStatus;
      createdBy?: string;
      branchName?: string;
      notes?: string;
    }): Promise<RegistryRecord<TData>> {
      const res = await fetch(base, {
        method: "POST",
        headers: { "Content-Type": "application/json", ...defaultHeaders },
        body: JSON.stringify(payload)
      });
      if (!res.ok) await throwErrorResponse(res, "Falha ao criar");
      return (await res.json()) as RegistryRecord<TData>;
    },

    async update(payload: {
      id: string;
      version: number;
      data: TData;
      status?: RegistryEntityStatus;
      notes?: string;
      branchName?: string;
      updatedBy?: string;
      auditNote?: string;
      changedFields?: string[];
    }): Promise<RegistryRecord<TData>> {
      const res = await fetch(`${base}/${payload.id}`, {
        method: "PATCH",
        headers: { "Content-Type": "application/json", ...defaultHeaders },
        body: JSON.stringify({
          version: payload.version,
          data: payload.data,
          status: payload.status,
          notes: payload.notes,
          branchName: payload.branchName,
          updatedBy: payload.updatedBy,
          auditNote: payload.auditNote,
          changedFields: payload.changedFields
        })
      });

      if (res.status === 409) {
        const body = await res.json().catch(() => ({}));
        const conflict: RegistryConflictError<TData> = {
          status: 409,
          message: body?.message ?? "Conflito de versão",
          current: body?.current
        };
        throw conflict;
      }

      if (!res.ok) await throwErrorResponse(res, "Falha ao atualizar");
      return (await res.json()) as RegistryRecord<TData>;
    },

    async remove(id: string): Promise<void> {
      const res = await fetch(`${base}/${id}`, { method: "DELETE", headers: defaultHeaders });
      if (res.status === 404) return;
      if (!res.ok) await throwErrorResponse(res, "Falha ao excluir");
    },

    async uploadAttachment(payload: {
      id: string;
      file: File;
      auditNote?: string;
    }): Promise<RegistryRecord<TData>> {
      const form = new FormData();
      form.set("file", payload.file);

      const res = await fetch(`${base}/${payload.id}/attachments`, {
        method: "POST",
        headers: defaultHeaders,
        body: form
      });
      if (!res.ok) await throwErrorResponse(res, "Falha ao enviar anexo");
      return (await res.json()) as RegistryRecord<TData>;
    },

    async downloadAttachment(url: string) {
      const res = await fetch(url);
      if (!res.ok) throw asError(res.statusText);
      return res.blob();
    }
  };
}

