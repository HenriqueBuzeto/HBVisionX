"use client";

import { createContext, useContext, useEffect, useMemo, useState } from "react";
import { safeGetItem, safeSetItem } from "@/lib/storage";
import { storageKeys } from "@/lib/storageKeys";

type LayoutContextValue = {
  isMobileSidebarOpen: boolean;
  openMobileSidebar: () => void;
  closeMobileSidebar: () => void;
  toggleMobileSidebar: () => void;
  isSidebarCollapsed: boolean;
  toggleSidebarCollapsed: () => void;
};

const LayoutContext = createContext<LayoutContextValue | undefined>(undefined);

export function LayoutProvider({ children }: { children: React.ReactNode }) {
  const [isMobileSidebarOpen, setIsMobileSidebarOpen] = useState(false);
  const [isSidebarCollapsed, setIsSidebarCollapsed] = useState(false);

  useEffect(() => {
    const raw = safeGetItem(storageKeys.sidebarCollapsed);
    if (raw === "true" || raw === "false") setIsSidebarCollapsed(raw === "true");
  }, []);

  useEffect(() => {
    const width = isSidebarCollapsed ? "72px" : "260px";
    document.documentElement.style.setProperty("--sidebar-width", width);
  }, [isSidebarCollapsed]);

  useEffect(() => {
    try {
      safeSetItem(storageKeys.sidebarCollapsed, String(isSidebarCollapsed));
    } catch {
      // ignore
    }
  }, [isSidebarCollapsed]);

  const value = useMemo<LayoutContextValue>(
    () => ({
      isMobileSidebarOpen,
      openMobileSidebar: () => setIsMobileSidebarOpen(true),
      closeMobileSidebar: () => setIsMobileSidebarOpen(false),
      toggleMobileSidebar: () => setIsMobileSidebarOpen((prev) => !prev),
      isSidebarCollapsed,
      toggleSidebarCollapsed: () => setIsSidebarCollapsed((prev) => !prev)
    }),
    [isMobileSidebarOpen, isSidebarCollapsed]
  );

  return (
    <LayoutContext.Provider value={value}>
      {children}
    </LayoutContext.Provider>
  );
}

export function useLayout() {
  const ctx = useContext(LayoutContext);
  if (!ctx) throw new Error("useLayout must be used within LayoutProvider");
  return ctx;
}

