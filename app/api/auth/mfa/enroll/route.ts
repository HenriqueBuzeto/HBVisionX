import {NextResponse} from "next/server";
import {fetchBackendJson} from "@/app/api/_proxy/backendFetch";
export const runtime="nodejs";
export async function POST(request:Request){
  const body=await request.json().catch(()=>null);
  const {res,payload}=await fetchBackendJson({path:"/auth/mfa/enroll",method:"POST",body,requestHeaders:request.headers});
  return NextResponse.json(payload??{message:"Ativação indisponível"},{status:res.status,headers:{"Cache-Control":"no-store"}});
}
