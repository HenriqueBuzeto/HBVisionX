"use client";

import * as React from "react";
import { ChevronDown, ChevronRight, Check, X } from "lucide-react";
import { cn } from "@/lib/utils";
import { PermissionCheckbox } from "./PermissionCheckbox";
import type { ModuleConfig, SubmoduleConfig, PermissionAction } from "@/types/permissions";

interface PermissionAccordionProps {
  moduleConfig: ModuleConfig;
  effectivePermissions: Record<string, boolean>;
  rolePermissions: Record<string, boolean>;
  overrides: Record<string, boolean>;
  onTogglePermission: (permissionCode: string) => void;
  onMarkAllModule: (module: string, granted: boolean) => void;
  onMarkAllSubmodule: (module: string, resource: string, granted: boolean) => void;
}

const ACTIONS: PermissionAction[] = ["visualizar", "criar", "editar", "excluir", "aprovar", "exportar"];

export function PermissionAccordion({
  moduleConfig,
  effectivePermissions,
  rolePermissions,
  overrides,
  onTogglePermission,
  onMarkAllModule,
  onMarkAllSubmodule,
}: PermissionAccordionProps) {
  const [expanded, setExpanded] = React.useState(true);

  const getPermissionCode = (resource: string, action: PermissionAction) => {
    // Converte resource com underscores para camelCase no code
    const camelCaseResource = resource.replace(/_/g, "");
    return `${moduleConfig.module}.${camelCaseResource}.${action}`;
  };

  const isCustomized = (code: string) => {
    return overrides[code] !== undefined && overrides[code] !== rolePermissions[code];
  };

  const countActivePermissions = (submodule: SubmoduleConfig) => {
    return ACTIONS.filter(action => {
      const code = getPermissionCode(submodule.resource, action);
      return effectivePermissions[code];
    }).length;
  };

  const countTotalPermissions = () => {
    return moduleConfig.submodules.length * ACTIONS.length;
  };

  const countActiveModulePermissions = () => {
    return moduleConfig.submodules.reduce((acc, submodule) => {
      return acc + countActivePermissions(submodule);
    }, 0);
  };

  return (
    <div className="border rounded-lg overflow-hidden">
      {/* Header do módulo */}
      <button
        onClick={() => setExpanded(!expanded)}
        className="w-full flex items-center justify-between p-4 bg-muted/50 hover:bg-muted transition-colors"
      >
        <div className="flex items-center gap-3">
          {expanded ? (
            <ChevronDown className="w-4 h-4 text-muted-foreground" />
          ) : (
            <ChevronRight className="w-4 h-4 text-muted-foreground" />
          )}
          <span className="font-medium">{moduleConfig.displayName}</span>
          <span className="text-sm text-muted-foreground">
            ({countActiveModulePermissions()}/{countTotalPermissions()} ativas)
          </span>
        </div>
        <div className="flex items-center gap-2">
          <button
            onClick={(e) => {
              e.stopPropagation();
              onMarkAllModule(moduleConfig.module, true);
            }}
            className="text-xs px-2 py-1 rounded hover:bg-green-100 dark:hover:bg-green-900 text-green-700 dark:text-green-300"
          >
            Marcar todos
          </button>
          <button
            onClick={(e) => {
              e.stopPropagation();
              onMarkAllModule(moduleConfig.module, false);
            }}
            className="text-xs px-2 py-1 rounded hover:bg-red-100 dark:hover:bg-red-900 text-red-700 dark:text-red-300"
          >
            Desmarcar
          </button>
        </div>
      </button>

      {/* Conteúdo do accordion */}
      {expanded && (
        <div className="divide-y">
          {moduleConfig.submodules.map((submodule) => (
            <div key={submodule.resource} className="p-4">
              {/* Header do submódulo */}
              <div className="flex items-center justify-between mb-3">
                <span className="font-medium text-sm">{submodule.displayName}</span>
                <div className="flex items-center gap-2">
                  <span className="text-xs text-muted-foreground">
                    {countActivePermissions(submodule)}/{ACTIONS.length} ativas
                  </span>
                  <button
                    onClick={() => onMarkAllSubmodule(moduleConfig.module, submodule.resource, true)}
                    className="text-xs px-2 py-1 rounded hover:bg-green-100 dark:hover:bg-green-900 text-green-700 dark:text-green-300"
                  >
                    Marcar
                  </button>
                  <button
                    onClick={() => onMarkAllSubmodule(moduleConfig.module, submodule.resource, false)}
                    className="text-xs px-2 py-1 rounded hover:bg-red-100 dark:hover:bg-red-900 text-red-700 dark:text-red-300"
                  >
                    Desmarcar
                  </button>
                </div>
              </div>

              {/* Tabela de permissões */}
              <div className="overflow-x-auto">
                <table className="w-full text-sm">
                  <thead>
                    <tr className="text-muted-foreground text-xs">
                      <th className="text-left py-2 px-2">Ação</th>
                      {ACTIONS.map((action) => (
                        <th key={action} className="text-center py-2 px-2 capitalize">
                          {action}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    <tr className="border-t">
                      <td className="py-2 px-2 font-medium">{submodule.displayName}</td>
                      {ACTIONS.map((action) => {
                        const code = getPermissionCode(submodule.resource, action);
                        const checked = effectivePermissions[code] ?? false;
                        const customized = isCustomized(code);
                        return (
                          <td key={action} className="py-2 px-2 text-center">
                            <PermissionCheckbox
                              checked={checked}
                              customized={customized}
                              onChange={() => onTogglePermission(code)}
                            />
                          </td>
                        );
                      })}
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
