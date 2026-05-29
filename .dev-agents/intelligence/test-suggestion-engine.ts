import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { sessionContextManager } from '../core/session-context';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';

/**
 * Test Suggestion Engine - FASE 11.1
 * 
 * Fecha o ciclo de engenharia com testes automáticos.
 * 
 * Exemplo:
 * "alteração fiscal detectada"
 * → sugerir testes fiscais
 * 
 * Recursos:
 * - Analisa alterações
 * - Sugere testes baseados no tipo de alteração
 * - Mapeia módulos para tipos de teste
 * - Integra com session context
 */

export interface TestSuggestion {
  id: string;
  type: 'unit' | 'integration' | 'e2e' | 'contract' | 'security' | 'performance';
  module: Module;
  file: string;
  description: string;
  priority: 'critical' | 'high' | 'medium' | 'low';
  reason: string;
  suggestedTest?: string;
  command?: string;
}

export interface TestSuggestionResult {
  suggestions: TestSuggestion[];
  totalSuggestions: number;
  byType: Record<string, number>;
  byModule: Record<string, number>;
  sessionContext: string;
  calculatedAt: string;
}

export class TestSuggestionEngine {
  private static instance: TestSuggestionEngine;

  // Mapeamento de módulos para tipos de teste
  private readonly moduleTestMap: Record<Module, string[]> = {
    [Module.FISCAL]: ['integration', 'contract', 'e2e'],
    [Module.FINANCEIRO]: ['integration', 'contract', 'e2e'],
    [Module.PDV]: ['integration', 'e2e', 'performance'],
    [Module.MULTI_TENANT]: ['integration', 'security', 'e2e'],
    [Module.RBAC]: ['integration', 'security', 'e2e'],
    [Module.MIGRACAO]: ['integration', 'e2e'],
    [Module.FRONTEND]: ['unit', 'e2e'],
    [Module.BACKEND]: ['unit', 'integration'],
    [Module.SYSTEM]: ['unit', 'integration'],
    [Module.UNKNOWN]: ['unit']
  };

  // Padrões de alteração e testes sugeridos
  private readonly changePatterns: Array<{
    pattern: RegExp;
    testType: string;
    description: string;
    priority: 'critical' | 'high' | 'medium' | 'low';
  }> = [
    {
      pattern: /payment|asaas|subscription/i,
      testType: 'integration',
      description: 'Testar integração com Asaas',
      priority: 'critical'
    },
    {
      pattern: /nfc-e|nf-e|sefaz|fiscal/i,
      testType: 'contract',
      description: 'Testar contrato fiscal com SEFAZ',
      priority: 'critical'
    },
    {
      pattern: /tenant|branch|isolamento/i,
      testType: 'security',
      description: 'Testar isolamento de tenant',
      priority: 'critical'
    },
    {
      pattern: /permission|role|rbac/i,
      testType: 'security',
      description: 'Testar validação RBAC',
      priority: 'critical'
    },
    {
      pattern: /migration|import|export/i,
      testType: 'integration',
      description: 'Testar fluxo de migração',
      priority: 'high'
    },
    {
      pattern: /discount|approval|gerente/i,
      testType: 'e2e',
      description: 'Testar fluxo de aprovação de desconto',
      priority: 'high'
    },
    {
      pattern: /api|endpoint|controller/i,
      testType: 'integration',
      description: 'Testar endpoint de API',
      priority: 'medium'
    },
    {
      pattern: /service|business/i,
      testType: 'unit',
      description: 'Testar lógica de negócio',
      priority: 'medium'
    }
  ];

  private constructor() {}

  static getInstance(): TestSuggestionEngine {
    if (!TestSuggestionEngine.instance) {
      TestSuggestionEngine.instance = new TestSuggestionEngine();
    }
    return TestSuggestionEngine.instance;
  }

