"use client";

import * as React from "react";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { useUserPermissions } from "@/hooks/useUserPermissions";
import type { Profile } from "@/types/permissions";

interface RoleSelectionTabProps {
  userId: string;
  onRoleSelected: (roleId: string) => void;
}

export function RoleSelectionTab({ userId, onRoleSelected }: RoleSelectionTabProps) {
  const { roles, selectedRole, loadRolePermissions, isLoading, error } = useUserPermissions(userId);

  // Calcular contagem de módulos e permissões para cada perfil
  const roleStats = React.useMemo(() => {
    const stats = new Map<string, { modules: Set<string>; permissions: number }>();
    roles.forEach((role) => {
      stats.set(role.id, { modules: new Set(), permissions: 0 });
    });
    return stats;
  }, [roles]);

  const handleRoleClick = (roleId: string) => {
    loadRolePermissions(roleId);
    onRoleSelected(roleId);
  };

  if (isLoading) {
    return (
      <div className="flex items-center justify-center py-12">
        <div className="text-muted-foreground">Carregando perfis...</div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex items-center justify-center py-12">
        <div className="text-destructive">Erro ao carregar perfis.</div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="space-y-2">
        <h3 className="text-lg font-semibold">Perfil e tipo</h3>
        <p className="text-sm text-muted-foreground">
          Selecione um perfil para carregar as permissões base
        </p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {roles.map((role) => (
          <Card
            key={role.id}
            className={`cursor-pointer transition-all hover:shadow-md ${
              selectedRole?.id === role.id ? "ring-2 ring-primary" : ""
            }`}
            onClick={() => handleRoleClick(role.id)}
          >
            <CardHeader className="pb-3">
              <div className="flex items-start justify-between">
                <CardTitle className="text-base">{role.name}</CardTitle>
                <Badge variant={role.isSystem ? "default" : "secondary"}>
                  {role.isSystem ? "Sistema" : "Personalizado"}
                </Badge>
              </div>
              <CardDescription className="text-sm">
                {role.description}
              </CardDescription>
            </CardHeader>
            <CardContent>
              <div className="text-xs text-muted-foreground">
                {/* TODO: Calcular contagem real de módulos e permissões */}
                <span>Nível hierárquico: {role.hierarchyLevel}</span>
              </div>
            </CardContent>
          </Card>
        ))}

        {/* Card extra para criar novo perfil */}
        <Card
          className="cursor-pointer transition-all hover:shadow-md border-dashed flex items-center justify-center min-h-[140px]"
          onClick={() => {
            // TODO: Abrir modal para criar perfil personalizado
          }}
        >
          <CardContent className="text-center">
            <div className="text-2xl mb-2">+</div>
            <div className="text-sm font-medium">Novo perfil</div>
            <div className="text-xs text-muted-foreground">Criar perfil personalizado</div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
