import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  const { searchParams } = new URL(request.url);
  const from = searchParams.get("from");
  const to = searchParams.get("to");
  const branchId = searchParams.get("branchId");

  const queryParams = new URLSearchParams();
  if (from) queryParams.set("from", from);
  if (to) queryParams.set("to", to);
  if (branchId) queryParams.set("branchId", branchId);

  const { res, payload } = await fetchBackendJson({
    path: `/commercial/dashboard?${queryParams.toString()}`,
    method: "GET",
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload, { status: res.status });
}
