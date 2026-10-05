"use client";

import React, { useState } from "react";
import { useOpticalServiceOrder, useCreateOpticalServiceOrder, useUpdateOpticalServiceOrder, useOSTransition } from "@/hooks/useOpticalServiceOrders";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Skeleton } from "@/components/ui/skeleton";
import { ArrowLeft, Save, AlertTriangle } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { format } from "date-fns";
import { useForm, FormProvider } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { OSSchema, OSFormValues } from "./schemas/osSchema";
import { toast } from "sonner"; // Assuming sonner is the toast library as seen in package.json
import { v4 as uuidv4 } from "uuid";
import { Controller } from "react-hook-form";
import { mapDetailToForm, mapFormToCreate, mapFormToUpdate } from "./mappers";

import { CustomerSelect } from "./selectors/CustomerSelect";
import { SellerSelect } from "./selectors/SellerSelect";

import OSPrescriptionTab from "./tabs/OSPrescriptionTab";
import OSMeasurementsTab from "./tabs/OSMeasurementsTab";
import OSFrameTab from "./tabs/OSFrameTab";
import OSLensTab from "./tabs/OSLensTab";
import OSLabTab from "./tabs/OSLabTab";
import OSInspectionTab from "./tabs/OSInspectionTab";
import OSHistoryTab from "./tabs/OSHistoryTab";

