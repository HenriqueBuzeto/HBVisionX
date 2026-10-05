"use client";

import { useEffect, useState, useRef } from "react";
import { useRouter } from "next/navigation";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Switch } from "@/components/ui/switch";
import { toast } from "sonner";
import {
  User,
  Camera,
  Check,
  Mail,
  Lock,
  Phone,
  Eye,
  EyeOff,
  Trash2,
  Percent,
  TrendingUp
} from "lucide-react";
import {
  fetchUsers,
  createUser,
  setUserBranches,
  AdminGroup
} from "@/features/admin/rbac/api";
import { fetchAdminGroups, setUserGroups } from "@/features/admin/rbac/enterpriseApi";
import { DEFAULT_GROUPS_FALLBACK } from "@/features/admin/rbac/canonicalPermissions";
import { RouteGuard } from "@/components/security/RouteGuard";

function extractNumericCode(code: string) {
  const digits = (code ?? "").toString().replace(/\D/g, "");
  if (!digits) return null;
  const n = Number.parseInt(digits, 10);
  return Number.isFinite(n) && n > 0 ? n : null;
}

function nextSequentialCode(existingCodes: string[]) {
  const set = new Set<number>();
  for (const c of existingCodes) {
    const n = extractNumericCode(c);
    if (n != null) set.add(n);
  }
  let candidate = 1;
  while (set.has(candidate)) candidate += 1;
  return String(candidate);
}

function formatCpf(val: string) {
  const clean = val.replace(/\D/g, "").slice(0, 11);
  if (clean.length <= 3) return clean;
  if (clean.length <= 6) return `${clean.slice(0, 3)}.${clean.slice(3)}`;
  if (clean.length <= 9) return `${clean.slice(0, 3)}.${clean.slice(3, 6)}.${clean.slice(6)}`;
  return `${clean.slice(0, 3)}.${clean.slice(3, 6)}.${clean.slice(6, 9)}-${clean.slice(9, 11)}`;
}

function formatPhone(val: string) {
  const clean = val.replace(/\D/g, "").slice(0, 11);
  if (clean.length <= 2) return clean ? `(${clean}` : "";
  if (clean.length <= 6) return `(${clean.slice(0, 2)}) ${clean.slice(2)}`;
  if (clean.length <= 10) return `(${clean.slice(0, 2)}) ${clean.slice(2, 6)}-${clean.slice(6)}`;
  return `(${clean.slice(0, 2)}) ${clean.slice(2, 7)}-${clean.slice(7, 11)}`;
}

function formatCep(val: string) {
  const clean = val.replace(/\D/g, "").slice(0, 8);
  if (clean.length <= 5) return clean;
  return `${clean.slice(0, 5)}-${clean.slice(5, 8)}`;
}

