"use client";

import * as React from "react";
import { Button } from "@/components/ui/button";
import { PermissionAccordion } from "./PermissionAccordion";
import { useUserPermissions } from "@/hooks/useUserPermissions";
import { MODULE_CONFIGS } from "@/types/permissions";

interface UserPermissionsTabProps {
  userId: string;
}

export function UserPermissionsTab({ userId }: UserPermissionsTabProps) {
  const {
    state,
    effectivePermissions,
    selectedRole,
    customizedCount,
    roles,
    permissions,
    isLoading,
    error,
    loadRolePermissions,
    togglePermission,
    markAllModulePermissions,
    markAllSubmodulePermissions,
    resetToRolePermissions,
    saveOverrides,
    isSaving,
    saveError,
  } = useUserPermissions(userId);

  const handleSave = async () => {
    try {
      await saveOverrides();
      // TODO: Adicionar toast quando disponível
    } catch (err) {
      // TODO: Adicionar toast de erro quando disponível
    }
  };

  const handleRoleSelect = (roleId: string) => {
    loadRolePermissions(roleId);
    // TODO: Adicionar toast quando disponível
  };

  if (isLoading) {
    return (
      <div className="flex items-center justify-center py-12">
        <div className="text-muted-foreground">Carregando permissões...</div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex items-center justify-center py-12">
        <div className="text-destructive">Erro ao carregar permissões.</div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="space-y-2">
        <h3 className="text-lg font-semibold">Permissões Customizadas</h3>
        {selectedRole ? (
          <div className="space-y-1">
            <div className="text-sm text-muted-foreground">
              Perfil base: <span className="font-medium text-foreground">{selectedRole.name}</span>
            </div>
            <div className="text-xs text-muted-foreground">
              Alterações aqui sobrescrevem individualmente as permissões do perfil
            </div>
          </div>
        ) : (
          <div className="text-sm text-muted-foreground">
            Selecione um perfil para carregar as permissões base
          </div>
        )}
      </div>

      {/* Botões de ação globais */}
      <div className="flex items-center gap-2">
        <Button
          variant="outline"
          size="sm"
          onClick={() => markAllModulePermissions("all", true)}
          disabled={!selectedRole}
        >
          Marcar todos
        </Button>
        <Button
          variant="outline"
          size="sm"
          onClick={() => markAllModulePermissions("all", false)}
          disabled={!selectedRole}
        >
          Desmarcar todos
        </Button>
        <Button
          variant="outline"
          size="sm"
          onClick={resetToRolePermissions}
          disabled={!selectedRole || customizedCount === 0}
        >
          Redefinir para perfil
        </Button>
      </div>

      {/* Accordions por módulo */}
      <div className="space-y-4">
        {MODULE_CONFIGS.map((moduleConfig) => (
          <PermissionAccordion
            key={moduleConfig.module}
            moduleConfig={moduleConfig}
            effectivePermissions={effectivePermissions}
            rolePermissions={state.rolePermissions}
            overrides={state.overrides}
            onTogglePermission={togglePermission}
            onMarkAllModule={markAllModulePermissions}
            onMarkAllSubmodule={markAllSubmodulePermissions}
          />
        ))}
      </div>

      {/* Footer */}
      <div className="flex items-center justify-between pt-4 border-t">
        <div className="text-sm text-muted-foreground">
          {customizedCount > 0 ? (
            <span>{customizedCount} permissão(ões) customizada(s) vs perfil {selectedRole?.name}</span>
          ) : (
            <span>Sem customizações — usando permissões do perfil {selectedRole?.name}</span>
          )}
        </div>
        <div className="flex items-center gap-2">
          <Button
            variant="outline"
            onClick={resetToRolePermissions}
            disabled={!state.isDirty}
          >
            Cancelar
          </Button>
          <Button
            onClick={handleSave}
            disabled={!state.isDirty || isSaving}
          >
            {isSaving ? "Salvando..." : "Salvar permissões"}
          </Button>
        </div>
      </div>

      {saveError && (
        <div className="text-sm text-destructive">
          Erro ao salvar: {saveError.message}
        </div>
      )}
    </div>
  );
}