export default function OSWorkspace({ id }: { id: string }) {
  const isNew = id === "nova";
  const router = useRouter();
  
  const { data: os, isLoading, error, refetch } = useOpticalServiceOrder(id);
  const createMutation = useCreateOpticalServiceOrder();
  const updateMutation = useUpdateOpticalServiceOrder();
  const transitionMutation = useOSTransition("dummy"); // Action needs to be dynamic

  const [activeTab, setActiveTab] = useState("receita");
  
  // Idempotency state
  const [attemptState, setAttemptState] = useState<{ key: string, payloadHash: string } | null>(null);

  const methods = useForm<OSFormValues>({
    resolver: zodResolver(OSSchema),
    defaultValues: {
      customerId: "",
      sellerProfileId: null,
      expectedDeliveryAt: null,
      quoteId: null,
      saleId: null,
      prescription: null,
      measurements: null,
      frame: null,
      lenses: [],
    }
  });

  const { handleSubmit, formState: { isDirty, errors }, reset } = methods;

  // Sync form with API data when it loads
  React.useEffect(() => {
    if (os && !isNew) {
      reset(mapDetailToForm(os));
    }
  }, [os, isNew, reset]);

  if (isLoading && !isNew) {
    return (
      <div className="p-6 space-y-6">
        <div className="flex gap-4">
          <Skeleton className="h-10 w-10" />
          <div className="space-y-2 flex-1">
            <Skeleton className="h-6 w-1/3" />
            <Skeleton className="h-4 w-1/4" />
          </div>
        </div>
        <div className="grid grid-cols-4 gap-6">
          <div className="col-span-3 space-y-4">
            <Skeleton className="h-12 w-full" />
            <Skeleton className="h-[400px] w-full" />
          </div>
          <Skeleton className="h-[500px] w-full" />
        </div>
      </div>
    );
  }

  if (error) {
    return <div className="p-6 text-red-500">Erro ao carregar OS.</div>;
  }

  const onSubmit = async (data: OSFormValues) => {
    try {
      if (isNew) {
        // Idempotency lifecycle mapping
        const currentPayloadHash = JSON.stringify(data);
        let keyToUse = attemptState?.key;
        
        if (!attemptState || attemptState.payloadHash !== currentPayloadHash) {
          keyToUse = uuidv4();
          setAttemptState({ key: keyToUse, payloadHash: currentPayloadHash });
        }

        const result = await createMutation.mutateAsync({
          req: mapFormToCreate(data),
          idempotencyKey: keyToUse || uuidv4()
        });
        
        setAttemptState(null); // clear on success
        toast.success(`OS ${result.orderNumber} criada com sucesso`);
        router.push(`/comercial/os/${result.id}`);
      } else {
        const result = await updateMutation.mutateAsync({
          id,
          req: mapFormToUpdate(os!.version.toString(), data)
        });
        toast.success("Alterações salvas");
        reset(data); // reset dirty state
      }
    } catch (err: any) {
      if (err.message === "STALE_VERSION") {
        toast.error("Esta OS foi atualizada por outra pessoa. Atualize os dados.");
      } else {
        toast.error(err.message || "Erro ao salvar");
      }
    }
  };

  const handleRefreshStale = async () => {
    await refetch();
  };

  return (
    <FormProvider {...methods}>
      <form onSubmit={handleSubmit(onSubmit)} className="p-6 max-w-7xl mx-auto space-y-6">
        {/* HEADER */}
      <div className="flex items-start justify-between border-b pb-4">
        <div className="flex items-center gap-4">
          <Button variant="ghost" size="icon" asChild>
            <Link href="/comercial/os">
              <ArrowLeft className="w-5 h-5" />
            </Link>
          </Button>
          <div>
            <div className="flex items-center gap-3">
              <h1 className="text-2xl font-bold tracking-tight">
                {isNew ? "Nova Ordem de Serviço" : `OS ${os?.orderNumber}`}
              </h1>
              {!isNew && (
                <Badge variant={os?.isOverdue ? "destructive" : "secondary"}>
                  {os?.status}
                </Badge>
              )}
            </div>
            
            {isNew ? (
              <div className="flex items-center gap-4 mt-4 w-[600px]">
                <Controller
                  control={methods.control}
                  name="customerId"
                  render={({ field }) => (
                    <div className="flex-1">
                      <CustomerSelect value={field.value} onChange={field.onChange} />
                      {errors.customerId && <span className="text-xs text-red-500 mt-1">{errors.customerId.message}</span>}
                    </div>
                  )}
                />
                <Controller
                  control={methods.control}
                  name="sellerProfileId"
                  render={({ field }) => (
                    <div className="flex-1">
                      <SellerSelect value={field.value ?? null} onChange={field.onChange} />
                    </div>
                  )}
                />
              </div>
            ) : (
              <p className="text-muted-foreground mt-1">
                Cliente: {os?.customer.name} | Vendedor: {os?.seller.name}
              </p>
            )}
          </div>
        </div>
        <div className="flex items-center gap-3">
          {isDirty && (
            <span className="text-sm text-amber-600 flex items-center gap-1">
              <AlertTriangle className="w-4 h-4" /> Alterações não salvas
            </span>
          )}
          <Button type="button" variant="outline" onClick={() => reset()} disabled={!isDirty}>
            Descartar
          </Button>
          <Button type="submit" disabled={!isDirty && !isNew}>
            <Save className="w-4 h-4 mr-2" />
            Salvar OS
          </Button>
        </div>
      </div>

      {/* WORKSPACE GRID */}
      <div className="grid grid-cols-1 lg:grid-cols-4 gap-6 items-start">
        {/* TABS AREA */}
        <div className="lg:col-span-3 border rounded-md bg-card shadow-sm p-4">
          <Tabs value={activeTab} onValueChange={setActiveTab}>
            <TabsList className="w-full flex justify-start border-b rounded-none bg-transparent h-auto p-0 space-x-6 overflow-x-auto">
              <TabsTrigger value="receita" className="rounded-none border-b-2 border-transparent data-[state=active]:border-primary data-[state=active]:bg-transparent px-2 py-3">
                Receita
              </TabsTrigger>
              <TabsTrigger value="medidas" className="rounded-none border-b-2 border-transparent data-[state=active]:border-primary data-[state=active]:bg-transparent px-2 py-3">
                Medidas
              </TabsTrigger>
              <TabsTrigger value="armacao" className="rounded-none border-b-2 border-transparent data-[state=active]:border-primary data-[state=active]:bg-transparent px-2 py-3">
                Armação
              </TabsTrigger>
              <TabsTrigger value="lentes" className="rounded-none border-b-2 border-transparent data-[state=active]:border-primary data-[state=active]:bg-transparent px-2 py-3">
                Lentes
              </TabsTrigger>
              <TabsTrigger value="laboratorio" className="rounded-none border-b-2 border-transparent data-[state=active]:border-primary data-[state=active]:bg-transparent px-2 py-3" disabled={isNew}>
                Laboratório
              </TabsTrigger>
              <TabsTrigger value="conferencia" className="rounded-none border-b-2 border-transparent data-[state=active]:border-primary data-[state=active]:bg-transparent px-2 py-3" disabled={isNew}>
                Conferência
              </TabsTrigger>
              <TabsTrigger value="historico" className="rounded-none border-b-2 border-transparent data-[state=active]:border-primary data-[state=active]:bg-transparent px-2 py-3" disabled={isNew}>
                Histórico
              </TabsTrigger>
            </TabsList>
            
            <div className="mt-6">
              <TabsContent value="receita" className="m-0">
                <OSPrescriptionTab />
              </TabsContent>
              <TabsContent value="medidas" className="m-0">
                <OSMeasurementsTab />
              </TabsContent>
              <TabsContent value="armacao" className="m-0">
                <OSFrameTab />
              </TabsContent>
              <TabsContent value="lentes" className="m-0">
                <OSLensTab />
              </TabsContent>
              <TabsContent value="laboratorio" className="m-0">
                <OSLabTab />
              </TabsContent>
              <TabsContent value="conferencia" className="m-0">
                <OSInspectionTab />
              </TabsContent>
              <TabsContent value="historico" className="m-0">
                <OSHistoryTab />
              </TabsContent>
            </div>
          </Tabs>
        </div>

        {/* STICKY SUMMARY */}
        <div className="lg:col-span-1 border rounded-md bg-card shadow-sm p-4 sticky top-6 space-y-6">
          <div>
            <h3 className="font-medium text-sm text-muted-foreground uppercase mb-3">Resumo da OS</h3>
            <div className="space-y-3 text-sm">
              <div className="flex justify-between">
                <span className="text-muted-foreground">Status Operacional</span>
                <span className="font-medium">{os?.operationalGroup || "-"}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Status Real</span>
                <span className="font-medium">{os?.status || "DRAFT"}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Previsão Lab.</span>
                <span className="font-medium">
                  {os?.labTracking?.expectedAt ? format(new Date(os.labTracking.expectedAt), "dd/MM/yyyy") : "-"}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted-foreground">Laboratório</span>
                <span className="font-medium">
                  {os?.labTracking?.labSupplierId ? "Selecionado" : "-"}
                </span>
              </div>
              {os?.quoteId && (
                <div className="flex justify-between">
                  <span className="text-muted-foreground">Orçamento</span>
                  <Link href={`/comercial/orcamentos/${os.quoteId}`} className="text-primary hover:underline">
                    Ver Orçamento
                  </Link>
                </div>
              )}
            </div>
            <h3 className="font-semibold text-lg">Resumo da OS</h3>
            <p className="text-sm text-muted-foreground mt-1">Status e ações principais</p>
          </div>
            
          <div className="pt-4 border-t space-y-3">
            {!isNew && os?.availableActions && os.availableActions.length > 0 ? (
              <>
                {(() => {
                  const PRIORITIES = [
                    'DELIVER',
                    'START_INSPECTION',
                    'RECEIVE_FROM_LAB',
                    'SEND_TO_LAB',
                    'READY_FOR_LAB',
                    'AWAIT_FRAME',
                    'RESUME'
                  ];
                  const primaryAction = PRIORITIES.find(a => os.availableActions.includes(a)) || os.availableActions[0];
                  
                  return (
                    <Button className="w-full" size="lg">
                      {primaryAction === 'SEND_TO_LAB' && "Enviar para laboratório"}
                      {primaryAction === 'RECEIVE_FROM_LAB' && "Registrar retorno"}
                      {primaryAction === 'START_INSPECTION' && "Iniciar conferência"}
                      {primaryAction === 'DELIVER' && "Entregar ao cliente"}
                      {primaryAction === 'HOLD' && "Pausar OS"}
                      {primaryAction === 'RESUME' && "Retomar OS"}
                      {primaryAction === 'CANCEL' && "Cancelar OS"}
                      {!['SEND_TO_LAB', 'RECEIVE_FROM_LAB', 'START_INSPECTION', 'DELIVER', 'HOLD', 'RESUME', 'CANCEL'].includes(primaryAction) && primaryAction}
                    </Button>
                  );
                })()}
                {os.availableActions.length > 1 && (
                  <Button variant="outline" className="w-full">Mais opções</Button>
                )}
              </>
            ) : (
              <p className="text-sm text-muted-foreground">Nenhuma ação disponível no momento.</p>
            )}
          </div>
        </div>
      </div>
      </form>
    </FormProvider>
  );
}
