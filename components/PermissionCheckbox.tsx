"use client";

import * as React from "react";
import { Check } from "lucide-react";
import { cn } from "@/lib/utils";

interface PermissionCheckboxProps {
  checked: boolean;
  customized: boolean;
  onChange: () => void;
  disabled?: boolean;
  size?: "sm" | "md";
}

export function PermissionCheckbox({
  checked,
  customized,
  onChange,
  disabled = false,
  size = "sm"
}: PermissionCheckboxProps) {
  const sizeClasses = size === "sm" ? "w-4 h-4" : "w-5 h-5";
  const iconSize = size === "sm" ? "w-3 h-3" : "w-4 h-4";

  // Verde = permissão ativa (do perfil ou override)
  // Âmbar = customizado (difere do perfil base)
  // Cinza = sem permissão
  const getBgColor = () => {
    if (!checked) return "bg-gray-200 dark:bg-gray-700";
    if (customized) return "bg-amber-500";
    return "bg-green-500";
  };

  const getBorderColor = () => {
    if (!checked) return "border-gray-300 dark:border-gray-600";
    if (customized) return "border-amber-600";
    return "border-green-600";
  };

  return (
    <button
      type="button"
      onClick={onChange}
      disabled={disabled}
      className={cn(
        "flex items-center justify-center rounded border transition-colors",
        sizeClasses,
        getBgColor(),
        getBorderColor(),
        disabled && "opacity-50 cursor-not-allowed",
        !disabled && "hover:opacity-80 cursor-pointer"
      )}
      aria-checked={checked}
      role="checkbox"
    >
      {checked && <Check className={cn("text-white", iconSize)} />}
    </button>
  );
}