export default function NovoColaboradorPage() {
  const router = useRouter();

  // Loading states
  const [codeLoading, setCodeLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [showPassword, setShowPassword] = useState(false);

  // Catalogs
  const [groups, setGroups] = useState<AdminGroup[]>([]);
  const [branches, setBranches] = useState<any[]>([]);

  // 1. Dados do Colaborador
  const [internalCode, setInternalCode] = useState("1");
  const [name, setName] = useState("");
  const [socialName, setSocialName] = useState("");
  const [cpf, setCpf] = useState("");
  const [rg, setRg] = useState("");
  const [birthDate, setBirthDate] = useState("");
  const [gender, setGender] = useState("");
  const [avatarUrl, setAvatarUrl] = useState("");

  // 2. Acesso & Contato
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [phone, setPhone] = useState("");
  const [secondaryPhone, setSecondaryPhone] = useState("");

  // 3. Cargo & Lotação
  const [jobTitle, setJobTitle] = useState("Vendedor");
  const [department, setDepartment] = useState("Comercial");
  const [employmentType, setEmploymentType] = useState("CLT");
  const [admissionDate, setAdmissionDate] = useState(new Date().toISOString().split("T")[0]);
  const [primaryBranchId, setPrimaryBranchId] = useState("");
  const [status, setStatus] = useState("active");
  const [isPdvUser, setIsPdvUser] = useState(true);
  const [isBackofficeUser, setIsBackofficeUser] = useState(true);
  const [authorizedBranchIds, setAuthorizedBranchIds] = useState<string[]>([]);

  // 4. Endereço
  const [cep, setCep] = useState("");
  const [street, setStreet] = useState("");
  const [number, setNumber] = useState("");
  const [complement, setComplement] = useState("");
  const [neighborhood, setNeighborhood] = useState("");
  const [city, setCity] = useState("");
  const [state, setState] = useState("");

  // 5. Governança & Grupos
  const [selectedGroupIds, setSelectedGroupIds] = useState<string[]>([]);

  // 6. Comercial & Metas
  const [isSeller, setIsSeller] = useState(true);
  const [commissionPercent, setCommissionPercent] = useState<number>(3.5);
  const [serviceCommissionPercent, setServiceCommissionPercent] = useState<number>(5.0);
  const [monthlyGoalAmount, setMonthlyGoalAmount] = useState<number>(35000);
  const [maxDiscountAllowed, setMaxDiscountAllowed] = useState<number>(10);
  const [salesChannel, setSalesChannel] = useState("Balcao / Loja");

  // 7. Notas
  const [notes, setNotes] = useState("");

  const fileInputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    let alive = true;
    setCodeLoading(true);
    (async () => {
      try {
        const [usersRes, grpsRes, brsRes] = await Promise.all([
          fetchUsers({ pageSize: 200 }).catch(() => ({ items: [], total: 0 })),
          fetchAdminGroups().catch(() => ({ data: [] })),
          fetch("/api/branches?pageSize=100")
            .then((r) => r.json())
            .catch(() => ({ items: [] }))
        ]);

        if (!alive) return;
        const fetchedUsers = (usersRes as any)?.items || [];
        const existingCodes = fetchedUsers.map((u: any, index: number) => {
          if (u.internalCode) return String(u.internalCode);
          if (u.code) return String(u.code);
          return String(index + 1);
        });

        const nextCode = nextSequentialCode(existingCodes);
        setInternalCode(nextCode);

        const fetchedGroups = ((grpsRes as any)?.data && (grpsRes as any)?.data.length > 0)
          ? (grpsRes as any).data
          : DEFAULT_GROUPS_FALLBACK;

        setGroups(fetchedGroups as any);

        const fetchedBranches = (brsRes as any)?.items || (Array.isArray(brsRes) ? brsRes : []);
        setBranches(fetchedBranches);

        const vendedorGroup = (fetchedGroups as any[]).find((g) => g.name.toLowerCase().includes("vendedor"));
        if (vendedorGroup) {
          setSelectedGroupIds([vendedorGroup.id]);
        } else if (fetchedGroups.length > 0) {
          setSelectedGroupIds([fetchedGroups[0].id]);
        }

        if (fetchedBranches.length > 0) {
          setPrimaryBranchId(fetchedBranches[0].id);
          setAuthorizedBranchIds(fetchedBranches.map((b: any) => b.id));
        }
      } catch (err: any) {
        toast.error("Erro ao carregar dados base", { description: err.message });
      } finally {
        if (alive) setCodeLoading(false);
      }
    })();

    return () => {
      alive = false;
    };
  }, []);

  const handleCepBlur = async () => {
    const cleanCep = cep.replace(/\D/g, "");
    if (cleanCep.length === 8) {
      try {
        const res = await fetch(`https://viacep.com.br/ws/${cleanCep}/json/`);
        const data = await res.json();
        if (!data.erro) {
          setStreet(data.logradouro || "");
          setNeighborhood(data.bairro || "");
          setCity(data.localidade || "");
          setState(data.uf || "");
          toast.success("Endereço preenchido automaticamente via CEP!");
        }
      } catch {
        // Silently continue
      }
    }
  };

  const handlePhotoUpload = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    if (file.size > 3 * 1024 * 1024) {
      toast.error("Imagem muito grande", { description: "O tamanho máximo é 3MB." });
      return;
    }

    const reader = new FileReader();
    reader.onload = (event) => {
      setAvatarUrl(event.target?.result as string);
      toast.success("Foto carregada com sucesso!");
    };
    reader.readAsDataURL(file);
  };

  const handleSave = async () => {
    if (!name.trim()) {
      toast.error("Nome completo é obrigatório.");
      return;
    }
    if (!email.trim()) {
      toast.error("E-mail de acesso é obrigatório.");
      return;
    }
    if (!password) {
      toast.error("Senha de acesso é obrigatória.");
      return;
    }
    if (password.length < 6) {
      toast.error("A senha deve ter no mínimo 6 caracteres.");
      return;
    }
    if (password !== confirmPassword) {
      toast.error("A confirmação da senha não confere com a senha digitada.");
      return;
    }
    if (selectedGroupIds.length === 0) {
      toast.error("Selecione ao menos um Grupo de Permissões.");
      return;
    }

    setSaving(true);
    try {
      const parts = name.trim().split(" ");
      const firstName = parts[0] || "Novo";
      const lastName = parts.slice(1).join(" ") || "Colaborador";

      // Filtra apenas IDs que são GUIDs válidos (UUID v4) para evitar falha no backend EF Core
      const uuidRegex = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
      const validProfileIds = selectedGroupIds.filter((id) => uuidRegex.test(id));
      const validPrimaryBranchId = primaryBranchId && uuidRegex.test(primaryBranchId) ? primaryBranchId : null;

      const res = await createUser({
        name: name.trim(),
        firstName,
        lastName,
        displayName: socialName.trim() || name.trim(),
        email: email.trim(),
        password,
        passwordHash: password, // Fornece para compatibilidade caso o backend receba CreateUserRequest
        phone: phone.trim() || null,
        cpf: cpf.trim() || null,
        internalCode: internalCode.trim() || null,
        avatarUrl: avatarUrl || null,
        jobTitle: jobTitle.trim() || "Vendedor",
        department: department.trim() || "Comercial",
        primaryBranchId: validPrimaryBranchId,
        isPdvUser,
        isBackofficeUser,
        profileIds: validProfileIds,
        status: status || "active"
      });

      const newUserId = (res as any)?.data?.id ?? (res as any)?.id;

      if (newUserId && selectedGroupIds.length > 0) {
        await setUserGroups(newUserId, selectedGroupIds).catch((e) => {
          console.warn("[Novo Colaborador] Aviso ao associar grupos:", e);
        });
      }

      const validAuthorizedBranchIds = authorizedBranchIds.filter((id) => uuidRegex.test(id));
      if (newUserId && validAuthorizedBranchIds.length > 0) {
        await setUserBranches(newUserId, validAuthorizedBranchIds).catch(() => null);
      }

      toast.success("Colaborador cadastrado com sucesso!", {
        description: `${name} foi registrado e todas as permissões foram provisionadas.`
      });

      router.push("/administracao/usuarios-perfis");
    } catch (err: any) {
      const errorMsg = err?.message || "Ocorreu um erro inesperado ao tentar salvar o colaborador.";
      console.error("[Novo Colaborador] Erro ao salvar:", err);
      toast.error("Falha ao cadastrar colaborador", { 
        description: errorMsg,
        duration: 8000
      });
    } finally {
      setSaving(false);
    }
  };

  return (
    <RouteGuard permission="admin.users.manage">
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Novo colaborador"
            subtitle="Cadastre colaboradores, vendedores e gestores com controle de acesso e lotação."
            actions={
              <RegistryActionsBar
                onBack={() => router.push("/administracao/usuarios-perfis")}
                onSave={handleSave}
                isSaving={saving}
              />
            }
            breadcrumbs={[
              { label: "Dashboard", href: "/dashboard" },
              { label: "Administração", href: "/administracao" },
              { label: "Usuários & Governança", href: "/administracao/usuarios-perfis" },
              { label: "Novo" }
            ]}
          />
        }
        footer={
          <div className="flex flex-wrap items-center justify-between gap-3">
            <Button variant="outline" onClick={() => router.push("/administracao/usuarios-perfis")}>
              Cancelar
            </Button>
            <span className="text-xs text-muted-foreground">Use “Salvar” no topo.</span>
          </div>
        }
      >
        <div className="space-y-4">
          {/* Card 1: Dados do colaborador + Foto */}
          <RegistrySectionCard
            title="Dados do colaborador"
            description="Preencha as informações cadastrais e foto do colaborador."
          >
            <div className="flex flex-col md:flex-row gap-6 items-start">
              {/* Box de Foto integrado naturalmente ao grid de cadastro */}
              <div className="flex flex-col items-center justify-center p-3.5 rounded-2xl border border-input bg-card shadow-xs shrink-0 self-center md:self-start">
                <div className="relative mb-2.5">
                  {avatarUrl ? (
                    <div className="relative h-24 w-24 rounded-xl overflow-hidden border border-border shadow-xs">
                      <img src={avatarUrl} alt="Foto" className="h-full w-full object-cover" />
                      <button
                        type="button"
                        onClick={() => setAvatarUrl("")}
                        className="absolute bottom-1 right-1 h-6 w-6 rounded-md bg-destructive text-destructive-foreground flex items-center justify-center shadow-xs hover:bg-destructive/90 transition-colors"
                        title="Remover foto"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    </div>
                  ) : (
                    <div className="h-24 w-24 rounded-xl bg-muted/40 border border-input flex flex-col items-center justify-center text-muted-foreground">
                      <User className="h-8 w-8 stroke-[1.5] text-muted-foreground/60" />
                      <span className="text-[10px] mt-1 font-medium">Sem foto</span>
                    </div>
                  )}
                </div>

                <input
                  ref={fileInputRef}
                  type="file"
                  accept="image/*"
                  onChange={handlePhotoUpload}
                  className="hidden"
                />

                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => fileInputRef.current?.click()}
                  className="rounded-lg text-xs h-7 px-2.5 bg-card hover:bg-muted/40"
                >
                  <Camera className="h-3.5 w-3.5 mr-1 text-primary" />
                  {avatarUrl ? "Trocar foto" : "Adicionar foto"}
                </Button>
              </div>

              {/* Grid de Dados Pessoais */}
              <div className="flex-1 w-full">
                <RegistryFormGrid>
                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Código</label>
                    <input
                      value={codeLoading ? "Gerando..." : internalCode}
                      readOnly
                      tabIndex={-1}
                      disabled
                      className="h-10 w-full rounded-lg border border-input bg-muted/30 px-3 py-2 text-sm text-muted-foreground shadow-xs cursor-not-allowed select-none font-mono"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">
                      Nome completo <span className="text-destructive">*</span>
                    </label>
                    <Input
                      value={name}
                      onChange={(e) => setName(e.target.value)}
                      placeholder="Nome completo do colaborador"
                      className="h-10 rounded-lg"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Nome social / Crachá</label>
                    <Input
                      value={socialName}
                      onChange={(e) => setSocialName(e.target.value)}
                      placeholder="Nome de exibição"
                      className="h-10 rounded-lg"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">CPF</label>
                    <Input
                      value={cpf}
                      maxLength={14}
                      onChange={(e) => setCpf(formatCpf(e.target.value))}
                      placeholder="000.000.000-00"
                      className="h-10 rounded-lg font-mono"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">RG</label>
                    <Input
                      value={rg}
                      onChange={(e) => setRg(e.target.value)}
                      placeholder="00.000.000-0"
                      className="h-10 rounded-lg"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Data de nascimento</label>
                    <Input
                      type="date"
                      value={birthDate}
                      onChange={(e) => setBirthDate(e.target.value)}
                      className="h-10 rounded-lg"
                    />
                  </div>
                </RegistryFormGrid>
              </div>
            </div>
          </RegistrySectionCard>

          {/* Card 2: Acesso & Contato */}
          <RegistrySectionCard title="Acesso & Contato" description="Credenciais de login e canais de comunicação.">
            <RegistryFormGrid>
              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">
                  E-mail de acesso <span className="text-destructive">*</span>
                </label>
                <div className="relative">
                  <Mail className="absolute left-3 top-3 h-4 w-4 text-muted-foreground" />
                  <Input
                    type="email"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    placeholder="email@empresa.com.br"
                    className="pl-9 h-10 rounded-lg"
                  />
                </div>
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">
                  Senha de acesso <span className="text-destructive">*</span>
                </label>
                <div className="relative">
                  <Lock className="absolute left-3 top-3 h-4 w-4 text-muted-foreground" />
                  <Input
                    type={showPassword ? "text" : "password"}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder="Mínimo de 6 caracteres"
                    className="pl-9 pr-10 h-10 rounded-lg font-mono"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword(!showPassword)}
                    className="absolute right-3 top-3 text-muted-foreground hover:text-foreground"
                    title={showPassword ? "Ocultar senha" : "Ver senha"}
                  >
                    {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                  </button>
                </div>
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">
                  Confirme sua senha <span className="text-destructive">*</span>
                </label>
                <div className="relative">
                  <Lock className="absolute left-3 top-3 h-4 w-4 text-muted-foreground" />
                  <Input
                    type={showConfirmPassword ? "text" : "password"}
                    value={confirmPassword}
                    onChange={(e) => setConfirmPassword(e.target.value)}
                    placeholder="Repita a senha digitada"
                    className="pl-9 pr-10 h-10 rounded-lg font-mono"
                  />
                  <button
                    type="button"
                    onClick={() => setShowConfirmPassword(!showConfirmPassword)}
                    className="absolute right-3 top-3 text-muted-foreground hover:text-foreground"
                    title={showConfirmPassword ? "Ocultar senha" : "Ver senha"}
                  >
                    {showConfirmPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                  </button>
                </div>
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Telefone / WhatsApp</label>
                <div className="relative">
                  <Phone className="absolute left-3 top-3 h-4 w-4 text-muted-foreground" />
                  <Input
                    value={phone}
                    maxLength={15}
                    onChange={(e) => setPhone(formatPhone(e.target.value))}
                    placeholder="(00) 00000-0000"
                    className="pl-9 h-10 rounded-lg font-mono"
                  />
                </div>
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Telefone recado</label>
                <Input
                  value={secondaryPhone}
                  maxLength={15}
                  onChange={(e) => setSecondaryPhone(formatPhone(e.target.value))}
                  placeholder="(00) 0000-0000"
                  className="h-10 rounded-lg font-mono"
                />
              </div>
            </RegistryFormGrid>
          </RegistrySectionCard>

          {/* Card 3: Cargo, Lotação & Ambientes */}
          <RegistrySectionCard title="Cargo & Filiais" description="Lotação base e autorização de operação.">
            <RegistryFormGrid>
              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Cargo / Função</label>
                <Input
                  value={jobTitle}
                  onChange={(e) => setJobTitle(e.target.value)}
                  placeholder="Ex: Vendedor, Gerente, Optometrista"
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Departamento</label>
                <Input
                  value={department}
                  onChange={(e) => setDepartment(e.target.value)}
                  placeholder="Ex: Comercial, Loja Física"
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Filial principal (Lotação)</label>
                <select
                  value={primaryBranchId}
                  onChange={(e) => setPrimaryBranchId(e.target.value)}
                  className="h-10 w-full rounded-lg border border-input bg-card px-3 text-sm text-foreground shadow-xs"
                >
                  <option value="">Selecione a Filial Principal</option>
                  {branches.map((b: any) => (
                    <option key={b.id} value={b.id}>
                      {b.name || b.tradeName || `Loja ${b.id}`}
                    </option>
                  ))}
                </select>
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Regime de contratação</label>
                <select
                  value={employmentType}
                  onChange={(e) => setEmploymentType(e.target.value)}
                  className="h-10 w-full rounded-lg border border-input bg-card px-3 text-sm text-foreground shadow-xs"
                >
                  <option value="CLT">CLT (Efetivo)</option>
                  <option value="PJ">PJ (Prestador)</option>
                  <option value="Estagio">Estágio</option>
                  <option value="Socio">Sócio / Diretor</option>
                </select>
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Data de admissão</label>
                <Input
                  type="date"
                  value={admissionDate}
                  onChange={(e) => setAdmissionDate(e.target.value)}
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Status do usuário</label>
                <select
                  value={status}
                  onChange={(e) => setStatus(e.target.value)}
                  className="h-10 w-full rounded-lg border border-input bg-card px-3 text-sm text-foreground shadow-xs"
                >
                  <option value="active">Ativo (Liberado)</option>
                  <option value="inactive">Inativo (Bloqueado)</option>
                </select>
              </div>
            </RegistryFormGrid>

            {/* Switches de Ambientes Operacionais */}
            <div className="mt-4 pt-4 border-t border-border/40 grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="flex items-center justify-between p-3 rounded-xl border border-input bg-muted/10">
                <div>
                  <span className="text-xs font-medium text-foreground block">Acesso ao PDV / Caixa</span>
                  <span className="text-[11px] text-muted-foreground">Permite login e abertura de vendas no terminal.</span>
                </div>
                <Switch checked={isPdvUser} onCheckedChange={setIsPdvUser} />
              </div>

              <div className="flex items-center justify-between p-3 rounded-xl border border-input bg-muted/10">
                <div>
                  <span className="text-xs font-medium text-foreground block">Acesso à Retaguarda (ERP)</span>
                  <span className="text-[11px] text-muted-foreground">Permite login nas rotinas de gestão e relatórios.</span>
                </div>
                <Switch checked={isBackofficeUser} onCheckedChange={setIsBackofficeUser} />
              </div>
            </div>
          </RegistrySectionCard>

          {/* Card 4: Endereço Residencial com auto-preenchimento por CEP */}
          <RegistrySectionCard title="Endereço" description="Dados de residência do colaborador.">
            <RegistryFormGrid>
              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">CEP</label>
                <Input
                  value={cep}
                  maxLength={9}
                  onChange={(e) => setCep(formatCep(e.target.value))}
                  onBlur={handleCepBlur}
                  placeholder="00000-000"
                  className="h-10 rounded-lg font-mono"
                />
              </div>

              <div className="space-y-1 md:col-span-2">
                <label className="block text-sm font-medium text-foreground">Logradouro</label>
                <Input
                  value={street}
                  onChange={(e) => setStreet(e.target.value)}
                  placeholder="Rua / Avenida"
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Número</label>
                <Input
                  value={number}
                  onChange={(e) => setNumber(e.target.value)}
                  placeholder="S/N ou número"
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Complemento</label>
                <Input
                  value={complement}
                  onChange={(e) => setComplement(e.target.value)}
                  placeholder="Apto, Bloco, etc."
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Bairro</label>
                <Input
                  value={neighborhood}
                  onChange={(e) => setNeighborhood(e.target.value)}
                  placeholder="Bairro"
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Cidade</label>
                <Input
                  value={city}
                  onChange={(e) => setCity(e.target.value)}
                  placeholder="Cidade"
                  className="h-10 rounded-lg"
                />
              </div>

              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">UF</label>
                <Input
                  value={state}
                  onChange={(e) => setState(e.target.value)}
                  placeholder="UF"
                  className="h-10 rounded-lg"
                />
              </div>
            </RegistryFormGrid>
          </RegistrySectionCard>

          {/* Card 5: Grupos de Acesso (RBAC) */}
          <RegistrySectionCard
            title="Grupos de acesso"
            description="Selecione os grupos de segurança dos quais o usuário herdará permissões."
          >
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
              {groups.map((g) => {
                const isSelected = selectedGroupIds.includes(g.id);
                return (
                  <div
                    key={g.id}
                    onClick={() => {
                      setSelectedGroupIds((prev) =>
                        prev.includes(g.id) ? prev.filter((id) => id !== g.id) : [...prev, g.id]
                      );
                    }}
                    className={`flex cursor-pointer items-center justify-between p-3.5 rounded-xl border transition-colors ${
                      isSelected
                        ? "border-primary bg-primary/5 font-medium shadow-xs"
                        : "border-input hover:bg-muted/30 bg-card"
                    }`}
                  >
                    <div className="min-w-0 pr-2">
                      <div className="text-xs font-semibold text-foreground">{g.name}</div>
                      <div className="text-[11px] text-muted-foreground truncate">{g.type || "Grupo de permissões"}</div>
                    </div>

                    <div
                      className={`h-4.5 w-4.5 rounded flex items-center justify-center border transition-all shrink-0 ${
                        isSelected ? "bg-primary border-primary text-primary-foreground" : "bg-card border-input"
                      }`}
                    >
                      {isSelected ? <Check className="h-3 w-3 stroke-[3]" /> : null}
                    </div>
                  </div>
                );
              })}
            </div>
          </RegistrySectionCard>

          {/* Card 6: Comercial & Metas */}
          <RegistrySectionCard
            title="Parâmetros comerciais"
            description="Comissões e metas para vendedores."
          >
            <div className="space-y-4">
              <div className="flex items-center gap-2">
                <Switch checked={isSeller} onCheckedChange={setIsSeller} id="is-seller" />
                <label htmlFor="is-seller" className="text-xs font-medium text-foreground cursor-pointer">
                  Habilitar este colaborador como Vendedor Ativo
                </label>
              </div>

              {isSeller && (
                <RegistryFormGrid>
                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Comissão de produtos (%)</label>
                    <Input
                      type="number"
                      step="0.1"
                      value={commissionPercent}
                      onChange={(e) => setCommissionPercent(parseFloat(e.target.value) || 0)}
                      placeholder="3.5"
                      className="h-10 rounded-lg"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Comissão de serviços (%)</label>
                    <Input
                      type="number"
                      step="0.1"
                      value={serviceCommissionPercent}
                      onChange={(e) => setServiceCommissionPercent(parseFloat(e.target.value) || 0)}
                      placeholder="5.0"
                      className="h-10 rounded-lg"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Meta mensal (R$)</label>
                    <Input
                      type="number"
                      step="500"
                      value={monthlyGoalAmount}
                      onChange={(e) => setMonthlyGoalAmount(parseFloat(e.target.value) || 0)}
                      placeholder="35000"
                      className="h-10 rounded-lg"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Alçada máxima de desconto (%)</label>
                    <Input
                      type="number"
                      step="1"
                      value={maxDiscountAllowed}
                      onChange={(e) => setMaxDiscountAllowed(parseFloat(e.target.value) || 0)}
                      placeholder="10"
                      className="h-10 rounded-lg"
                    />
                  </div>

                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">Canal de atendimento</label>
                    <select
                      value={salesChannel}
                      onChange={(e) => setSalesChannel(e.target.value)}
                      className="h-10 w-full rounded-lg border border-input bg-card px-3 text-sm text-foreground shadow-xs"
                    >
                      <option value="Balcao / Loja">Balcão / Loja Física</option>
                      <option value="WhatsApp / Remoto">WhatsApp / Remoto</option>
                      <option value="Optometria / Gabinete">Optometria / Gabinete</option>
                    </select>
                  </div>
                </RegistryFormGrid>
              )}
            </div>
          </RegistrySectionCard>

          {/* Card 7: Notas & Observações */}
          <RegistryNotesPanel
            title="Observações"
            value={notes}
            onChange={setNotes}
            placeholder="Observações internas sobre o colaborador, histórico ou contratação..."
          />

          {/* Card 8: Anexos */}
          <RegistryAttachmentsPanel attachments={[]} title="Anexos (somente após salvar)" />
        </div>
      </RegistryPageLayout>
    </RouteGuard>
  );
}
