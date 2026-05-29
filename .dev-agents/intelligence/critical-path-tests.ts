import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';

/**
 * Critical Path Tests - FASE 11.2
 * 
 * Detectar e validar caminhos críticos do sistema.
 * 
 * Caminhos críticos:
 * - pagamentos
 * - fiscal
 * - tenant
 * - RBAC
 * - idempotência
 * 
 * Recursos:
 * - Identifica arquivos em caminhos críticos
 * - Valida presença de testes
 * - Gera relatório de cobertura crítica
 */

export interface CriticalPathFile {
  id: string;
  path: string;
  module: Module;
  criticalPath: string;
  hasTest: boolean;
  testPath?: string;
  testCoverage: number;
  priority: 'critical' | 'high' | 'medium';
}

export interface CriticalPathResult {
  files: CriticalPathFile[];
  totalFiles: number;
  filesWithTests: number;
  filesWithoutTests: number;
  overallCoverage: number;
  byModule: Record<string, {
    total: number;
    withTests: number;
    withoutTests: number;
  }>;
  byCriticalPath: Record<string, {
    total: number;
    withTests: number;
    withoutTests: number;
  }>;
  calculatedAt: string;
}

export class CriticalPathTestsEngine {
  private static instance: CriticalPathTestsEngine;

  // Definição de caminhos críticos
  private readonly criticalPaths: Array<{
    pattern: RegExp;
    name: string;
    module: Module;
    priority: 'critical' | 'high' | 'medium';
  }> = [
    {
      pattern: /payment|asaas|subscription|billing/i,
      name: 'pagamentos',
      module: Module.FINANCEIRO,
      priority: 'critical'
    },
    {
      pattern: /nfc-e|nf-e|sefaz|fiscal|numeração|série/i,
      name: 'fiscal',
      module: Module.FISCAL,
      priority: 'critical'
    },
    {
      pattern: /tenant|branch|isolamento/i,
      name: 'tenant',
      module: Module.MULTI_TENANT,
      priority: 'critical'
    },
    {
      pattern: /permission|role|rbac|perfil/i,
      name: 'rbac',
      module: Module.RBAC,
      priority: 'critical'
    },
    {
      pattern: /idempotency|idempotência/i,
      name: 'idempotência',
      module: Module.BACKEND,
      priority: 'critical'
    },
    {
      pattern: /discount|approval|gerente/i,
      name: 'aprovação',
      module: Module.PDV,
      priority: 'high'
    },
    {
      pattern: /migration|import|export/i,
      name: 'migration',
      module: Module.MIGRACAO,
      priority: 'critical'
    },
    {
      pattern: /customer|cpf|cliente/i,
      name: 'cliente',
      module: Module.BACKEND,
      priority: 'high'
    }
  ];

  private constructor() {}

  static getInstance(): CriticalPathTestsEngine {
    if (!CriticalPathTestsEngine.instance) {
      CriticalPathTestsEngine.instance = new CriticalPathTestsEngine();
    }
    return CriticalPathTestsEngine.instance;
  }

