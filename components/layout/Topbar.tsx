"use client";

import { Button } from "@/components/ui/button";
import { Avatar, AvatarFallback } from "@/components/ui/avatar";
import { useTheme } from "@/components/providers/ThemeProvider";
import { useAuth } from "@/components/providers/AuthProvider";
import { Menu, Moon, Sun, Clock3, Search, LogOut, ShieldCheck } from "lucide-react";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useMemo, useState } from "react";
import { cn } from "@/utils/cn";
import { useLayout } from "@/components/providers/LayoutProvider";
import { usePdvSale } from "@/features/pdv/sale/PdvSaleContext";
import { getPageContext, getFormattedDate } from "@/lib/page-context";
import type { UserRole } from "@/features/registry/security/permissions";
import { useSecurity } from "@/components/providers/SecurityProvider";
import { logout } from "@/services/authService";
import { usePermissions } from "@/hooks/usePermissions";

type QuickLink = {
  label: string;
  group: string;
  href: string;
  permission?: string | string[];
};

type QuickLinksModule = { QUICK_LINKS: QuickLink[] };

function runWhenIdle(fn: () => void) {
  if (typeof window === "undefined") return;
  const w = window as any;
  if (typeof w.requestIdleCallback === "function") {
    w.requestIdleCallback(fn, { timeout: 2500 });
    return;
  }
  setTimeout(fn, 800);
}

export function Topbar() {
  const pathname = usePathname();
  const isPdv = pathname?.startsWith("/pdv");

  if (isPdv) return <PdvTopbar />;
  return <AppTopbar pathname={pathname ?? "/"} />;
}

