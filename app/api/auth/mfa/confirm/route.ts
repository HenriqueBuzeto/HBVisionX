import {NextResponse} from "next/server";
import {fetchBackendJson} from "@/app/api/_proxy/backendFetch";
import {setAuthCookies,setCsrfCookie,generateCsrfToken,clearPermissionsCookie} from "@/lib/auth/sessionCookies";
export const runtime="nodejs";
export async function POST(request:Request){
  const body=await request.json().catch(()=>null);
  const {res,payload}=await fetchBackendJson({path:"/auth/mfa/confirm",method:"POST",body,requestHeaders:request.headers});
  if(!res.ok)return NextResponse.json(payload??{message:"Não foi possível confirmar MFA"},{status:res.status});
  const data=payload?.data;
  if(!data?.accessToken||!data?.refreshToken)return NextResponse.json({message:"Sessão inválida"},{status:502});
  await setAuthCookies({accessToken:data.accessToken,refreshToken:data.refreshToken,accessMaxAgeSeconds:data.accessTokenExpiresInSeconds,refreshMaxAgeSeconds:data.refreshTokenExpiresInSeconds});
  await setCsrfCookie(generateCsrfToken(),data.refreshTokenExpiresInSeconds);
  await clearPermissionsCookie();
  return NextResponse.json({success:true},{headers:{"Cache-Control":"no-store"}});
}
