import { NextRequest, NextResponse } from "next/server";
import { fetchBackendRaw } from "@/app/api/_proxy/backendFetch";
import { sanitizeEntity, addAttachmentToRecord, buildFileSlug, resolveEntityRecordUrl, getUploadFilePath } from "@/app/api/_registry/storage";
import fs from "node:fs/promises";
import path from "node:path";
import { randomUUID } from "node:crypto";

export async function POST(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const productId = params.id;
    if (!productId) {
      return NextResponse.json({ message: "ID do produto invÃ¡lido" }, { status: 400 });
    }

    const formData = await request.formData();
    const file = formData.get("file") as unknown as File | null;
    if (!file) {
      return NextResponse.json({ message: "Campo `file` Ã© obrigatÃ³rio." }, { status: 400 });
    }

    // Try backend proxy if available
    try {
      const { res, payload } = await fetchBackendRaw({
        path: `/products/${encodeURIComponent(productId)}/attachments`,
        method: "POST",
        body: formData as any,
        requestHeaders: request.headers
      });

      if (res.ok) {
        const data = (payload as any)?.data ?? payload;
        return NextResponse.json(data, { status: 200 });
      }

      if (res.status !== 404 && res.status !== 405) {
        return NextResponse.json(payload ?? { message: "Erro no upload" }, { status: res.status });
      }
    } catch {
      // fallback to registry storage
    }

    // Fallback registry storage
    const fileId = randomUUID();
    const safeName = (file.name || "arquivo").replace(/[^\w.\-]+/g, "_");
    const slug = buildFileSlug(["produtos", productId, fileId, safeName]);

    const uploadPath = getUploadFilePath(slug);
    await fs.mkdir(path.dirname(uploadPath), { recursive: true });
    const bytes = Buffer.from(await file.arrayBuffer());
    await fs.writeFile(uploadPath, bytes);

    const attachment = {
      id: fileId,
      name: file.name,
      mimeType: file.type || "application/octet-stream",
      sizeBytes: file.size,
      createdAt: new Date().toISOString(),
      url: resolveEntityRecordUrl(slug)
    };

    const updated = await addAttachmentToRecord({
      entity: "produtos",
      id: productId,
      attachment,
      updatedBy: "Sistema",
      auditNote: `Upload de anexo: ${file.name}`
    });

    return NextResponse.json(updated, { status: 200 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno no upload" }, { status: 400 });
  }
}
