import { NextRequest, NextResponse } from "next/server";
import { fetchBackendRaw } from "@/app/api/_proxy/backendFetch";
import { readEntityFile, writeEntityFile, createAuditEntry } from "@/app/api/_registry/storage";

export async function DELETE(request: NextRequest, context: { params: Promise<{ id: string; attachmentId: string }> }) {
  const params = await context.params;
  try {
    const { id: productId, attachmentId } = params;
    if (!productId || !attachmentId) {
      return NextResponse.json({ message: "ParÃ¢metros invÃ¡lidos" }, { status: 400 });
    }

    // Try backend proxy if available
    try {
      const { res, payload } = await fetchBackendRaw({
        path: `/products/${encodeURIComponent(productId)}/attachments/${encodeURIComponent(attachmentId)}`,
        method: "DELETE",
        requestHeaders: request.headers
      });

      if (res.ok) {
        return NextResponse.json({ success: true }, { status: 200 });
      }

      if (res.status !== 404 && res.status !== 405) {
        return NextResponse.json(payload ?? { message: "Erro ao desvincular anexo" }, { status: res.status });
      }
    } catch {
      // fallback
    }

    // Fallback registry storage
    const store = await readEntityFile("produtos");
    const current = store.items[productId];
    if (!current) {
      return NextResponse.json({ message: "Produto nÃ£o encontrado" }, { status: 404 });
    }

    const removedAttachment = (current.attachments || []).find((a: any) => a.id === attachmentId);
    const updatedAttachments = (current.attachments || []).filter((a: any) => a.id !== attachmentId);

    const next = {
      ...current,
      version: current.version + 1,
      updatedAt: new Date().toISOString(),
      attachments: updatedAttachments,
      audit: [
        ...current.audit,
        createAuditEntry({
          action: "ATTACHMENT_DELETE",
          userName: "Sistema",
          note: removedAttachment ? `RemoÃ§Ã£o do anexo: ${removedAttachment.name}` : "Anexo removido"
        })
      ]
    };

    store.items[productId] = next;
    await writeEntityFile("produtos", store);

    return NextResponse.json(next, { status: 200 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno" }, { status: 400 });
  }
}
