"use client";
import {useEffect,useState} from "react";
import {FinancialPageLayout} from "./FinancialPageLayout";
import {FinancialHeader} from "./FinancialHeader";
import {RouteGuard} from "@/components/security/RouteGuard";
import {useSecurity} from "@/components/providers/SecurityProvider";
import {Button} from "@/components/ui/button";
import {Card,CardContent,CardHeader,CardTitle} from "@/components/ui/card";

type Metric={key:string;label:string;value:number|null;format:string;basis:string};
type Payload={metrics:Metric[];generatedAt:string;branchCount:number};
function format(m:Metric) {
  if(m.value===null) return "Não disponível";
  if(m.format==="currency") return new Intl.NumberFormat("pt-BR",{style:"currency",currency:"BRL"}).format(m.value);
  return new Intl.NumberFormat("pt-BR",{maximumFractionDigits:2}).format(m.value)+(m.format==="percent"?"%":"");
}
export function ExecutiveDashboard({title,pageKey,section}:{title:string;pageKey:string;section:string}) {
  return <RouteGuard permission="dashboard.view"><Content title={title} pageKey={pageKey} section={section}/></RouteGuard>;
}
function Content({title,pageKey,section}:{title:string;pageKey:string;section:string}){
  const {getAllowedBranches,user}=useSecurity();
  const now=new Date().toISOString().slice(0,10);
  const [start,setStart]=useState(now.slice(0,8)+"01"),[end,setEnd]=useState(now),[branch,setBranch]=useState("");
  const [version,setVersion]=useState(0);
  const [data,setData]=useState<Payload|null>(null),[error,setError]=useState<string|null>(null),[loading,setLoading]=useState(true);
  useEffect(()=>{
    const controller=new AbortController();
    setData(null);setError(null);setLoading(true);
    const query=new URLSearchParams({startDate:start,endDate:end});
    if(branch)query.set("branchId",branch);
    fetch("/api/dashboard/executive/"+section+"?"+query,{signal:controller.signal,cache:"no-store"})
      .then(async res=>{if(!res.ok)throw new Error(res.status===403?"Sem autorização para estes indicadores.":"Não foi possível consultar os indicadores.");return res.json() as Promise<Payload>;})
      .then(value=>{if(!controller.signal.aborted)setData(value);})
      .catch(e=>{if(!controller.signal.aborted)setError(e.message);})
      .finally(()=>{if(!controller.signal.aborted)setLoading(false);});
    return ()=>controller.abort();
  },[section,start,end,branch,version,user]);
  const branches=getAllowedBranches();
  return <FinancialPageLayout>
    <FinancialHeader title={title} description="Indicadores do banco operacional, limitados às filiais e permissões autorizadas." pageKey={pageKey} breadcrumbs={[{label:"Dashboard",href:"/dashboard"},{label:"Executivo",href:"/dashboard-executivo/visao-geral"},{label:title}]}/>
    <div className="flex flex-wrap items-end gap-3 rounded-xl border bg-card p-4 mb-4">
      <label className="text-sm">Início (UTC)<input className="block rounded border bg-background p-2" type="date" value={start} onChange={e=>setStart(e.target.value)}/></label>
      <label className="text-sm">Fim (UTC)<input className="block rounded border bg-background p-2" type="date" value={end} onChange={e=>setEnd(e.target.value)}/></label>
      <label className="text-sm">Filial<select className="block rounded border bg-background p-2" value={branch} onChange={e=>setBranch(e.target.value)}><option value="">Todas autorizadas</option>{branches.map(b=><option key={b.id} value={b.id}>{b.name}</option>)}</select></label>
      <Button variant="outline" onClick={()=>setVersion(v=>v+1)}>Atualizar</Button>
    </div>
    {loading?<p role="status" className="p-4 text-muted-foreground">Consultando dados...</p>:error?<p role="alert" className="rounded border border-destructive p-4">{error}</p>:data?
      <><p className="text-xs text-muted-foreground mb-3">{data.branchCount} filial(is) · Consulta em {new Date(data.generatedAt).toLocaleString("pt-BR")}</p>
      {data.metrics.length===0?<p className="p-4">Nenhum indicador autorizado para este painel.</p>:<div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">{data.metrics.map(m=><Card key={m.key}><CardHeader><CardTitle className="text-sm font-medium">{m.label}</CardTitle></CardHeader><CardContent><p className="text-2xl font-bold">{format(m)}</p><p className="mt-2 text-xs text-muted-foreground">{m.basis}</p></CardContent></Card>)}</div>}</>:null}
  </FinancialPageLayout>;
}
