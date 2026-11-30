import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
export const runtime = "nodejs";
export async function GET(request: Request, ctx: {params: Promise<{section: string}>}) {
  const {section}=await ctx.params;
  const {res,payload}=await fetchBackendJson({path:"/dashboard/executive/"+encodeURIComponent(section),method:"GET",requestHeaders:request.headers,query:new URL(request.url).searchParams});
  return NextResponse.json(payload ?? {message:"Indicadores indisponíveis"}, {status:res.status,headers:{"Cache-Control":"no-store"}});
}
