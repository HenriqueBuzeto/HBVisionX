"use client";

import React, { useState, useMemo, useRef } from "react";
import type { RegistryAttachment } from "@/features/registry/adapters";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import {
  Image as ImageIcon,
  FileText,
  UploadCloud,
  Trash2,
  ExternalLink,
  Download,
  AlertCircle,
  FileSpreadsheet,
  File,
  Eye
} from "lucide-react";
import { toast } from "sonner";

export interface ProductMediaPanelProps {
  productId: string;
  attachments: RegistryAttachment[];
  canUpload?: boolean;
  canDelete?: boolean;
  onRefresh?: () => Promise<void> | void;
}

function formatBytes(bytes?: number): string {
  if (!bytes || bytes <= 0) return "—";
  const k = 1024;
  const sizes = ["B", "KB", "MB", "GB"];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return `${parseFloat((bytes / Math.pow(k, i)).toFixed(1))} ${sizes[i]}`;
}

function isImageMime(mimeType?: string, fileName?: string): boolean {
  if (mimeType && mimeType.startsWith("image/")) return true;
  if (!fileName) return false;
  const ext = fileName.toLowerCase().split(".").pop();
  return ["jpg", "jpeg", "png", "webp", "gif", "svg"].includes(ext || "");
}

export function ProductMediaPanel({
  productId,
  attachments = [],
  canUpload = true,
  canDelete = true,
  onRefresh
}: ProductMediaPanelProps) {
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [isUploading, setIsUploading] = useState(false);
  const [attachmentToDelete, setAttachmentToDelete] = useState<RegistryAttachment | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const [previewImage, setPreviewImage] = useState<RegistryAttachment | null>(null);

  // Group into Images and Documents
  const { images, documents } = useMemo(() => {
    const imgList: RegistryAttachment[] = [];
    const docList: RegistryAttachment[] = [];

    attachments.forEach((att) => {
      if (isImageMime(att.mimeType, att.name)) {
        imgList.push(att);
      } else {
        docList.push(att);
      }
    });

    return { images: imgList, documents: docList };
  }, [attachments]);

  const handleFileChange = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    // Early validation (15MB limit)
    const MAX_SIZE = 15 * 1024 * 1024;
    if (file.size > MAX_SIZE) {
      toast.error("Arquivo excede o limite máximo permitido de 15MB.");
      if (fileInputRef.current) fileInputRef.current.value = "";
      return;
    }

    try {
      setIsUploading(true);
      const formData = new FormData();
      formData.append("file", file);

      const res = await fetch(`/api/cadastros/produtos/${encodeURIComponent(productId)}/attachments`, {
        method: "POST",
        body: formData
      });

      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || `Erro ${res.status} ao enviar arquivo.`);
      }

      toast.success(`Arquivo "${file.name}" enviado com sucesso!`);
      if (onRefresh) await onRefresh();
    } catch (err: any) {
      toast.error(err.message || "Falha ao realizar upload do arquivo.");
    } finally {
      setIsUploading(false);
      if (fileInputRef.current) fileInputRef.current.value = "";
    }
  };

  const handleDeleteAttachment = async () => {
    if (!attachmentToDelete) return;
    try {
      setIsDeleting(true);
      const res = await fetch(
        `/api/cadastros/produtos/${encodeURIComponent(productId)}/attachments/${encodeURIComponent(attachmentToDelete.id)}`,
        { method: "DELETE" }
      );

      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || `Erro ${res.status} ao remover arquivo.`);
      }

      toast.success("Arquivo removido com sucesso!");
      setAttachmentToDelete(null);
      if (onRefresh) await onRefresh();
    } catch (err: any) {
      toast.error(err.message || "Falha ao remover arquivo.");
    } finally {
      setIsDeleting(false);
    }
  };

  return (
    <div className="space-y-5">
      {/* Top Action Bar */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 border-b border-border/60 pb-3">
        <div>
          <h3 className="text-sm font-semibold text-foreground">
            Mídias e Arquivos Anexos
          </h3>
          <p className="text-xs text-muted-foreground mt-0.5">
            Fotos de vitrine, catálogos técnicos, manuais ou notas de homologação.
          </p>
        </div>

        {canUpload ? (
          <div>
            <input
              ref={fileInputRef}
              type="file"
              className="hidden"
              onChange={handleFileChange}
              accept="image/*,application/pdf,.doc,.docx,.xls,.xlsx,.txt"
            />
            <Button
              size="sm"
              className="h-8 gap-1.5 text-xs rounded-lg"
              disabled={isUploading}
              onClick={() => fileInputRef.current?.click()}
              type="button"
            >
              <UploadCloud className="h-3.5 w-3.5" />
              {isUploading ? "Enviando..." : "Adicionar arquivo"}
            </Button>
          </div>
        ) : null}
      </div>

      {/* Empty State */}
      {attachments.length === 0 ? (
        <div className="rounded-xl border border-dashed border-border/80 bg-muted/10 p-8 text-center">
          <ImageIcon className="mx-auto h-8 w-8 text-muted-foreground/40 mb-2" />
          <h4 className="text-sm font-medium text-foreground">
            Nenhuma mídia ou arquivo vinculado a este produto.
          </h4>
          <p className="text-xs text-muted-foreground mt-1 max-w-sm mx-auto">
            Faça upload de fotos para exibição no catálogo ou anexe laudos técnicos em PDF.
          </p>
          {canUpload ? (
            <Button
              variant="outline"
              size="sm"
              className="mt-3 text-xs"
              onClick={() => fileInputRef.current?.click()}
            >
              Selecionar primeiro arquivo
            </Button>
          ) : null}
        </div>
      ) : null}

      {/* Section 1: Compact Images Gallery */}
      {images.length > 0 ? (
        <div className="space-y-2">
          <div className="flex items-center gap-1.5 text-xs font-semibold text-foreground uppercase tracking-wider">
            <ImageIcon className="h-3.5 w-3.5 text-muted-foreground" />
            <span>Imagens ({images.length})</span>
          </div>

          <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6 gap-3">
            {images.map((img) => (
              <div
                key={img.id}
                className="group relative rounded-xl border border-border/80 bg-card overflow-hidden shadow-sm hover:border-primary/50 transition-all flex flex-col"
              >
                {/* Thumbnail Container */}
                <div className="relative aspect-square w-full bg-muted/30 overflow-hidden flex items-center justify-center">
                  {img.url ? (
                    // eslint-disable-next-line @next/next/no-img-element
                    <img
                      src={img.url}
                      alt={img.name}
                      className="h-full w-full object-cover object-center group-hover:scale-105 transition-transform duration-200"
                    />
                  ) : (
                    <ImageIcon className="h-8 w-8 text-muted-foreground/40" />
                  )}

                  {/* Hover Quick Overlay Actions */}
                  <div className="absolute inset-0 bg-black/40 opacity-0 group-hover:opacity-100 transition-opacity flex items-center justify-center gap-1.5">
                    {img.url ? (
                      <button
                        type="button"
                        onClick={() => setPreviewImage(img)}
                        className="p-1.5 rounded-lg bg-white/80 text-foreground hover:bg-white transition-colors"
                        title="Ampliar visualização"
                      >
                        <Eye className="h-3.5 w-3.5" />
                      </button>
                    ) : null}
                    {img.url ? (
                      <a
                        href={img.url}
                        target="_blank"
                        rel="noreferrer"
                        className="p-1.5 rounded-lg bg-white/80 text-foreground hover:bg-white transition-colors"
                        title="Abrir em nova aba"
                      >
                        <ExternalLink className="h-3.5 w-3.5" />
                      </a>
                    ) : null}
                    {canDelete ? (
                      <button
                        type="button"
                        onClick={() => setAttachmentToDelete(img)}
                        className="p-1.5 rounded-lg bg-rose-600/90 text-white hover:bg-rose-600 transition-colors"
                        title="Excluir imagem"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    ) : null}
                  </div>
                </div>

                {/* Metadata caption */}
                <div className="p-2 text-[11px] space-y-0.5 border-t border-border/40">
                  <p className="font-medium text-foreground truncate" title={img.name}>
                    {img.name}
                  </p>
                  <p className="text-[10px] text-muted-foreground">
                    {formatBytes(img.sizeBytes)}
                  </p>
                </div>
              </div>
            ))}
          </div>
        </div>
      ) : null}

      {/* Section 2: Compact Documents Table */}
      {documents.length > 0 ? (
        <div className="space-y-2 pt-2">
          <div className="flex items-center gap-1.5 text-xs font-semibold text-foreground uppercase tracking-wider">
            <FileText className="h-3.5 w-3.5 text-muted-foreground" />
            <span>Documentos e Arquivos Técnicos ({documents.length})</span>
          </div>

          <div className="rounded-xl border border-border bg-card shadow-sm overflow-hidden">
            <div className="overflow-x-auto">
              <table className="w-full text-xs">
                <thead>
                  <tr className="border-b border-border/60 bg-muted/20 text-[10px] font-bold uppercase tracking-wider text-muted-foreground text-left">
                    <th className="py-2.5 px-4">Nome do Arquivo</th>
                    <th className="py-2.5 px-4">Tipo / Formato</th>
                    <th className="py-2.5 px-4 text-right">Tamanho</th>
                    <th className="py-2.5 px-4 text-right">Data de Envio</th>
                    <th className="py-2.5 px-4 text-right">Ações</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border/40">
                  {documents.map((doc) => (
                    <tr key={doc.id} className="hover:bg-muted/10 transition-colors">
                      <td className="py-2.5 px-4 font-medium text-foreground">
                        <div className="flex items-center gap-2">
                          <FileText className="h-4 w-4 shrink-0 text-muted-foreground" />
                          <span className="truncate max-w-[240px] sm:max-w-[360px]" title={doc.name}>
                            {doc.name}
                          </span>
                        </div>
                      </td>
                      <td className="py-2.5 px-4 font-mono text-[11px] text-muted-foreground">
                        {doc.mimeType || "—"}
                      </td>
                      <td className="py-2.5 px-4 text-right text-muted-foreground font-mono text-[11px]">
                        {formatBytes(doc.sizeBytes)}
                      </td>
                      <td className="py-2.5 px-4 text-right text-muted-foreground text-[11px]">
                        {doc.createdAt ? new Date(doc.createdAt).toLocaleDateString("pt-BR") : "—"}
                      </td>
                      <td className="py-2.5 px-4 text-right">
                        <div className="flex items-center justify-end gap-1.5">
                          {doc.url ? (
                            <a
                              href={doc.url}
                              target="_blank"
                              rel="noreferrer"
                              className="inline-flex items-center justify-center h-7 w-7 rounded-lg text-muted-foreground hover:text-foreground hover:bg-muted/40 transition-colors"
                              title="Abrir documento"
                            >
                              <ExternalLink className="h-3.5 w-3.5" />
                            </a>
                          ) : null}
                          {canDelete ? (
                            <Button
                              size="sm"
                              variant="ghost"
                              className="h-7 w-7 p-0 text-muted-foreground hover:text-destructive"
                              onClick={() => setAttachmentToDelete(doc)}
                              title="Remover anexo"
                              type="button"
                            >
                              <Trash2 className="h-3.5 w-3.5" />
                            </Button>
                          ) : null}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      ) : null}

      {/* Modal Preview de Imagem */}
      <Dialog open={Boolean(previewImage)} onOpenChange={(open) => !open && setPreviewImage(null)}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle className="text-sm font-semibold truncate">
              {previewImage?.name}
            </DialogTitle>
          </DialogHeader>
          <div className="max-h-[70vh] overflow-hidden flex items-center justify-center bg-black/5 rounded-lg p-2">
            {previewImage?.url ? (
              // eslint-disable-next-line @next/next/no-img-element
              <img
                src={previewImage.url}
                alt={previewImage.name}
                className="max-h-[65vh] w-auto object-contain rounded"
              />
            ) : null}
          </div>
          <DialogFooter className="flex justify-between items-center sm:justify-between">
            <span className="text-xs text-muted-foreground">
              {formatBytes(previewImage?.sizeBytes)}
            </span>
            {previewImage?.url ? (
              <a
                href={previewImage.url}
                target="_blank"
                rel="noreferrer"
                className="inline-flex items-center gap-1.5 text-xs font-medium text-primary hover:underline"
              >
                <ExternalLink className="h-3.5 w-3.5" />
                Abrir imagem original
              </a>
            ) : null}
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Modal de Confirmação de Exclusão de Anexo */}
      <Dialog
        open={Boolean(attachmentToDelete)}
        onOpenChange={(open) => !open && !isDeleting && setAttachmentToDelete(null)}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle className="text-base font-bold">Desvincular Arquivo</DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground pt-1">
              Tem certeza que deseja remover o anexo{" "}
              <strong className="text-foreground">{attachmentToDelete?.name}</strong> deste produto?
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="gap-2 sm:gap-0">
            <Button
              variant="outline"
              size="sm"
              onClick={() => setAttachmentToDelete(null)}
              disabled={isDeleting}
              type="button"
            >
              Cancelar
            </Button>
            <Button
              variant="destructive"
              size="sm"
              onClick={handleDeleteAttachment}
              disabled={isDeleting}
              type="button"
            >
              {isDeleting ? "Removendo..." : "Confirmar Remoção"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