function AppTopbar({ pathname }: { pathname: string }) {
  const { theme, toggleTheme } = useTheme();
  const { toggleMobileSidebar } = useLayout();
  const router = useRouter();
  const [query, setQuery] = useState("");
  const [isFocused, setIsFocused] = useState(false);
  const [time, setTime] = useState<string>("");
  const [weather, setWeather] = useState<string>("");
  const [quickLinks, setQuickLinks] = useState<QuickLink[] | null>(null);
  const [quickLinksLoaded, setQuickLinksLoaded] = useState(false);
  const [loggingOut, setLoggingOut] = useState(false);
  const [realUserData, setRealUserData] = useState<{ name?: string; groupName?: string; role?: string; jobTitle?: string } | null>(null);

  const { can, isLoaded: permissionsLoaded } = usePermissions();
  const security = useSecurity();
  const auth = useAuth();

  useEffect(() => {
    let cancelled = false;
    fetch("/api/auth/me", { method: "GET" })
      .then(async (r) => {
        if (!r.ok) return null;
        const body = await r.json().catch(() => null);
        return (body?.data ?? body) as { name?: string; groupName?: string; role?: string; jobTitle?: string };
      })
      .then((data) => {
        if (cancelled || !data) return;
        setRealUserData(data);
      })
      .catch(() => {});
    return () => {
      cancelled = true;
    };
  }, []);

  const fullName = (
    security.user?.name ||
    realUserData?.name ||
    auth.user?.name ||
    ""
  ).trim();

  const groupLabel = useMemo(() => {
    if (security.user?.isTenantDirector || auth.user?.isTenantDirector) {
      return "Diretor";
    }
    if (security.user?.groupName) {
      return security.user.groupName;
    }
    if (realUserData?.groupName) {
      return realUserData.groupName;
    }
    if (auth.user?.groupName) {
      return auth.user.groupName;
    }
    const role = (security.user?.role || realUserData?.role || auth.user?.role || "atendimento").toLowerCase();
    const labels: Record<string, string> = {
      administrador: "Administrador",
      gerente: "Gerente",
      diretor: "Diretor",
      financeiro: "Financeiro",
      fiscal: "Fiscal",
      vendedor: "Vendedor",
      caixa: "Caixa",
      balconista: "Balconista",
      estoque: "Estoque",
      compras: "Compras",
      recepcao: "Recepção",
      atendimento: "Atendimento",
      supervisor: "Supervisor",
      auditor: "Auditor",
      leitura: "Leitura",
      portal_cliente: "Portal do cliente"
    };
    return labels[role] ?? (role ? role.charAt(0).toUpperCase() + role.slice(1) : "Vendedor");
  }, [security.user, realUserData, auth.user]);

  const displayName = useMemo(() => {
    if (!fullName) return groupLabel;
    const first = fullName.split(" ").filter(Boolean)[0];
    return first || groupLabel;
  }, [fullName, groupLabel]);

  const handleLogout = async () => {
    if (loggingOut) return;
    setLoggingOut(true);
    try {
      await logout();
    } finally {
      window.location.href = "/login";
    }
  };

  const greeting = useMemo(() => {
    const hour = time ? Number(time.slice(0, 2)) : new Date().getHours();
    if (hour >= 6 && hour <= 11) return "Bom dia";
    if (hour >= 12 && hour <= 17) return "Boa tarde";
    return "Boa noite";
  }, [time]);

  const greetingTitle = useMemo(() => {
    return displayName ? `${greeting}, ${displayName}` : greeting;
  }, [displayName, greeting]);

  const results = useMemo(() => {
    const value = query.trim().toLowerCase();
    if (!value) return [];
    if (!quickLinks || !permissionsLoaded) return [];
    return quickLinks
      .filter((item) => {
        if (item.permission) {
          if (Array.isArray(item.permission)) {
            if (!item.permission.some((p) => can(p))) return false;
          } else if (!can(item.permission)) {
            return false;
          }
        }
        return `${item.group} ${item.label}`.toLowerCase().includes(value);
      })
      .slice(0, 8);
  }, [query, quickLinks, permissionsLoaded, can]);

  const handleSelect = (href: string) => {
    setQuery("");
    setIsFocused(false);
    router.push(href);
  };

  getPageContext(pathname ?? "/");
  const dateStr = getFormattedDate();

  useEffect(() => {
    const update = () => {
      const now = new Date();
      setTime(
        now.toLocaleTimeString("pt-BR", {
          hour: "2-digit",
          minute: "2-digit"
        })
      );
    };
    update();
    const id = setInterval(update, 30_000);
    return () => clearInterval(id);
  }, []);

  useEffect(() => {
    let cancelled = false;

    async function loadWeather(lat: number, lon: number) {
      try {
        const url = `https://api.open-meteo.com/v1/forecast?latitude=${lat}&longitude=${lon}&current_weather=true&timezone=auto`;
        const res = await fetch(url);
        if (!res.ok) return;
        const data = (await res.json()) as {
          current_weather?: { temperature?: number; windspeed?: number; weathercode?: number };
        };
        const t = data.current_weather?.temperature;
        if (typeof t !== "number") return;
        if (!cancelled) setWeather(`${Math.round(t)}°C`);
      } catch {
        return;
      }
    }

    runWhenIdle(() => {
      if (typeof window === "undefined") return;
      if (!navigator.geolocation) return;

      navigator.geolocation.getCurrentPosition(
        (pos) => {
          const { latitude, longitude } = pos.coords;
          loadWeather(latitude, longitude);
        },
        () => {
          return;
        },
        { enableHighAccuracy: false, timeout: 5000, maximumAge: 15 * 60 * 1000 }
      );
    });

    return () => {
      cancelled = true;
    };
  }, []);

  const handleSearchFocus = () => {
    setIsFocused(true);
    if (quickLinksLoaded) return;
    setQuickLinksLoaded(true);

    runWhenIdle(() => {
      import("@/components/layout/topbar-quick-links")
        .then((mod: QuickLinksModule) => {
          setQuickLinks(mod.QUICK_LINKS ?? []);
        })
        .catch(() => {
          setQuickLinks([]);
        });
    });
  };

  return (
    <header className="fixed top-0 right-0 left-0 md:left-[var(--sidebar-width)] z-30 flex h-[68px] w-full md:w-[calc(100%-var(--sidebar-width))] items-center justify-between gap-4 border-b border-black/5 dark:border-white/5 bg-white/70 dark:bg-[#0f1115]/80 backdrop-blur-[10px] px-4 md:px-6 shadow-[0_10px_28px_rgba(0,0,0,0.04)] dark:shadow-[0_14px_34px_rgba(0,0,0,0.45)]">
      <div className="flex min-w-0 items-center gap-4 flex-1">
        <button
          type="button"
          onClick={toggleMobileSidebar}
          className="md:hidden flex h-9 w-9 shrink-0 items-center justify-center rounded-xl border border-neutral-200 dark:border-white/10 bg-white/60 dark:bg-white/[0.04] text-muted-foreground hover:bg-neutral-100 dark:hover:bg-white/5 transition-all duration-200"
          aria-label="Abrir menu"
        >
          <Menu className="h-5 w-5" />
        </button>

        {/* Título contextual + subtítulo */}
        <div className="hidden md:block min-w-0 max-w-[280px]">
          <h2 className="text-[15px] font-semibold leading-tight tracking-tight text-foreground truncate">{greetingTitle}</h2>
          <p className="text-[12px] font-normal leading-tight text-muted-foreground truncate capitalize">
            {dateStr}
            {time ? ` · ${time}` : ""}
            {weather ? ` · ${weather}` : ""}
          </p>
        </div>
      </div>

      {/* Busca global premium (centralizada) */}
      <div className="relative w-full max-w-md flex-none">
        <div className="relative h-10">
          <input
            type="text"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            onFocus={handleSearchFocus}
            onBlur={() => setTimeout(() => setIsFocused(false), 120)}
            placeholder="Buscar páginas, menus e ações..."
            className={cn(
              "h-10 w-full rounded-full border border-neutral-200 dark:border-white/10 bg-white dark:bg-zinc-950 pl-10 pr-4 text-[13px] font-medium text-foreground placeholder:text-muted-foreground outline-none transition-all duration-200",
              "shadow-[inset_0_1px_0_rgba(255,255,255,0.75),inset_0_-1px_0_rgba(0,0,0,0.03)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.06)] focus:outline-none focus:ring-2 focus:ring-primary/18 focus:border-primary/35 dark:focus:bg-zinc-900 transition-all duration-200"
            )}
          />
          <Search className="absolute right-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
        </div>
        {isFocused && results.length > 0 && (
          <div className="absolute left-0 right-0 top-11 z-50 rounded-xl border border-border/70 bg-card py-2 shadow-lg backdrop-blur-xl">
            {results.slice(0, 6).map((item) => (
              <button
                key={`${item.group}-${item.href}`}
                type="button"
                onMouseDown={(e) => e.preventDefault()}
                onClick={() => handleSelect(item.href)}
                className="flex w-full items-center justify-between px-4 py-2 text-left text-sm hover:bg-muted/80"
              >
                <span>{item.label}</span>
                <span className="text-xs text-muted-foreground">{item.group}</span>
              </button>
            ))}
          </div>
        )}
      </div>

      {/* Ações + perfil */}
      <div className="flex items-center justify-end flex-1 shrink-0">
        <div className="flex items-center gap-2.5 rounded-full border border-black/5 dark:border-white/5 bg-white/60 dark:bg-white/[0.04] px-2.5 py-1.5 shadow-[inset_0_1px_0_rgba(255,255,255,0.55)] dark:shadow-none">
          <button
            type="button"
            onClick={toggleTheme}
            className="flex h-9 w-9 items-center justify-center rounded-full bg-neutral-100 text-muted-foreground hover:bg-neutral-200 hover:text-foreground dark:bg-white/5 dark:hover:bg-white/10 transition-all duration-200"
            aria-label="Alternar tema"
          >
            {theme === "light" ? <Moon className="h-4 w-4" /> : <Sun className="h-4 w-4" />}
          </button>

          <Button type="button" variant="ghost" onClick={()=>window.location.assign("/settings/security/mfa")} className="h-9 w-9 rounded-full" aria-label="Segurança da minha conta"><ShieldCheck className="h-4 w-4"/></Button>

          <Button
            type="button"
            variant="ghost"
            onClick={handleLogout}
            disabled={loggingOut}
            className="h-9 w-9 rounded-full text-muted-foreground hover:text-foreground"
            aria-label="Sair"
          >
            <LogOut className="h-4 w-4" />
          </Button>

          <div className="flex items-center gap-3 pl-3 ml-1 border-l border-black/5 dark:border-white/5 rounded-full pr-2.5 py-1.5 hover:bg-neutral-100/70 dark:hover:bg-white/5 transition-all duration-200">
            <div className="hidden sm:block text-right">
              <p className="text-[13px] font-medium text-foreground">{displayName}</p>
              <p className="text-[11px] text-muted-foreground/90">{groupLabel}</p>
            </div>
            <Avatar className="h-9 w-9 ring-1 ring-border/30 rounded-full">
              <AvatarFallback className="bg-primary/10 text-primary text-sm font-semibold">
                {(displayName?.[0] ?? "U").toUpperCase()}
              </AvatarFallback>
            </Avatar>
          </div>
        </div>
      </div>
    </header>
  );
}

