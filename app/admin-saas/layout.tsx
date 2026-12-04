"use client";

import React, { useState, useEffect } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import {
  LayoutDashboard,
  Users,
  DollarSign,
  Database,
  RefreshCw,
  LogOut,
  Shield,
  Menu,
  X,
  Bell,
  FileText,
  KeyRound,
  Receipt,
  Clock,
  History,
  ShieldCheck,
  Search,
  Ticket
} from "lucide-react";

export default function AdminSaasLayout({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const [isSidebarOpen, setIsSidebarOpen] = useState(true);
  const [adminName, setAdminName] = useState("Admin Master");

  useEffect(() => {
    document.title = "HBVisionX - Admin Control Plane";
    
    function loadAdminName() {
      try {
        const userStr = localStorage.getItem("admin_user");
        if (userStr) {
          const u = JSON.parse(userStr);
          if (u.name) setAdminName(u.name);
        }
      } catch {
        // ignore
      }
    }

    loadAdminName();
    window.addEventListener("admin_user_updated", loadAdminName);
    window.addEventListener("storage", loadAdminName);

    return () => {
      window.removeEventListener("admin_user_updated", loadAdminName);
      window.removeEventListener("storage", loadAdminName);
    };
  }, []);
  const [isNotificationsOpen, setIsNotificationsOpen] = useState(false);
  const [notifications, setNotifications] = useState([
    { id: 1, text: "Backup diário concluído com sucesso na nuvem.", time: "há 5 min", unread: true },
    { id: 2, text: "Nova migração mapeada em Sandbox para HB Studio.", time: "há 15 min", unread: true },
    { id: 3, text: "Telemetria global está com Score 100/100.", time: "há 1 hora", unread: false }
  ]);
  const hasUnread = notifications.some(n => n.unread);

  // Skip layout on login page
  if (pathname === "/admin-saas/login" || pathname === "/adminhbvisionx/login") {
    return <>{children}</>;
  }

  const menuItems = [
    { label: "Dashboard CEO", href: "/adminhbvisionx/dashboard", icon: LayoutDashboard },
    { label: "Empresas & Redes", href: "/adminhbvisionx/tenants", icon: Users },
    { label: "Contratos HBVision X", href: "/adminhbvisionx/contracts", icon: FileText },
    { label: "Cobranças & Pix", href: "/adminhbvisionx/finance/cobrancas", icon: Receipt },
    { label: "Cupons", href: "/adminhbvisionx/coupons", icon: Ticket },
    { label: "Modo Confiança", href: "/adminhbvisionx/finance/modo-confianca", icon: Clock },
    { label: "Backups HBVision X", href: "/adminhbvisionx/backups", icon: Database },
    { label: "Transfer & Migração", href: "/adminhbvisionx/transfer", icon: RefreshCw },
    { label: "Equipe & Perfis", href: "/adminhbvisionx/users", icon: Shield },
    { label: "Trilha de Auditoria", href: "/adminhbvisionx/audit", icon: History }
  ];

  const handleLogout = () => {
    localStorage.removeItem("admin_token");
    localStorage.removeItem("admin_user");
    router.push("/adminhbvisionx/login");
  };

  const initialLetter = adminName.trim().charAt(0).toUpperCase() || "A";

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 flex flex-col font-sans">
      {/* Header */}
      <header className="h-16 border-b border-slate-800 bg-slate-900/50 backdrop-blur-md flex items-center justify-between px-6 sticky top-0 z-50">
        {/* Left: logo & toggle button */}
        <div className="flex items-center gap-4 w-1/4">
          <button
            onClick={() => setIsSidebarOpen(!isSidebarOpen)}
            className="p-2 hover:bg-slate-800 rounded-lg text-slate-400 hover:text-slate-100 transition-colors"
          >
            {isSidebarOpen ? <X size={20} /> : <Menu size={20} />}
          </button>
          <div className="flex items-center gap-2">
            <div className="h-8 w-8 rounded-lg bg-gradient-to-tr from-cyan-500 to-blue-600 flex items-center justify-center font-bold text-slate-950">
              {initialLetter}
            </div>
            <span className="font-semibold tracking-wide text-lg bg-gradient-to-r from-slate-100 to-slate-400 bg-clip-text text-transparent">
              HBVisionX
            </span>
          </div>
        </div>

        {/* Center: Global Search */}
        <div className="relative hidden md:flex justify-center flex-1 max-w-lg">
          <div className="relative w-80">
            <Search className="absolute left-3 top-2.5 text-slate-500" size={16} />
            <input
              type="text"
              placeholder="Buscar empresa ou CNPJ..."
              className="pl-9 pr-4 py-1.5 bg-slate-900 border border-slate-800 rounded-lg text-sm text-slate-300 placeholder-slate-500 focus:outline-none focus:border-cyan-500 transition-colors w-full"
            />
          </div>
        </div>

        {/* Right: Profile info & Notifications */}
        <div className="flex items-center justify-end gap-4 w-1/4">
          <div className="relative">
            <button
              onClick={() => setIsNotificationsOpen(!isNotificationsOpen)}
              className="relative p-2 text-slate-400 hover:text-slate-100 hover:bg-slate-800 rounded-lg transition-all"
            >
              <Bell size={18} />
              {hasUnread && (
                <span className="absolute top-1.5 right-1.5 h-2 w-2 rounded-full bg-cyan-500 animate-pulse"></span>
              )}
            </button>

            {isNotificationsOpen && (
              <div className="absolute right-0 mt-2 w-80 bg-slate-900 border border-slate-800 rounded-xl shadow-2xl z-50 p-4 space-y-3">
                <div className="flex items-center justify-between border-b border-slate-800 pb-2">
                  <h4 className="text-xs font-bold text-slate-250 uppercase tracking-wider">Notificações</h4>
                  <button
                    onClick={() => {
                      setNotifications(notifications.map(n => ({ ...n, unread: false })));
                    }}
                    className="text-[9px] text-cyan-400 hover:underline font-bold"
                  >
                    Marcar lidas
                  </button>
                </div>
                <div className="space-y-2 max-h-60 overflow-y-auto">
                  {notifications.map(n => (
                    <div key={n.id} className={`p-2.5 rounded-lg text-xs transition-colors ${n.unread ? 'bg-slate-850/50' : 'bg-transparent opacity-60'}`}>
                      <p className="text-slate-200">{n.text}</p>
                      <span className="text-[9px] text-slate-500 block mt-1">{n.time}</span>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>

          <div className="h-6 w-px bg-slate-800"></div>

          <div className="flex items-center gap-3">
            <div className="text-right hidden sm:block">
              <p className="text-xs text-slate-400">Logado como</p>
              <p className="text-sm font-medium text-slate-200">{adminName}</p>
            </div>
            <div className="h-9 w-9 rounded-full bg-gradient-to-tr from-cyan-500/20 to-blue-600/20 border border-cyan-500/40 flex items-center justify-center font-bold text-cyan-400">
              {initialLetter}
            </div>
          </div>
        </div>
      </header>

      {/* Main Body */}
      <div className="flex flex-1">
        {/* Sidebar */}
        <aside
          className={`${
            isSidebarOpen ? "w-64" : "w-0 overflow-hidden"
          } transition-all duration-300 border-r border-slate-900 bg-slate-900/30 flex flex-col justify-between shrink-0`}
        >
          <div className="py-6 px-4 space-y-6">
            <p className="text-[10px] font-bold uppercase tracking-widest text-slate-500 px-3">Navegação Geral</p>
            <nav className="space-y-1">
              {menuItems.map((item) => {
                const targetKey = item.href.replace("/adminhbvisionx/", "").replace("/admin-saas/", "");
                const currentKey = (pathname || "").replace("/adminhbvisionx/", "").replace("/admin-saas/", "");
                const isActive = currentKey.startsWith(targetKey);
                return (
                  <Link
                    key={item.href}
                    href={item.href}
                    className={`flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-all ${
                      isActive
                        ? "bg-cyan-500/10 text-cyan-400 border-l-2 border-cyan-500"
                        : "text-slate-400 hover:text-slate-100 hover:bg-slate-900/50"
                    }`}
                  >
                    <item.icon size={18} />
                    <span>{item.label}</span>
                  </Link>
                );
              })}
            </nav>
          </div>

          {/* Footer Actions */}
          <div className="p-4 border-t border-slate-900 bg-slate-950/40">
            <button
              onClick={handleLogout}
              className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium text-rose-400 hover:text-rose-300 hover:bg-rose-950/10 transition-all"
            >
              <LogOut size={18} />
              <span>Sair do Painel</span>
            </button>
          </div>
        </aside>

        {/* Content Area */}
        <main className="flex-1 p-8 bg-slate-950/90 overflow-x-hidden">
          {children}
        </main>
      </div>
    </div>
  );
}
