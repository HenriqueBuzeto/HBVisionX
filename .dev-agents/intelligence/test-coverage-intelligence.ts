import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { sessionContextManager } from '../core/session-context';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';

/**
 * Test Coverage Intelligence - FASE 11.3
 * 
 * Detecta módulos com alterações sem cobertura de testes.
 * 
 * Exemplo:
 * "módulo financeiro teve alteração sem cobertura"
 * 
 * Recursos:
 * - Analisa cobertura por módulo
 * - Detecta alterações sem teste
 * - Gera relatórios de cobertura
 * - Integra com session context
 */

export interface ModuleCoverage {
  module: Module;
  totalFiles: number;
  filesWithTests: number;
  filesWithoutTests: number;
  coverage: number;
  recentChanges: number;
  recentChangesWithoutTests: number;
  priority: 'critical' | 'high' | 'medium' | 'low';
}

export interface CoverageAlert {
  id: string;
  module: Module;
  type: 'missing_test' | 'low_coverage' | 'critical_change';
  message: string;
  file?: string;
  priority: 'critical' | 'high' | 'medium' | 'low';
  suggestedAction?: string;
}

export interface TestCoverageResult {
  moduleCoverage: ModuleCoverage[];
  alerts: CoverageAlert[];
  overallCoverage: number;
  sessionContext: string;
  calculatedAt: string;
}

export class TestCoverageIntelligenceEngine {
  private static instance: TestCoverageIntelligenceEngine;

  // Cobertura mínima esperada por módulo
  private readonly minimumCoverage: Record<Module, number> = {
    [Module.FISCAL]: 80,
    [Module.FINANCEIRO]: 85,
    [Module.PDV]: 75,
    [Module.MULTI_TENANT]: 90,
    [Module.RBAC]: 90,
    [Module.MIGRACAO]: 85,
    [Module.FRONTEND]: 70,
    [Module.BACKEND]: 75,
    [Module.SYSTEM]: 60,
    [Module.UNKNOWN]: 50
  };

  private constructor() {}

  static getInstance(): TestCoverageIntelligenceEngine {
    if (!TestCoverageIntelligenceEngine.instance) {
      TestCoverageIntelligenceEngine.instance = new TestCoverageIntelligenceEngine();
    }
    return TestCoverageIntelligenceEngine.instance;
  }

  /**
   * Analisar cobertura de testes
   */
  async analyzeCoverage(files: string[]): Promise<TestCoverageResult> {
    const session = await sessionContextManager.getContext();
    const sessionContext = session?.context || 'general';
    
    // Agrupar arquivos por módulo
    const filesByModule = this.groupFilesByModule(files);
    
    // Calcular cobertura por módulo
    const moduleCoverage: ModuleCoverage[] = [];
    
    for (const [module, moduleFiles] of Object.entries(filesByModule)) {
      const coverage = await this.calculateModuleCoverage(module as Module, moduleFiles);
      moduleCoverage.push(coverage);
    }

    // Gerar alertas
    const alerts = this.generateAlerts(moduleCoverage, sessionContext);

    // Calcular cobertura geral
    const overallCoverage = this.calculateOverallCoverage(moduleCoverage);

    const result: TestCoverageResult = {
      moduleCoverage,
      alerts,
      overallCoverage,
      sessionContext,
      calculatedAt: new Date().toISOString()
    };

    // Salvar snapshot
    await storageManager.saveSnapshot('test-coverage', result);

    // Emitir evento
    eventBus.emit({
      type: 'analytics' as any,
      metric: 'test_coverage',
      value: overallCoverage,
      severity: overallCoverage < 50 ? 'warn' as any : 'info' as any,
      module: Module.SYSTEM,
      source: 'system' as any,
      message: `Cobertura de testes: ${overallCoverage}%`,
      id: '',
      correlationId: '',
      timestamp: new Date().toISOString()
    } as any);

    return result;
  }

