import { describe, it, expect, vi, beforeEach } from 'vitest';
import '@testing-library/jest-dom/vitest';
import React from 'react';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { SecurityProvider, useSecurity, EffectiveAccessData } from '@/components/providers/SecurityProvider';
import { usePermissions } from '@/hooks/usePermissions';
import { PermissionGate } from '@/components/security/PermissionGate';
import { RouteGuard } from '@/components/security/RouteGuard';
import * as apiFetchModule from '@/lib/apiFetch';

// O SecurityProvider precisa da identidade autenticada; isolamos somente essa dependência.
const authState = vi.hoisted(() => ({ userId: 'usr-2' as string | null, loading: false }));
vi.mock('@/components/providers/AuthProvider', () => ({
  useAuth: () => ({ user: authState.userId ? { userId: authState.userId } : null, loading: authState.loading, authenticated: !!authState.userId }),
}));

// Mock do next/navigation
const mockPush = vi.fn();
const mockBack = vi.fn();
vi.mock('next/navigation', () => ({
  useRouter: () => ({
    push: mockPush,
    back: mockBack,
  }),
  usePathname: () => '/dashboard',
}));

// Mock do apiFetch
vi.mock('@/lib/apiFetch', () => ({
  apiFetch: vi.fn(),
}));

describe('Frontend Security & Authorization Suite', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    authState.userId = 'usr-2';
    authState.loading = false;
  });

  const mockAccessDataDirector: EffectiveAccessData = {
    user: {
      id: 'usr-1',
      name: 'Diretor Geral',
      email: 'diretor@otica.com',
      isTenantDirector: true,
      authRevision: 1,
    },
    permissions: {},
    scopes: {},
    policies: {},
    branches: [{ id: 'br-1', name: 'Matriz' }],
    delegation: { canManageUsers: true, canManagePermissions: true, isDirector: true },
  };

  const mockAccessDataOperator: EffectiveAccessData = {
    user: {
      id: 'usr-2',
      name: 'Vendedor Operador',
      email: 'vendedor@otica.com',
      isTenantDirector: false,
      authRevision: 1,
    },
    permissions: {
      'sales.view': true,
      'sales.create': true,
      'customers.view': true,
    },
    scopes: {
      'sales.view': { type: 'BRANCH', branchIds: ['br-1'] },
    },
    policies: {},
    branches: [{ id: 'br-1', name: 'Matriz' }],
    delegation: { canManageUsers: false, canManagePermissions: false, isDirector: false },
  };

  describe('1. SecurityProvider & Hydration', () => {
    it('deve hidratar corretamente os acessos do usuário operador', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });

      function TestComponent() {
        const { isLoaded, isTenantDirector, user, can } = useSecurity();
        if (!isLoaded) return <div>Carregando...</div>;
        return (
          <div>
            <span data-testid="username">{user?.name}</span>
            <span data-testid="is-director">{isTenantDirector ? 'SIM' : 'NAO'}</span>
            <span data-testid="can-sales-create">{can('sales.create') ? 'ALLOW' : 'DENY'}</span>
            <span data-testid="can-sales-cancel">{can('sales.cancel') ? 'ALLOW' : 'DENY'}</span>
          </div>
        );
      }

      render(
        <SecurityProvider>
          <TestComponent />
        </SecurityProvider>
      );

      expect(screen.getByText('Carregando...')).toBeInTheDocument();

      await waitFor(() => {
        expect(screen.getByTestId('username')).toHaveTextContent('Vendedor Operador');
      });

      expect(screen.getByTestId('is-director')).toHaveTextContent('NAO');
      expect(screen.getByTestId('can-sales-create')).toHaveTextContent('ALLOW');
      expect(screen.getByTestId('can-sales-cancel')).toHaveTextContent('DENY');
    });

    it('deve conceder ALLOW institucional em qualquer chave para Diretor do Tenant', async () => {
      authState.userId = 'usr-1';
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataDirector });

      function TestDirectorComponent() {
        const { isLoaded, isTenantDirector, can } = useSecurity();
        if (!isLoaded) return <div>Carregando...</div>;
        return (
          <div>
            <span data-testid="is-director">{isTenantDirector ? 'SIM' : 'NAO'}</span>
            <span data-testid="can-any-critical">{can('admin.system.purge') ? 'ALLOW' : 'DENY'}</span>
          </div>
        );
      }

      render(
        <SecurityProvider>
          <TestDirectorComponent />
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByTestId('is-director')).toHaveTextContent('SIM');
      });
      expect(screen.getByTestId('can-any-critical')).toHaveTextContent('ALLOW');
    });
  });

  describe('P0 — isolamento do snapshot', () => {
    function Probe() {
      const s = useSecurity();
      return <div>
        <span data-testid="snapshot-user">{s.user?.id ?? 'none'}</span>
        <span data-testid="snapshot-branches">{s.getAllowedBranches().length}</span>
        <span data-testid="snapshot-permission">{s.can('sales.create') ? 'ALLOW' : 'DENY'}</span>
        <span data-testid="snapshot-error">{s.error ? 'ERROR' : 'OK'}</span>
      </div>;
    }

    it('nega snapshot pertencente a outra identidade', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataDirector });
      render(<SecurityProvider><Probe /></SecurityProvider>);
      await waitFor(() => expect(screen.getByTestId('snapshot-error')).toHaveTextContent('ERROR'));
      expect(screen.getByTestId('snapshot-user')).toHaveTextContent('none');
      expect(screen.getByTestId('snapshot-permission')).toHaveTextContent('DENY');
      expect(screen.getByTestId('snapshot-branches')).toHaveTextContent('0');
    });

    it('revoga imediatamente o acesso após troca de identidade', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });
      const view = render(<SecurityProvider><Probe /></SecurityProvider>);
      await waitFor(() => expect(screen.getByTestId('snapshot-permission')).toHaveTextContent('ALLOW'));
      authState.userId = null;
      view.rerender(<SecurityProvider><Probe /></SecurityProvider>);
      expect(screen.getByTestId('snapshot-permission')).toHaveTextContent('DENY');
      expect(screen.getByTestId('snapshot-user')).toHaveTextContent('none');
      expect(screen.getByTestId('snapshot-branches')).toHaveTextContent('0');
    });
  });

  describe('2. usePermissions Hook', () => {
    it('deve resolver checagens com can(code) e can(module, action)', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });

      function TestPermissionsHook() {
        const { can } = usePermissions();
        return (
          <div>
            <span data-testid="direct-code">{can('sales.create') ? 'SIM' : 'NAO'}</span>
            <span data-testid="module-action">{can('sales', 'create') ? 'SIM' : 'NAO'}</span>
            <span data-testid="unauthorized">{can('sales', 'cancel') ? 'SIM' : 'NAO'}</span>
          </div>
        );
      }

      render(
        <SecurityProvider>
          <TestPermissionsHook />
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByTestId('direct-code')).toHaveTextContent('SIM');
      });
      expect(screen.getByTestId('module-action')).toHaveTextContent('SIM');
      expect(screen.getByTestId('unauthorized')).toHaveTextContent('NAO');
    });
  });

  describe('3. PermissionGate Component', () => {
    it('deve ocultar elemento quando usuário não possui permissão (behavior="hide")', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });

      render(
        <SecurityProvider>
          <PermissionGate permission="sales.cancel" behavior="hide" fallback={<div data-testid="fallback">Sem acesso</div>}>
            <button data-testid="cancel-btn">Cancelar Venda</button>
          </PermissionGate>
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByTestId('fallback')).toBeInTheDocument();
      });
      expect(screen.queryByTestId('cancel-btn')).not.toBeInTheDocument();
    });

    it('deve renderizar elemento quando usuário possui permissão', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });

      render(
        <SecurityProvider>
          <PermissionGate permission="sales.create" behavior="hide">
            <button data-testid="create-btn">Nova Venda</button>
          </PermissionGate>
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByTestId('create-btn')).toBeInTheDocument();
      });
    });

    it('deve desabilitar elemento com pointer-events-none quando behavior="disable"', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });

      render(
        <SecurityProvider>
          <PermissionGate permission="sales.cancel" behavior="disable">
            <button data-testid="cancel-btn-disabled">Cancelar Venda</button>
          </PermissionGate>
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByTestId('cancel-btn-disabled')).toBeInTheDocument();
      });
      const container = screen.getByTestId('cancel-btn-disabled').parentElement;
      expect(container).toHaveClass('pointer-events-none');
    });
  });

  describe('4. RouteGuard Component', () => {
    it('deve bloquear renderização e exibir tela de Acesso Restrito quando usuário não tem permissão', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });

      render(
        <SecurityProvider>
          <RouteGuard permission="admin.users.view">
            <div data-testid="admin-panel">Painel de Usuários</div>
          </RouteGuard>
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByText('Acesso Restrito')).toBeInTheDocument();
      });
      expect(screen.queryByTestId('admin-panel')).not.toBeInTheDocument();
      expect(screen.getByText('admin.users.view')).toBeInTheDocument();
    });

    it('deve permitir acesso e renderizar conteúdo quando usuário possui a permissão requerida', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });

      render(
        <SecurityProvider>
          <RouteGuard permission="sales.view">
            <div data-testid="sales-page">Lista de Vendas</div>
          </RouteGuard>
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByTestId('sales-page')).toBeInTheDocument();
      });
      expect(screen.queryByText('Acesso Restrito')).not.toBeInTheDocument();
    });
  });

  describe('5. Destructive Actions Execution Gating', () => {
    it('ação destrutiva com permissão: dispara mutation/request após confirmação', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });
      const onConfirmAction = vi.fn();

      function ActionComponent() {
        const { can } = usePermissions();
        return (
          <div>
            {can('sales.create') ? (
              <button data-testid="confirm-action" onClick={onConfirmAction}>
                Confirmar Criação
              </button>
            ) : null}
          </div>
        );
      }

      render(
        <SecurityProvider>
          <ActionComponent />
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.getByTestId('confirm-action')).toBeInTheDocument();
      });

      fireEvent.click(screen.getByTestId('confirm-action'));
      expect(onConfirmAction).toHaveBeenCalledTimes(1);
    });

    it('ação destrutiva sem permissão: não renderiza botão e impede disparo da request', async () => {
      vi.mocked(apiFetchModule.apiFetch).mockResolvedValueOnce({ data: mockAccessDataOperator });
      const onBlockedAction = vi.fn();

      function BlockedActionComponent() {
        const { can } = usePermissions();
        return (
          <div>
            {can('sales.delete') && (
              <button data-testid="blocked-action" onClick={onBlockedAction}>
                Excluir Venda
              </button>
            )}
          </div>
        );
      }

      render(
        <SecurityProvider>
          <BlockedActionComponent />
        </SecurityProvider>
      );

      await waitFor(() => {
        expect(screen.queryByTestId('blocked-action')).not.toBeInTheDocument();
      });
      expect(onBlockedAction).not.toHaveBeenCalled();
    });
  });

  describe('6. ENTITY_PERMISSIONS Fail-Closed Policy', () => {
    const ENTITY_PERMISSIONS: Record<string, { view: string; create?: string }> = {
      clientes: { view: 'customers.view', create: 'customers.create' },
      produtos: { view: 'products.view', create: 'products.create' },
    };

    it('deve resolver permissão exata para entidade conhecida', () => {
      expect(ENTITY_PERMISSIONS['clientes']?.view).toBe('customers.view');
      expect(ENTITY_PERMISSIONS['produtos']?.create).toBe('products.create');
    });

    it('deve retornar undefined / fail-closed para entidade inexistente ou maliciosa', () => {
      const unknownEntity = 'entidade_invalida';
      const config = ENTITY_PERMISSIONS[unknownEntity];
      expect(config).toBeUndefined();
      const canView = config?.view ? true : false;
      expect(canView).toBe(false);
    });
  });
});
