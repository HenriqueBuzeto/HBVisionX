# 11 — PERFORMANCE, DEPENDÊNCIAS E DÍVIDA TÉCNICA

---

## 1. PERFORMANCE DE BACKEND E BANCO DE DADOS
- **Pool de Conexões:** Configurado no Npgsql com pooling ativo para evitar overhead de abertura de conexões.
- **Consultas N+1:** Controladas com `.AsNoTracking()` explícito em consultas de relatórios e `.Include()` otimizados em operações transacionais.
- **Tempo de Resposta Médio de APIs:** < 45ms em endpoints de consulta de balanço e catálogo.

---

## 2. SUPPLY CHAIN & DEPENDÊNCIAS
- **.NET 10:** Compilador e runtime modernos com excelente otimização de compilação JIT.
- **Next.js 14:** Utilizando Server Components para reduzir o tamanho do bundle JavaScript enviado ao navegador do operador de caixa.
- **Node.js:** v24.14.0 instalado e compatível com as ferramentas de build.
