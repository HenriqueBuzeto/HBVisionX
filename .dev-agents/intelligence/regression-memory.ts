import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';
import { eventBus } from '../core/event-bus';
import { Module } from '../shared/types';

/**
 * Regression Memory - FASE 10.2
 * 
 * Contexto histórico de problemas.
 * 
 * Exemplo:
 * "esse problema já aconteceu 4 vezes"
 * 
 * Com:
 * - módulo
 * - root cause
 * - solução
 * - commit
 * - tempo de resolução
 */

export interface RegressionEntry {
  id: string;
  pattern: string;
  module: Module;
  occurrences: number;
  firstSeen: string;
  lastSeen: string;
  rootCause?: string;
  solution?: string;
  commit?: string;
  resolutionTime?: number; // em horas
  severity: 'critical' | 'high' | 'medium' | 'low';
}

export interface RegressionMemory {
  entries: RegressionEntry[];
  totalRegressions: number;
  byModule: Record<string, number>;
  bySeverity: Record<string, number>;
  calculatedAt: string;
}

export class RegressionMemoryEngine {
  private static instance: RegressionMemoryEngine;
  private memoryPath = 'storage/memory/regressions.jsonl';

  private constructor() {}

  static getInstance(): RegressionMemoryEngine {
    if (!RegressionMemoryEngine.instance) {
      RegressionMemoryEngine.instance = new RegressionMemoryEngine();
    }
    return RegressionMemoryEngine.instance;
  }

  /**
   * Registrar ocorrência de regressão
   */
  async recordRegression(pattern: string, module: Module, details?: Partial<RegressionEntry>): Promise<void> {
    const entries = await this.loadEntries();
    
    // Procurar entrada existente com mesmo padrão
    const existing = entries.find(e => 
      e.pattern === pattern && 
      e.module === module
    );

    if (existing) {
      // Atualizar entrada existente
      existing.occurrences += 1;
      existing.lastSeen = new Date().toISOString();
      existing.severity = details?.severity || existing.severity;
      
      if (details?.rootCause) existing.rootCause = details.rootCause;
      if (details?.solution) existing.solution = details.solution;
      if (details?.commit) existing.commit = details.commit;
      if (details?.resolutionTime) existing.resolutionTime = details.resolutionTime;
    } else {
      // Criar nova entrada
      const newEntry: RegressionEntry = {
        id: crypto.randomUUID(),
        pattern,
        module,
        occurrences: 1,
        firstSeen: new Date().toISOString(),
        lastSeen: new Date().toISOString(),
        severity: details?.severity || 'medium',
        rootCause: details?.rootCause,
        solution: details?.solution,
        commit: details?.commit,
        resolutionTime: details?.resolutionTime
      };
      
      entries.push(newEntry);
    }

    await this.saveEntries(entries);

    await logger.system(Module.SYSTEM, `Regression recorded: ${pattern} (${module})`);
  }

  /**
   * Verificar se padrão já ocorreu
   */
  async checkPattern(pattern: string, module?: Module): Promise<RegressionEntry | null> {
    const entries = await this.loadEntries();
    
    const match = entries.find(e => {
      const patternMatch = e.pattern.toLowerCase().includes(pattern.toLowerCase()) ||
                           pattern.toLowerCase().includes(e.pattern.toLowerCase());
      const moduleMatch = !module || e.module === module;
      return patternMatch && moduleMatch;
    });

    return match || null;
  }

  /**
   * Obter memória completa
   */
  async getMemory(): Promise<RegressionMemory> {
    const entries = await this.loadEntries();
    
    const byModule: Record<string, number> = {};
    const bySeverity: Record<string, number> = {};

    for (const entry of entries) {
      byModule[entry.module] = (byModule[entry.module] || 0) + entry.occurrences;
      bySeverity[entry.severity] = (bySeverity[entry.severity] || 0) + entry.occurrences;
    }

    return {
      entries,
      totalRegressions: entries.reduce((sum, e) => sum + e.occurrences, 0),
      byModule,
      bySeverity,
      calculatedAt: new Date().toISOString()
    };
  }

  /**
   * Obter regressões por módulo
   */
  async getByModule(module: Module): Promise<RegressionEntry[]> {
    const entries = await this.loadEntries();
    return entries.filter(e => e.module === module);
  }

  /**
   * Obter regressões críticas
   */
  async getCriticalRegressions(): Promise<RegressionEntry[]> {
    const entries = await this.loadEntries();
    return entries.filter(e => e.severity === 'critical' || e.occurrences > 3);
  }

