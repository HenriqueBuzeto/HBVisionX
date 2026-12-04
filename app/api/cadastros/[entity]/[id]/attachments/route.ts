import fs from "node:fs/promises";
import path from "node:path";
import { randomUUID } from "node:crypto";
import { NextResponse } from "next/server";
import { mapCadastroEntityToBackendPath } from "@/lib/cadastros/entityBackendMap";
import { fetchBackendRaw } from "@/app/api/_proxy/backendFetch";
import {
  addAttachmentToRecord,
  buildFileSlug,
  resolveEntityRecordUrl,
  sanitizeEntity,
  getUploadFilePath
} from "../../../../_registry/storage";

export async function POST(request: Request, context: { params: Promise<{ entity: string; id: string }> }) {
  const params = await context.params;
  try {
    const entity = sanitizeEntity(params.entity);

    const backendPath = mapCadastroEntityToBackendPath(entity);
    if (backendPath) {
      const formData = await request.formData();
      try {
        const { res, payload } = await fetchBackendRaw({
          path: `${backendPath}/${encodeURIComponent(params.id)}/attachments`,
          method: "POST",
          body: formData as any
        });

        if (res.ok) {
          const data = (payload as any)?.data ?? payload;
          return NextResponse.json(data, { status: 200 });
        }

        if (res.status !== 404) {
          return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
        }
      } catch {
        // fallback to legacy implementation
      }
    }

    const formData = await request.formData();
    const file = formData.get("file") as unknown as File | null;

    if (!file) {
      return NextResponse.json({ message: "Campo `file` Ã© obrigatÃ³rio." }, { status: 400 });
    }

    const fileId = randomUUID();
    const safeName = (file.name || "arquivo").replace(/[^\w.\-]+/g, "_");
    const slug = buildFileSlug([entity, params.id, fileId, safeName]);

    const uploadPath = getUploadFilePath(slug);
    await fs.mkdir(path.dirname(uploadPath), { recursive: true });
    const bytes = Buffer.from(await file.arrayBuffer());
    await fs.writeFile(uploadPath, bytes);

    const attachment = {
      id: fileId,
      name: file.name,
      mimeType: file.type,
      sizeBytes: file.size,
      createdAt: new Date().toISOString(),
      url: resolveEntityRecordUrl(slug)
    };

    const updated = await addAttachmentToRecord({
      entity,
      id: params.id,
      attachment,
      updatedBy: "Sistema",
      auditNote: `Upload de anexo: ${file.name}`
    });

    return NextResponse.json(updated, { status: 200 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