  /**
   * Analisar caminhos críticos
   */
  async analyzeCriticalPaths(files: string[]): Promise<CriticalPathResult> {
    const criticalFiles: CriticalPathFile[] = [];

    for (const filePath of files) {
      const criticalPath = this.detectCriticalPath(filePath);
      
      if (criticalPath) {
        const hasTest = await this.checkForTest(filePath);
        const testPath = this.generateTestPath(filePath);
        const testCoverage = hasTest ? await this.estimateTestCoverage(filePath) : 0;

        criticalFiles.push({
          id: crypto.randomUUID(),
          path: filePath,
          module: criticalPath.module,
          criticalPath: criticalPath.name,
          hasTest,
          testPath: hasTest ? testPath : undefined,
          testCoverage,
          priority: criticalPath.priority
        });
      }
    }

    // Calcular estatísticas
    const totalFiles = criticalFiles.length;
    const filesWithTests = criticalFiles.filter(f => f.hasTest).length;
    const filesWithoutTests = totalFiles - filesWithTests;
    const overallCoverage = totalFiles > 0 
      ? Math.round((filesWithTests / totalFiles) * 100) 
      : 0;

    // Agrupar por módulo
    const byModule: Record<string, any> = {};
    for (const file of criticalFiles) {
      const moduleName = file.module;
      if (!byModule[moduleName]) {
        byModule[moduleName] = { total: 0, withTests: 0, withoutTests: 0 };
      }
      byModule[moduleName].total++;
      if (file.hasTest) {
        byModule[moduleName].withTests++;
      } else {
        byModule[moduleName].withoutTests++;
      }
    }

    // Agrupar por caminho crítico
    const byCriticalPath: Record<string, any> = {};
    for (const file of criticalFiles) {
      const pathName = file.criticalPath;
      if (!byCriticalPath[pathName]) {
        byCriticalPath[pathName] = { total: 0, withTests: 0, withoutTests: 0 };
      }
      byCriticalPath[pathName].total++;
      if (file.hasTest) {
        byCriticalPath[pathName].withTests++;
      } else {
        byCriticalPath[pathName].withoutTests++;
      }
    }

    const result: CriticalPathResult = {
      files: criticalFiles,
      totalFiles,
      filesWithTests,
      filesWithoutTests,
      overallCoverage,
      byModule,
      byCriticalPath,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('critical-path-tests', result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'critical_path_coverage',
      value: overallCoverage,
      severity: overallCoverage < 50 ? 'warn' as any : 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Cobertura de caminhos críticos: ${overallCoverage}%`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Detectar se arquivo está em caminho crítico
   */
  private detectCriticalPath(filePath: string): { name: string; module: Module; priority: 'critical' | 'high' | 'medium' } | null {
    for (const criticalPath of this.criticalPaths) {
      if (criticalPath.pattern.test(filePath)) {
        return {
          name: criticalPath.name,
          module: criticalPath.module,
          priority: criticalPath.priority
        };
      }
    }
    return null;
  }

  /**
   * Verificar se existe teste para o arquivo
   */
  private async checkForTest(filePath: string): Promise<boolean> {
    // Placeholder - em produção, verificar se arquivo de teste existe
    const testPath = this.generateTestPath(filePath);
    
    // Por enquanto, assume que não existe (pode ser implementado com fs.existsSync)
    return false;
  }

  /**
   * Gerar caminho do teste
   */
  private generateTestPath(filePath: string): string {
    const parts = filePath.split('/');
    const fileName = parts.pop() || '';
    const baseName = fileName.replace(/\.(ts|tsx|js|jsx)$/, '');
    
    // Adicionar .spec.ts ao final
    parts.push(`${baseName}.spec.ts`);
    
    return parts.join('/');
  }

  /**
   * Estimar cobertura de teste (placeholder)
   */
  private async estimateTestCoverage(filePath: string): Promise<number> {
    // Placeholder - em produção, analisar o arquivo de teste
    // Por enquanto, retorna 0
    return 0;
  }

  /**
   * Gerar relatório de caminhos críticos
   */
  async generateReport(files: string[]): Promise<string> {
    const result = await this.analyzeCriticalPaths(files);
    
    const report = `# Critical Path Tests Report

**Total de Arquivos Críticos:** ${result.totalFiles}
**Com Testes:** ${result.filesWithTests}
**Sem Testes:** ${result.filesWithoutTests}
**Cobertura Geral:** ${result.overallCoverage}%
**Calculado em:** ${result.calculatedAt}

## Cobertura por Módulo

${Object.entries(result.byModule).map(([module, stats]: [string, any]) => 
  `- **${module}**: ${stats.withTests}/${stats.total} (${Math.round((stats.withTests / stats.total) * 100)}%)`
).join('\n')}

## Cobertura por Caminho Crítico

${Object.entries(result.byCriticalPath).map(([path, stats]: [string, any]) => 
  `- **${path}**: ${stats.withTests}/${stats.total} (${Math.round((stats.withTests / stats.total) * 100)}%)`
).join('\n')}

## Arquivos Sem Testes (Críticos)

${result.files.filter(f => !f.hasTest && f.priority === 'critical').map(f => `
### ${f.path}

- **Caminho Crítico:** ${f.criticalPath}
- **Módulo:** ${f.module}
- **Teste Sugerido:** ${f.testPath || 'N/A'}
- **Prioridade:** ${f.priority}
`).join('\n')}

## Arquivos Sem Testes (Altos)

${result.files.filter(f => !f.hasTest && f.priority === 'high').map(f => `
### ${f.path}

- **Caminho Crítico:** ${f.criticalPath}
- **Módulo:** ${f.module}
- **Teste Sugerido:** ${f.testPath || 'N/A'}
- **Prioridade:** ${f.priority}
`).join('\n')}

## Recomendações

${result.overallCoverage < 50 ? '🚨 Cobertura crítica baixa. Priorizar testes para caminhos críticos.' : ''}
${result.filesWithoutTests > 0 ? `⚠️ ${result.filesWithoutTests} arquivo(s) crítico(s) sem testes.` : ''}
${result.overallCoverage >= 80 ? '✅ Cobertura de caminhos críticos satisfatória.' : ''}
`;

    await storageManager.saveReport('critical-path-tests', report);
    return report;
  }
}

// Singleton export
export const criticalPathTestsEngine = CriticalPathTestsEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx critical-path-tests.ts <command> [args]');
    console.error('Commands: analyze <file1,file2,...>, report <file1,file2,...>');
    process.exit(1);
  }

  switch (command) {
    case 'analyze': {
      const filesArg = args[1];
      if (!filesArg) {
        console.error('Usage: tsx critical-path-tests.ts analyze <file1,file2,...>');
        process.exit(1);
      }
      const files = filesArg.split(',');
      const result = await criticalPathTestsEngine.analyzeCriticalPaths(files);
      console.log(JSON.stringify(result, null, 2));
      break;
    }
    case 'report': {
      const filesArg = args[1];
      if (!filesArg) {
        console.error('Usage: tsx critical-path-tests.ts report <file1,file2,...>');
        process.exit(1);
      }
      const files = filesArg.split(',');
      const report = await criticalPathTestsEngine.generateReport(files);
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
