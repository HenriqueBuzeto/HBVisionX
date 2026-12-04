import { NextResponse } from "next/server";
import fs from "node:fs/promises";
import path from "node:path";
import { getUploadFilePath } from "../../_registry/storage";
import { getAccessTokenFromCookiesAsync } from "@/app/api/_proxy/backendAuth";

function mimeFromExt(ext: string) {
  const e = ext.toLowerCase();
  if (e === ".png") return "image/png";
  if (e === ".jpg" || e === ".jpeg") return "image/jpeg";
  if (e === ".webp") return "image/webp";
  if (e === ".gif") return "image/gif";
  if (e === ".pdf") return "application/pdf";
  if (e === ".txt") return "text/plain";
  if (e === ".csv") return "text/csv";
  return "application/octet-stream";
}

export async function GET(_request: Request, context: { params: Promise<{ slug: string[] }> }) {
  const params = await context.params;
  try {
    const slug = (params.slug ?? []).join("/");
    if (!slug || slug.length > 400) {
      return NextResponse.json({ message: "Slug invÃƒÂ¡lido" }, { status: 400 });
    }

    try {
      const backendUrl = process.env.NEXT_PUBLIC_BACKEND_URL ?? "https://localhost:5001";
const token = await getAccessTokenFromCookiesAsync(_request.headers);
      const headers: Record<string, string> = {};
      if (token) headers.authorization = `Bearer ${token}`;

      const res = await fetch(`${backendUrl}/files/${slug}`, { headers });
      if (res.ok) {
        const bytes = await res.arrayBuffer();
        const contentType = res.headers.get("content-type") ?? undefined;
        const cacheControl = res.headers.get("cache-control") ?? "public, max-age=3600";
        return new Response(bytes, {
          headers: {
            ...(contentType ? { "Content-Type": contentType } : {}),
            "Cache-Control": cacheControl
          }
        });
      }
      if (res.status !== 404) {
        const payload = await res.json().catch(() => null);
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }
    } catch {
      // fallback to legacy implementation
    }

    const filePath = getUploadFilePath(slug);
    const ext = path.extname(filePath);
    const bytes = await fs.readFile(filePath);

    return new Response(bytes, {
      headers: {
        "Content-Type": mimeFromExt(ext),
        "Cache-Control": "public, max-age=3600"
      }
    });
  } catch (err: any) {
    return NextResponse.json({ message: "Arquivo nÃƒÂ£o encontrado" }, { status: 404 });
  }
}

