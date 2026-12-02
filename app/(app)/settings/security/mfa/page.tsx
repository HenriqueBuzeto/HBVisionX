"use client";
import {useState} from "react";
import {Button} from "@/components/ui/button";
import {Card,CardHeader,CardTitle,CardDescription,CardContent} from "@/components/ui/card";
export default function MfaSettingsPage(){
  const [password,setPassword]=useState(""),[secret,setSecret]=useState(""),[code,setCode]=useState(""),[error,setError]=useState(""),[busy,setBusy]=useState(false),[done,setDone]=useState(false);
  async function submit(e:React.FormEvent){
    e.preventDefault();setBusy(true);setError("");
    try{
      const res=await fetch(secret?"/api/auth/mfa/confirm":"/api/auth/mfa/enroll",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(secret?{totpCode:code}:{password}),cache:"no-store"});
      const value=await res.json().catch(()=>null);
      if(!res.ok)throw new Error(value?.message||"Não foi possível concluir. Verifique a senha ou procure o suporte.");
      if(secret){setSecret("");setCode("");setDone(true);}
      else if(typeof value?.secret==="string"){setSecret(value.secret);setPassword("");}
      else throw new Error("Resposta de ativação inválida.");
    }catch(e){setError(e instanceof Error?e.message:"Erro na ativação.");}finally{setBusy(false);}
  }
  return <div className="max-w-xl space-y-4">
    <h1 className="text-xl font-semibold">Segurança da minha conta</h1>
    <Card><CardHeader><CardTitle>Autenticação em duas etapas (MFA)</CardTitle><CardDescription>Proteja o acesso usando um aplicativo autenticador com códigos temporários.</CardDescription></CardHeader><CardContent>
    {done?<div role="status" className="space-y-3"><p>MFA ativado com sucesso. As sessões anteriores foram revogadas.</p><Button onClick={()=>window.location.assign("/dashboard")}>Continuar</Button></div>:
    <form onSubmit={submit} className="space-y-4">
      {!secret?<label className="block text-sm">Confirme sua senha atual<input className="block w-full rounded border bg-background p-2" type="password" autoComplete="current-password" value={password} onChange={e=>setPassword(e.target.value)} required/></label>:
      <><p className="text-sm">No aplicativo autenticador, adicione uma conta TOTP por chave de configuração. Não compartilhe esta chave. Ela é exibida apenas durante a ativação.</p><code className="block break-all rounded border p-3 select-all">{secret}</code><label className="block text-sm">Código de seis dígitos<input className="block w-full rounded border bg-background p-2" inputMode="numeric" autoComplete="one-time-code" value={code} onChange={e=>setCode(e.target.value.replace(/\D/g,"").slice(0,6))} required/></label></>}
      {error&&<p role="alert" className="text-sm text-destructive">{error}</p>}
      <Button type="submit" disabled={busy||(secret?code.length!==6:!password)}>{busy?"Processando...":secret?"Confirmar e ativar":"Gerar chave de configuração"}</Button>
    </form>}
    </CardContent></Card></div>;
}
