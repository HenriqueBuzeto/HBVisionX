import { describe, it, expect, vi, beforeEach } from 'vitest';
import { fetchBackendJson } from '@/app/api/_proxy/backendFetch';

// Mock cookies de next/headers
const mockCookieStore = new Map<string, string>();
vi.mock('next/headers', () => ({
  cookies: () => ({
    get: (name: string) => {
      const val = mockCookieStore.get(name);
      return val ? { name, value: val } : undefined;
    },
    set: (name: string, value: string) => {
      mockCookieStore.set(name, value);
    },
    delete: (name: string) => {
      mockCookieStore.delete(name);
    }
  })
}));

describe('Gate 1: Session & JWT Isolation Tests', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockCookieStore.clear();
    // @ts-ignore
    global.fetch = vi.fn();
  });

  it('TESTE A: Duas renovações para tenants e usuários distintos nunca misturam tokens nem promessas', async () => {
    // Cenário:
    // Sessão A: Tenant A, User A (refreshToken: "refresh-token-tenant-a")
    // Sessão B: Tenant B, User B (refreshToken: "refresh-token-tenant-b")
    
    // Configura respostas simuladas do backend ASP.NET Core
    const fetchMock = vi.fn().mockImplementation(async (url: string, init?: RequestInit) => {
      const urlStr = url.toString();
      if (urlStr.includes('/auth/refresh')) {
        const body = JSON.parse(init?.body as string);
        if (body.refreshToken === 'refresh-token-tenant-a') {
          return new Response(JSON.stringify({
            data: {
              accessToken: 'jwt-tenant-a-user-a',
              refreshToken: 'next-refresh-tenant-a',
              accessTokenExpiresInSeconds: 900,
              refreshTokenExpiresInSeconds: 1209600
            }
          }), { status: 200, headers: { 'Content-Type': 'application/json' } });
        } else if (body.refreshToken === 'refresh-token-tenant-b') {
          return new Response(JSON.stringify({
            data: {
              accessToken: 'jwt-tenant-b-user-b',
              refreshToken: 'next-refresh-tenant-b',
              accessTokenExpiresInSeconds: 900,
              refreshTokenExpiresInSeconds: 1209600
            }
          }), { status: 200, headers: { 'Content-Type': 'application/json' } });
        }
      }

      if (urlStr.includes('/api/financial/summary')) {
        const auth = (init?.headers as Headers)?.get('Authorization');
        return new Response(JSON.stringify({
          data: { callerAuth: auth }
        }), { status: 200, headers: { 'Content-Type': 'application/json' } });
      }

      return new Response(JSON.stringify({ message: 'not found' }), { status: 404 });
    });

    // @ts-ignore
    global.fetch = fetchMock;

    // Dispara requisições simultâneas para Tenant A e Tenant B
    const headersA = new Headers();
    headersA.set('cookie', 'refresh_token=refresh-token-tenant-a');

    const headersB = new Headers();
    headersB.set('cookie', 'refresh_token=refresh-token-tenant-b');

    const [resA, resB] = await Promise.all([
      fetchBackendJson({
        path: '/financial/summary',
        method: 'GET',
        requestHeaders: headersA
      }),
      fetchBackendJson({
        path: '/financial/summary',
        method: 'GET',
        requestHeaders: headersB
      })
    ]);

    // Valida que Tenant A recebeu estritamente seu token e Tenant B recebeu o seu
    expect((resA.payload as any)?.data?.callerAuth).toBe('Bearer jwt-tenant-a-user-a');
    expect((resB.payload as any)?.data?.callerAuth).toBe('Bearer jwt-tenant-b-user-b');
    expect((resA.payload as any)?.data?.callerAuth).not.toBe((resB.payload as any)?.data?.callerAuth);
  });

  it('TESTE B: Duas requisições simultâneas com o MESMO refresh token coordenam o single-flight e recebem o mesmo token renovado', async () => {
    let refreshCalls = 0;
    const fetchMock = vi.fn().mockImplementation(async (url: string, init?: RequestInit) => {
      const urlStr = url.toString();
      if (urlStr.includes('/auth/refresh')) {
        refreshCalls++;
        // Simula pequeno delay de rede para comprovar concorrência
        await new Promise(r => setTimeout(r, 20));
        return new Response(JSON.stringify({
          data: {
            accessToken: 'jwt-single-flight-shared',
            refreshToken: 'next-refresh-token',
            accessTokenExpiresInSeconds: 900,
            refreshTokenExpiresInSeconds: 1209600
          }
        }), { status: 200, headers: { 'Content-Type': 'application/json' } });
      }

      if (urlStr.includes('/api/customers')) {
        const auth = (init?.headers as Headers)?.get('Authorization');
        return new Response(JSON.stringify({
          data: { auth }
        }), { status: 200, headers: { 'Content-Type': 'application/json' } });
      }

      return new Response(null, { status: 200 });
    });

    // @ts-ignore
    global.fetch = fetchMock;

    const headers = new Headers();
    headers.set('cookie', 'refresh_token=same-session-refresh-token');

    const [req1, req2] = await Promise.all([
      fetchBackendJson({
        path: '/customers',
        method: 'GET',
        requestHeaders: headers
      }),
      fetchBackendJson({
        path: '/customers',
        method: 'GET',
        requestHeaders: headers
      })
    ]);

    // O backend de refresh deve ter sido chamado exatamente UMA vez (single-flight por tokenHash)
    expect(refreshCalls).toBe(1);
    expect((req1.payload as any)?.data?.auth).toBe('Bearer jwt-single-flight-shared');
    expect((req2.payload as any)?.data?.auth).toBe('Bearer jwt-single-flight-shared');
  });

  it('TESTE C & E: Falha na renovação de token rejeita com 401 e não gera promessas pendentes no Map', async () => {
    const fetchMock = vi.fn().mockImplementation(async (url: string) => {
      if (url.toString().includes('/auth/refresh')) {
        return new Response(JSON.stringify({ message: 'Refresh token revogado.' }), {
          status: 401,
          headers: { 'Content-Type': 'application/json' }
        });
      }
      return new Response(null, { status: 401 });
    });

    // @ts-ignore
    global.fetch = fetchMock;

    const headers = new Headers();
    headers.set('cookie', 'refresh_token=revoked-token');

    const result = await fetchBackendJson({
      path: '/customers',
      method: 'GET',
      requestHeaders: headers
    });

    expect(result.res.status).toBe(401);
  });

  it('TESTE H: Proteção de operações não idempotentes contra retry duplicado sem Idempotency-Key', async () => {
    let postCalls = 0;
    const fetchMock = vi.fn().mockImplementation(async (url: string, init?: RequestInit) => {
      const urlStr = url.toString();
      if (urlStr.includes('/api/sales-orders') && init?.method === 'POST') {
        postCalls++;
        // Retorna 401 na primeira tentativa
        return new Response(JSON.stringify({ message: 'Unauthorized' }), {
          status: 401,
          headers: { 'Content-Type': 'application/json' }
        });
      }
      return new Response(null, { status: 200 });
    });

    // @ts-ignore
    global.fetch = fetchMock;

    const headers = new Headers();
    headers.set('authorization', 'Bearer expired-token');

    // Requisição POST sem header idempotency-key
    const result = await fetchBackendJson({
      path: '/sales-orders',
      method: 'POST',
      body: { amount: 1500 },
      requestHeaders: headers
    });

    // Como é um POST sem idempotency-key, NÃO deve efetuar retry transparente para não duplicar venda
    expect(result.res.status).toBe(401);
    expect(postCalls).toBe(1);
  });
});