  /**
   * Obter regressões recorrentes (ocorreram 3+ vezes)
   */
  async getRecurringRegressions(): Promise<RegressionEntry[]> {
    const entries = await this.loadEntries();
    return entries.filter(e => e.occurrences >= 3);
  }

  /**
   * Carregar entradas
   */
  private async loadEntries(): Promise<RegressionEntry[]> {
    try {
      const content = await storageManager.readMemory('regressions');
      if (!content) return [];
      
      const lines = content.trim().split('\n').filter(line => line.trim());
      return lines.map(line => JSON.parse(line) as RegressionEntry);
    } catch (error) {
      logger.error(Module.SYSTEM, 'agent' as any, 'Erro ao carregar regression memory');
      return [];
    }
  }

  /**
   * Salvar entradas
   */
  private async saveEntries(entries: RegressionEntry[]): Promise<void> {
    const lines = entries.map(e => JSON.stringify(e)).join('\n');
    await storageManager.appendMemory('regressions', lines);
  }

  /**
   * Gerar relatório de regressões
   */
  async generateReport(): Promise<string> {
    const memory = await this.getMemory();
    const recurring = await this.getRecurringRegressions();
    const critical = await this.getCriticalRegressions();

    const report = `# Regression Memory Report

**Total de Regressões:** ${memory.totalRegressions}
**Calculado em:** ${memory.calculatedAt}

## Estatísticas por Módulo

${Object.entries(memory.byModule).map(([module, count]) => 
  `- **${module}**: ${count} ocorrência(ões)`
).join('\n')}

## Estatísticas por Severidade

${Object.entries(memory.bySeverity).map(([severity, count]) => 
  `- **${severity}**: ${count} ocorrência(ões)`
).join('\n')}

## Regressões Recorrentes (3+ ocorrências)

${recurring.length === 0 ? 'Nenhuma regressão recorrente.' : recurring.map(entry => `
### ${entry.pattern} (${entry.module})

- **Ocorrências:** ${entry.occurrences}
- **Primeira vez:** ${new Date(entry.firstSeen).toLocaleString('pt-BR')}
- **Última vez:** ${new Date(entry.lastSeen).toLocaleString('pt-BR')}
- **Root Cause:** ${entry.rootCause || 'Não identificado'}
- **Solução:** ${entry.solution || 'Não documentada'}
- **Commit:** ${entry.commit || 'N/A'}
- **Tempo de Resolução:** ${entry.resolutionTime ? `${entry.resolutionTime}h` : 'N/A'}
`).join('\n')}

## Regressões Críticas

${critical.length === 0 ? 'Nenhuma regressão crítica.' : critical.map(entry => `
### ${entry.pattern} (${entry.module})

- **Ocorrências:** ${entry.occurrences}
- **Última vez:** ${new Date(entry.lastSeen).toLocaleString('pt-BR')}
- **Root Cause:** ${entry.rootCause || 'Não identificado'}
- **Solução:** ${entry.solution || 'Não documentada'}
`).join('\n')}

## Recomendações

${recurring.length > 0 ? '⚠️ Existem regressões recorrentes que requerem atenção especial.' : ''}
${critical.length > 0 ? '🚨 Existem regressões críticas que devem ser priorizadas.' : ''}
`;

    await storageManager.saveReport('regression-memory', report);
    return report;
  }
}

// Singleton export
export const regressionMemoryEngine = RegressionMemoryEngine.getInstance();

// CLI interface
async function main() {
  const args = process.argv.slice(2);
  const command = args[0];

  if (!command) {
    console.error('Usage: tsx regression-memory.ts <command> [args]');
    console.error('Commands: report, check <pattern> [module]');
    process.exit(1);
  }

  switch (command) {
    case 'report': {
      const report = await regressionMemoryEngine.generateReport();
      console.log(report);
      break;
    }
    case 'check': {
      const pattern = args[1];
      const module = args[2] as Module;
      
      if (!pattern) {
        console.error('Usage: tsx regression-memory.ts check <pattern> [module]');
        process.exit(1);
      }
      
      const match = await regressionMemoryEngine.checkPattern(pattern, module);
      
      if (match) {
        console.log(`⚠️ Padrão já ocorreu ${match.occurrences} vez(es):`);
        console.log(JSON.stringify(match, null, 2));
      } else {
        console.log('✅ Padrão não encontrado na memória');
      }
      break;
    }
    default:
      console.error('Unknown command:', command);
      console.error('Commands: report, check');
      process.exit(1);
  }
}

// Executar se chamado diretamente
if (require.main === module) {
  main();
}
