"use client";

import { createContext, useContext, useEffect, useState } from "react";
import { safeGetItem, safeSetItem } from "@/lib/storage";
import { storageKeys } from "@/lib/storageKeys";

type Theme = "light" | "dark";

type ThemeContextValue = {
  theme: Theme;
  toggleTheme: () => void;
  setTheme: (theme: Theme) => void;
};

const ThemeContext = createContext<ThemeContextValue | undefined>(undefined);

export function ThemeProvider({ children }: { children: React.ReactNode }) {
  const [theme, setThemeState] = useState<Theme>("light");

  useEffect(() => {
    const stored = safeGetItem(storageKeys.theme) as Theme | null;
    if (stored === "light" || stored === "dark") {
      applyTheme(stored);
      setThemeState(stored);
      return;
    }

    // futuro: usar preferência do sistema operacional
    applyTheme("light");
    setThemeState("light");
  }, []);

  const applyTheme = (value: Theme) => {
    const root = window.document.documentElement;
    root.classList.add("theme-transitioning");
    root.classList.remove("light", "dark");
    root.classList.add(value);
    requestAnimationFrame(() => {
      requestAnimationFrame(() => {
        root.classList.remove("theme-transitioning");
      });
    });
  };

  const setTheme = (value: Theme) => {
    setThemeState(value);
    safeSetItem(storageKeys.theme, value);
    applyTheme(value);
  };

  const toggleTheme = () => {
    setTheme(theme === "light" ? "dark" : "light");
  };

  return (
    <ThemeContext.Provider value={{ theme, toggleTheme, setTheme }}>
      {children}
    </ThemeContext.Provider>
  );
}

export function useTheme() {
  const ctx = useContext(ThemeContext);
  if (!ctx) {
    throw new Error("useTheme must be used within ThemeProvider");
  }
  return ctx;
}