  /**
   * Analisar alterações e sugerir testes
   */
  async analyzeChanges(changedFiles: string[]): Promise<TestSuggestionResult> {
    const session = await sessionContextManager.getContext();
    const sessionContext = session?.context || 'general';
    
    const suggestions: TestSuggestion[] = [];

    for (const file of changedFiles) {
      const module = this.detectModule(file);
      const fileSuggestions = this.suggestTestsForFile(file, module, sessionContext);
      suggestions.push(...fileSuggestions);
    }

    // Remover duplicatas
    const uniqueSuggestions = this.deduplicateSuggestions(suggestions);

    // Ordenar por prioridade
    uniqueSuggestions.sort((a, b) => {
      const priorityOrder = { critical: 0, high: 1, medium: 2, low: 3 };
      return priorityOrder[a.priority] - priorityOrder[b.priority];
    });

    // Calcular estatísticas
    const byType: Record<string, number> = {};
    const byModule: Record<string, number> = {};

    for (const suggestion of uniqueSuggestions) {
      byType[suggestion.type] = (byType[suggestion.type] || 0) + 1;
      byModule[suggestion.module] = (byModule[suggestion.module] || 0) + 1;
    }

    const result: TestSuggestionResult = {
      suggestions: uniqueSuggestions,
      totalSuggestions: uniqueSuggestions.length,
      byType,
      byModule,
      sessionContext,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('test-suggestions', result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'test_suggestions',
      value: uniqueSuggestions.length,
      severity: uniqueSuggestions.some(s => s.priority === 'critical') ? 'warn' as any : 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `${uniqueSuggestions.length} sugestão(ões) de teste gerada(s)`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Detectar módulo baseado no arquivo
   */
  private detectModule(filePath: string): Module {
    const path = filePath.toLowerCase();

    if (path.includes('fiscal') || path.includes('nfc') || path.includes('nfe')) {
      return Module.FISCAL;
    }
    if (path.includes('finance') || path.includes('asaas') || path.includes('billing')) {
      return Module.FINANCEIRO;
    }
    if (path.includes('pdv') || path.includes('discount') || path.includes('approval')) {
      return Module.PDV;
    }
    if (path.includes('tenant') || path.includes('branch') || path.includes('multi')) {
      return Module.MULTI_TENANT;
    }
    if (path.includes('rbac') || path.includes('permission') || path.includes('role')) {
      return Module.RBAC;
    }
    if (path.includes('migration')) {
      return Module.MIGRACAO;
    }
    if (path.includes('frontend') || path.includes('next') || path.includes('react')) {
      return Module.FRONTEND;
    }
    if (path.includes('backend') || path.includes('api') || path.includes('controller')) {
      return Module.BACKEND;
    }

    return Module.SYSTEM;
  }

  /**
   * Sugerir testes para um arquivo
   */
  private suggestTestsForFile(filePath: string, module: Module, sessionContext: string): TestSuggestion[] {
    const suggestions: TestSuggestion[] = [];
    const fileName = filePath.split('/').pop() || filePath;

    // Analisar padrões de alteração
    for (const pattern of this.changePatterns) {
      if (pattern.pattern.test(filePath) || pattern.pattern.test(fileName)) {
        const testTypes = this.moduleTestMap[module] || ['unit'];
        
        for (const testType of testTypes) {
          // Se o tipo de teste sugerido pelo padrão está nos tipos do módulo
          if (testTypes.includes(pattern.testType as any) || pattern.testType === testType) {
            suggestions.push({
              id: crypto.randomUUID(),
              type: pattern.testType as any,
              module,
              file: filePath,
              description: pattern.description,
              priority: pattern.priority,
              reason: `Alteração detectada em ${module} com padrão "${pattern.pattern.source}"`,
              suggestedTest: this.generateTestName(filePath, pattern.testType, module),
              command: this.generateTestCommand(filePath, pattern.testType)
            });
          }
        }
      }
    }

    // Se nenhum padrão correspondeu, sugerir testes padrão do módulo
    if (suggestions.length === 0) {
      const testTypes = this.moduleTestMap[module] || ['unit'];
      
      for (const testType of testTypes) {
        suggestions.push({
          id: crypto.randomUUID(),
          type: testType as any,
          module,
          file: filePath,
          description: `Testar ${testType} para ${module}`,
          priority: 'medium',
          reason: `Alteração em ${module} sem padrão específico`,
          suggestedTest: this.generateTestName(filePath, testType, module)
        });
      }
    }

    return suggestions;
  }

  /**
   * Gerar nome de teste
   */
  private generateTestName(filePath: string, testType: string, module: Module): string {
    const fileName = filePath.split('/').pop() || 'unknown';
    const baseName = fileName.replace(/\.(ts|tsx|js|jsx)$/, '');
    
    switch (testType) {
      case 'unit':
        return `${baseName}.spec.ts`;
      case 'integration':
        return `${baseName}.integration.spec.ts`;
      case 'e2e':
        return `${baseName}.e2e.spec.ts`;
      case 'contract':
        return `${baseName}.contract.spec.ts`;
      case 'security':
        return `${baseName}.security.spec.ts`;
      case 'performance':
        return `${baseName}.performance.spec.ts`;
      default:
        return `${baseName}.test.ts`;
    }
  }

  /**
   * Gerar comando de teste
   */
  private generateTestCommand(filePath: string, testType: string): string {
    const fileName = filePath.split('/').pop() || 'unknown';
    
    switch (testType) {
      case 'unit':
        return `npm test -- ${fileName}`;
      case 'integration':
        return `npm run test:integration -- ${fileName}`;
      case 'e2e':
        return `npm run test:e2e -- ${fileName}`;
      case 'contract':
        return `npm run test:contract -- ${fileName}`;
      case 'security':
        return `npm run test:security -- ${fileName}`;
      case 'performance':
        return `npm run test:performance -- ${fileName}`;
      default:
        return `npm test -- ${fileName}`;
    }
  }

  /**
   * Remover sugestões duplicadas
   */
  private deduplicateSuggestions(suggestions: TestSuggestion[]): TestSuggestion[] {
    const seen = new Set<string>();
    const unique: TestSuggestion[] = [];

    for (const suggestion of suggestions) {
      const key = `${suggestion.file}-${suggestion.type}-${suggestion.description}`;
      
      if (!seen.has(key)) {
        seen.add(key);
        unique.push(suggestion);
      }
    }

    return unique;
  }

  /**
   * Gerar relatório de sugestões
   */
  async generateReport(changedFiles: string[]): Promise<string> {
    const result = await this.analyzeChanges(changedFiles);
    
    const report = `# Test Suggestion Report

**Total de Sugestões:** ${result.totalSuggestions}
**Contexto:** ${result.sessionContext}
**Calculado em:** ${result.calculatedAt}

## Sugestões por Tipo

${Object.entries(result.byType).map(([type, count]) => 
  `- **${type}**: ${count} sugestão(ões)`
).join('\n')}

## Sugestões por Módulo

${Object.entries(result.byModule).map(([module, count]) => 
  `- **${module}**: ${count} sugestão(ões)`
).join('\n')}

## Sugestões Detalhadas

${result.suggestions.map(s => `
### ${s.description} (${s.type})

- **Arquivo:** ${s.file}
- **Módulo:** ${s.module}
- **Prioridade:** ${s.priority}
- **Motivo:** ${s.reason}
${s.suggestedTest ? `- **Teste Sugerido:** ${s.suggestedTest}` : ''}
${s.command ? `- **Comando:** ${s.command}` : ''}
`).join('\n')}

## Resumo

${result.suggestions.filter(s => s.priority === 'critical').length} sugestão(ões) crítica(s)
${result.suggestions.filter(s => s.priority === 'high').length} sugestão(ões) alta(s)
${result.suggestions.filter(s => s.priority === 'medium').length} sugestão(ões) média(s)
${result.suggestions.filter(s => s.priority === 'low').length} sugestão(ões) baixa(s)
`;

    await storageManager.saveReport('test-suggestions', report);
    return report;
  }
}

// Singleton export
export const testSuggestionEngine = TestSuggestionEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx test-suggestion-engine.ts <command> [args]');
    console.error('Commands: analyze <file1,file2,...>, report <file1,file2,...>');
    process.exit(1);
  }

  switch (command) {
    case 'analyze': {
      const filesArg = args[1];
      if (!filesArg) {
        console.error('Usage: tsx test-suggestion-engine.ts analyze <file1,file2,...>');
        process.exit(1);
      }
      const files = filesArg.split(',');
      const result = await testSuggestionEngine.analyzeChanges(files);
      console.log(JSON.stringify(result, null, 2));
      break;
    }
    case 'report': {
      const filesArg = args[1];
      if (!filesArg) {
        console.error('Usage: tsx test-suggestion-engine.ts report <file1,file2,...>');
        process.exit(1);
      }
      const files = filesArg.split(',');
      const report = await testSuggestionEngine.generateReport(files);
      console.log(report);
      break;
    }
    default:
      console.error('Unknown command:', command);
      console.error('Commands: analyze, report');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