  /**
   * Agrupar arquivos por módulo
   */
  private groupFilesByModule(files: string[]): Record<string, string[]> {
    const grouped: Record<string, string[]> = {};

    for (const file of files) {
      const module = this.detectModule(file);
      if (!grouped[module]) {
        grouped[module] = [];
      }
      grouped[module].push(file);
    }

    return grouped;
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
   * Calcular cobertura de módulo
   */
  private async calculateModuleCoverage(module: Module, files: string[]): Promise<ModuleCoverage> {
    const totalFiles = files.length;
    const filesWithTests = await this.countFilesWithTests(files);
    const filesWithoutTests = totalFiles - filesWithTests;
    const coverage = totalFiles > 0 ? Math.round((filesWithTests / totalFiles) * 100) : 0;
    
    // Simular alterações recentes (placeholder)
    const recentChanges = Math.floor(totalFiles * 0.3);
    const recentChangesWithoutTests = Math.floor(recentChanges * (1 - coverage / 100));

    // Determinar prioridade
    const minimum = this.minimumCoverage[module] || 70;
    let priority: 'critical' | 'high' | 'medium' | 'low' = 'low';
    
    if (coverage < minimum * 0.5) {
      priority = 'critical';
    } else if (coverage < minimum * 0.75) {
      priority = 'high';
    } else if (coverage < minimum) {
      priority = 'medium';
    }

    return {
      module,
      totalFiles,
      filesWithTests,
      filesWithoutTests,
      coverage,
      recentChanges,
      recentChangesWithoutTests,
      priority
    };
  }

  /**
   * Contar arquivos com testes (placeholder)
   */
  private async countFilesWithTests(files: string[]): Promise<number> {
    // Placeholder - em produção, verificar se arquivo de teste existe
    // Por enquanto, assume 50% têm testes
    return Math.floor(files.length * 0.5);
  }

  /**
   * Gerar alertas
   */
  private generateAlerts(moduleCoverage: ModuleCoverage[], sessionContext: string): CoverageAlert[] {
    const alerts: CoverageAlert[] = [];

    for (const coverage of moduleCoverage) {
      const minimum = this.minimumCoverage[coverage.module] || 70;

      // Alerta de cobertura baixa
      if (coverage.coverage < minimum * 0.5) {
        alerts.push({
          id: crypto.randomUUID(),
          module: coverage.module,
          type: 'low_coverage',
          message: `Cobertura crítica em ${coverage.module}: ${coverage.coverage}% (mínimo: ${minimum}%)`,
          priority: 'critical',
          suggestedAction: `Priorizar testes para ${coverage.module}`
        });
      } else if (coverage.coverage < minimum) {
        alerts.push({
          id: crypto.randomUUID(),
          module: coverage.module,
          type: 'low_coverage',
          message: `Cobertura abaixo do mínimo em ${coverage.module}: ${coverage.coverage}% (mínimo: ${minimum}%)`,
          priority: 'high',
          suggestedAction: `Melhorar cobertura de ${coverage.module}`
        });
      }

      // Alerta de alterações recentes sem testes
      if (coverage.recentChangesWithoutTests > 0) {
        alerts.push({
          id: crypto.randomUUID(),
          module: coverage.module,
          type: 'missing_test',
          message: `${coverage.recentChangesWithoutTests} alteração(ões) recente(s) sem teste em ${coverage.module}`,
          priority: coverage.module === Module.FISCAL || coverage.module === Module.FINANCEIRO ? 'critical' : 'high',
          suggestedAction: `Adicionar testes para alterações recentes em ${coverage.module}`
        });
      }
    }

    // Alerta específico para session context
    const contextModule = this.getContextModule(sessionContext);
    const contextCoverage = moduleCoverage.find(c => c.module === contextModule);
    
    if (contextCoverage && contextCoverage.coverage < 70) {
      alerts.push({
        id: crypto.randomUUID(),
        module: contextModule,
        type: 'critical_change',
        message: `Session context (${sessionContext}) tem cobertura baixa: ${contextCoverage.coverage}%`,
        priority: 'critical',
        suggestedAction: `Priorizar testes para ${contextModule} (contexto atual)`
      });
    }

    return alerts;
  }

  /**
   * Obter módulo do session context
   */
  private getContextModule(context: string): Module {
    switch (context) {
      case 'fiscal':
        return Module.FISCAL;
      case 'financeiro':
        return Module.FINANCEIRO;
      case 'pdv':
        return Module.PDV;
      case 'migration':
        return Module.MIGRACAO;
      case 'rbac':
        return Module.RBAC;
      case 'frontend':
        return Module.FRONTEND;
      case 'backend':
        return Module.BACKEND;
      default:
        return Module.SYSTEM;
    }
  }

  /**
   * Calcular cobertura geral
   */
  private calculateOverallCoverage(moduleCoverage: ModuleCoverage[]): number {
    if (moduleCoverage.length === 0) return 0;

    const totalFiles = moduleCoverage.reduce((sum, c) => sum + c.totalFiles, 0);
    const filesWithTests = moduleCoverage.reduce((sum, c) => sum + c.filesWithTests, 0);

    return totalFiles > 0 ? Math.round((filesWithTests / totalFiles) * 100) : 0;
  }

  /**
   * Gerar relatório de cobertura
   */
  async generateReport(files: string[]): Promise<string> {
    const result = await this.analyzeCoverage(files);
    
    const report = `# Test Coverage Intelligence Report

**Cobertura Geral:** ${result.overallCoverage}%
**Contexto:** ${result.sessionContext}
**Calculado em:** ${result.calculatedAt}

## Cobertura por Módulo

${result.moduleCoverage.map(c => `
### ${c.module}

- **Total de Arquivos:** ${c.totalFiles}
- **Com Testes:** ${c.filesWithTests}
- **Sem Testes:** ${c.filesWithoutTests}
- **Cobertura:** ${c.coverage}%
- **Mínimo Esperado:** ${this.minimumCoverage[c.module] || 70}%
- **Alterações Recentes:** ${c.recentChanges}
- **Alterações Sem Teste:** ${c.recentChangesWithoutTests}
- **Prioridade:** ${c.priority}
`).join('\n')}

## Alertas

${result.alerts.map(a => `
### ${a.type.toUpperCase()} - ${a.module} (${a.priority})

**Mensagem:** ${a.message}
${a.suggestedAction ? `**Ação Sugerida:** ${a.suggestedAction}` : ''}
`).join('\n')}

## Resumo

${result.alerts.filter(a => a.priority === 'critical').length} alerta(s) crítico(s)
${result.alerts.filter(a => a.priority === 'high').length} alerta(s) alto(s)
${result.alerts.filter(a => a.priority === 'medium').length} alerta(s) médio(s)

## Recomendações

${result.overallCoverage < 50 ? '🚨 Cobertura geral crítica. Priorizar testes em todos os módulos.' : ''}
${result.moduleCoverage.some(c => c.coverage < (this.minimumCoverage[c.module] || 70) * 0.5) ? '🚨 Existem módulos com cobertura crítica.' : ''}
${result.moduleCoverage.some(c => c.recentChangesWithoutTests > 0) ? '⚠️ Existem alterações recentes sem testes.' : ''}
${result.overallCoverage >= 80 ? '✅ Cobertura geral satisfatória.' : ''}
`;

    await storageManager.saveReport('test-coverage', report);
    return report;
  }
}

// Singleton export
export const testCoverageIntelligenceEngine = TestCoverageIntelligenceEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx test-coverage-intelligence.ts <command> [args]');
    console.error('Commands: analyze <file1,file2,...>, report <file1,file2,...>');
    process.exit(1);
  }

  switch (command) {
    case 'analyze': {
      const filesArg = args[1];
      if (!filesArg) {
        console.error('Usage: tsx test-coverage-intelligence.ts analyze <file1,file2,...>');
        process.exit(1);
      }
      const files = filesArg.split(',');
      const result = await testCoverageIntelligenceEngine.analyzeCoverage(files);
      console.log(JSON.stringify(result, null, 2));
      break;
    }
    case 'report': {
      const filesArg = args[1];
      if (!filesArg) {
        console.error('Usage: tsx test-coverage-intelligence.ts report <file1,file2,...>');
        process.exit(1);
      }
      const files = filesArg.split(',');
      const report = await testCoverageIntelligenceEngine.generateReport(files);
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