function PdvTopbar() {
  const { theme, toggleTheme } = useTheme();
  const { toggleMobileSidebar } = useLayout();
  const { state } = usePdvSale();
  const router = useRouter();
  const auth = useAuth();
  const [time, setTime] = useState<string>("");
  const [loggingOut, setLoggingOut] = useState(false);

  useEffect(() => {
    const update = () => {
      const now = new Date();
      setTime(
        now.toLocaleTimeString("pt-BR", {
          hour: "2-digit",
          minute: "2-digit"
        })
      );
    };
    update();
    const id = setInterval(update, 30_000);
    return () => clearInterval(id);
  }, []);

  const handleLogout = async () => {
    if (loggingOut) return;
    setLoggingOut(true);
    try {
      await logout();
    } finally {
      router.replace("/login");
      router.refresh();
      setLoggingOut(false);
    }
  };

  const security = useSecurity();
  const operatorName = state.operator.name || security.user?.name || auth.user?.name || "Operador";
  const groupLabel = security.user?.isTenantDirector
    ? "Diretor"
    : (security.user?.groupName || auth.user?.groupName || "Operador PDV");
  const displayOperatorName = operatorName.split(" ").filter(Boolean)[0] || operatorName;
  const isOpen = state.cashRegisterStatus === "open";

  return (
    <header className="fixed top-0 right-0 left-0 md:left-[var(--sidebar-width)] z-30 flex h-[68px] w-full md:w-[calc(100%-var(--sidebar-width))] items-center justify-between gap-4 border-b border-black/5 dark:border-white/5 bg-white/70 dark:bg-[#0f1115]/80 backdrop-blur-[10px] px-4 md:px-6 shadow-[0_10px_28px_rgba(0,0,0,0.04)] dark:shadow-[0_14px_34px_rgba(0,0,0,0.45)]">
      {/* Lado Esquerdo: Menu Mobile & Status do Caixa */}
      <div className="flex min-w-0 items-center gap-4">
        <button
          type="button"
          onClick={toggleMobileSidebar}
          className="md:hidden flex h-9 w-9 shrink-0 items-center justify-center rounded-xl border border-neutral-200 dark:border-white/10 bg-white/60 dark:bg-white/[0.04] text-muted-foreground hover:bg-neutral-100 dark:hover:bg-white/5 transition-all duration-200"
          aria-label="Abrir menu"
        >
          <Menu className="h-5 w-5" />
        </button>

        {/* Indicador Elegante de Status de Caixa */}
        <div className="flex items-center gap-3">
          <div
            className={cn(
              "flex items-center gap-2 rounded-full px-3 py-1.5 text-xs font-semibold tracking-wide border transition-all duration-200 shadow-sm",
              isOpen
                ? "bg-emerald-500/10 text-emerald-700 dark:text-emerald-300 border-emerald-500/20 ring-1 ring-emerald-500/10"
                : "bg-rose-500/10 text-rose-700 dark:text-rose-300 border-rose-500/20 ring-1 ring-rose-500/10"
            )}
          >
            <span className="relative flex h-2 w-2">
              {isOpen && (
                <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-75" />
              )}
              <span
                className={cn(
                  "relative inline-flex rounded-full h-2 w-2",
                  isOpen ? "bg-emerald-500" : "bg-rose-500"
                )}
              />
            </span>
            <span>{isOpen ? "Caixa Aberto" : "Caixa Fechado"}</span>
          </div>

          <div className="hidden lg:block text-xs text-muted-foreground font-medium border-l border-neutral-200 dark:border-white/10 pl-3">
            <span>Operador: </span>
            <strong className="text-foreground font-semibold">{displayOperatorName}</strong>
          </div>
        </div>
      </div>

      {/* Relógio, Tema e Ações de Perfil */}
      <div className="flex items-center justify-end flex-1 shrink-0">
        <div className="flex items-center gap-2.5 rounded-full border border-black/5 dark:border-white/5 bg-white/60 dark:bg-white/[0.04] px-2.5 py-1.5 shadow-[inset_0_1px_0_rgba(255,255,255,0.55)] dark:shadow-none">
          <div className="hidden items-center gap-1.5 px-2 text-[12px] font-semibold text-muted-foreground lg:flex">
            <Clock3 className="h-3.5 w-3.5" />
            <span>{time || "--:--"}</span>
          </div>

          <button
            type="button"
            onClick={toggleTheme}
            className="flex h-9 w-9 items-center justify-center rounded-full bg-neutral-100 text-muted-foreground hover:bg-neutral-200 hover:text-foreground dark:bg-white/5 dark:hover:bg-white/10 transition-all duration-200"
            aria-label="Alternar tema"
          >
            {theme === "light" ? <Moon className="h-4 w-4" /> : <Sun className="h-4 w-4" />}
          </button>

          <Button type="button" variant="ghost" onClick={()=>window.location.assign("/settings/security/mfa")} className="h-9 w-9 rounded-full" aria-label="Segurança da minha conta"><ShieldCheck className="h-4 w-4"/></Button>

          <Button
            type="button"
            variant="ghost"
            onClick={handleLogout}
            disabled={loggingOut}
            className="h-9 w-9 rounded-full text-muted-foreground hover:text-foreground"
            aria-label="Sair"
          >
            <LogOut className="h-4 w-4" />
          </Button>

          <div className="flex items-center gap-3 pl-3 ml-1 border-l border-black/5 dark:border-white/5 rounded-full pr-2.5 py-1.5 hover:bg-neutral-100/70 dark:hover:bg-white/5 transition-all duration-200">
            <div className="hidden sm:block text-right">
              <p className="text-[13px] font-semibold text-foreground">{displayOperatorName}</p>
              <p className="text-[11px] font-medium text-muted-foreground">{groupLabel}</p>
            </div>
            <Avatar className="h-9 w-9 ring-1 ring-border/30 rounded-full">
              <AvatarFallback className="bg-primary/10 text-primary text-sm font-bold">
                {(displayOperatorName?.[0] ?? "O").toUpperCase()}
              </AvatarFallback>
            </Avatar>
          </div>
        </div>
      </div>
    </header>
  );
}

