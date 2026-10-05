import { describe, it, expect } from 'vitest';
import { produtoDataSchema, produtoFiscalSchema } from '../features/registry/entities/produtos/schemas';

describe('Produto Schema & Enterprise Validation Suite', () => {
  it('deve validar um produto básico com sucesso', () => {
    const validData = {
      nome: 'Armação RayBan Aviador 3025',
      codigoInterno: 'PROD-001',
      sku: 'RB-3025-GOLD-58',
      tipo: 'produto' as const,
      status: 'active' as const,
      categoria: 'Armações',
      categoriaOptica: 'armacao' as const,
      precoCustos: {
        custo: 280.0,
        precoVenda: 650.0,
        margem: 56.9,
        precoPromocional: 0,
        tabelaPreco: 'Padrão',
        comissao: 5,
        precoPorFilial: [],
      },
      estoque: {
        controlaEstoque: true,
        branchName: 'Matriz',
        localizacao: 'G-01',
        estoqueAtual: 5,
        estoqueMinimo: 2,
        estoqueMaximo: 20,
        reservado: 0,
        emCondicional: 0,
        emTransito: 0,
        disponivel: 5,
      },
      fiscal: {
        ncm: '90031100',
        cest: '2806000',
        cfopPadrao: '5102',
        origemProduto: '0',
      },
      opticoArmacao: {
        ponte: '14',
        haste: '135',
        frontal: '140',
        material: 'Metal',
        cor: 'Dourado',
      },
    };

    const parsed = produtoDataSchema.safeParse(validData);
    expect(parsed.success).toBe(true);
    if (parsed.success) {
      expect(parsed.data.opticoArmacao?.ponte).toBe('14');
      expect(parsed.data.opticoArmacao?.haste).toBe('135');
    }
  });

  it('deve validar fiscal schema com regex de NCM e CEST', () => {
    const validFiscal = {
      ncm: '90031100',
      cest: '2806000',
      cfopPadrao: '5102',
      origemProduto: '0',
    };

    const parsed = produtoFiscalSchema.safeParse(validFiscal);
    expect(parsed.success).toBe(true);

    const invalidFiscal = {
      ncm: '900',
      cfopPadrao: '5102',
      origemProduto: '0',
    };
    const parsedInvalid = produtoFiscalSchema.safeParse(invalidFiscal);
    expect(parsedInvalid.success).toBe(false);
  });
});
