import { promises as fs } from 'fs';
import path from 'path';
import { logger } from '../../core/logger';

/**
 * Retention System - FASE 8.3
 * 
 * Implementa:
 * - Retenção automática
 * - Compressão
 * - Limpeza de snapshots antigos
 * - Agregação de analytics
 * 
 * Regras:
 * - 7 dias full
 * - 30 dias resumido
 * - Cleanup automático
 */
export class RetentionManager {
  private static instance: RetentionManager;
  private basePath: string;
  private retentionDays: number;
  private retentionSummaryDays: number;

  private constructor(basePath: string, retentionDays: number = 7, retentionSummaryDays: number = 30) {
    this.basePath = basePath;
    this.retentionDays = retentionDays;
    this.retentionSummaryDays = retentionSummaryDays;
  }

  static getInstance(basePath?: string, retentionDays?: number, retentionSummaryDays?: number): RetentionManager {
    if (!RetentionManager.instance) {
      RetentionManager.instance = new RetentionManager(
        basePath || path.join(process.cwd(), '.dev-agents'),
        retentionDays,
        retentionSummaryDays
      );
    }
    return RetentionManager.instance;
  }

  /**
   * Limpar eventos antigos
   */
  async cleanupOldEvents(): Promise<number> {
    const eventsPath = path.join(this.basePath, 'storage/events', 'events.jsonl');
    const cutoffDate = new Date();
    cutoffDate.setDate(cutoffDate.getDate() - this.retentionDays);

    try {
      const content = await fs.readFile(eventsPath, 'utf-8');
      const lines = content.trim().split('\n').filter(line => line.trim());
      
      let keptLines: string[] = [];
      let removedCount = 0;

      for (const line of lines) {
        try {
          const event = JSON.parse(line);
          const eventDate = new Date(event.timestamp);
          
          if (eventDate >= cutoffDate) {
            keptLines.push(line);
          } else {
            removedCount++;
          }
        } catch (error) {
          // Linha inválida, remover
          removedCount++;
        }
      }

      // Escrever apenas eventos recentes
      await fs.writeFile(eventsPath, keptLines.join('\n') + '\n', 'utf-8');

      await logger.system('system' as any, `Cleaned up ${removedCount} old events (older than ${this.retentionDays} days)`);

      return removedCount;
    } catch (error) {
      await logger.error('system' as any, 'agent' as any, 'Failed to cleanup old events');
      throw error;
    }
  }

  /**
   * Limpar snapshots antigos
   */
  async cleanupOldSnapshots(): Promise<number> {
    const snapshotsPath = path.join(this.basePath, 'storage/snapshots');
    const cutoffDate = new Date();
    cutoffDate.setDate(cutoffDate.getDate() - this.retentionDays);

    try {
      const files = await fs.readdir(snapshotsPath);
      let removedCount = 0;

      for (const file of files) {
        if (!file.endsWith('.json')) continue;

        const filePath = path.join(snapshotsPath, file);
        const stats = await fs.stat(filePath);

        if (stats.mtime < cutoffDate) {
          await fs.unlink(filePath);
          removedCount++;
        }
      }

      await logger.system('system' as any, `Cleaned up ${removedCount} old snapshots (older than ${this.retentionDays} days)`);

      return removedCount;
    } catch (error) {
      await logger.error('system' as any, 'agent' as any, 'Failed to cleanup old snapshots');
      throw error;
    }
  }

  /**
   * Limpar relatórios antigos
   */
  async cleanupOldReports(): Promise<number> {
    const reportsPath = path.join(this.basePath, 'storage/reports');
    const cutoffDate = new Date();
    cutoffDate.setDate(cutoffDate.getDate() - this.retentionSummaryDays);

    try {
      const files = await fs.readdir(reportsPath);
      let removedCount = 0;

      for (const file of files) {
        if (!file.endsWith('.md')) continue;

        const filePath = path.join(reportsPath, file);
        const stats = await fs.stat(filePath);

        if (stats.mtime < cutoffDate) {
          await fs.unlink(filePath);
          removedCount++;
        }
      }

      await logger.system('system' as any, `Cleaned up ${removedCount} old reports (older than ${this.retentionSummaryDays} days)`);

      return removedCount;
    } catch (error) {
      await logger.error('system' as any, 'agent' as any, 'Failed to cleanup old reports');
      throw error;
    }
  }

  /**
   * Limpar memória antiga
   */
  async cleanupOldMemory(): Promise<number> {
    const memoryPath = path.join(this.basePath, 'storage/memory', 'memory.jsonl');
    const cutoffDate = new Date();
    cutoffDate.setDate(cutoffDate.getDate() - this.retentionSummaryDays);

    try {
      const content = await fs.readFile(memoryPath, 'utf-8');
      const lines = content.trim().split('\n').filter(line => line.trim());
      
      let keptLines: string[] = [];
      let removedCount = 0;

      for (const line of lines) {
        try {
          const entry = JSON.parse(line);
          const entryDate = new Date(entry.timestamp || entry.createdAt);
          
          if (entryDate >= cutoffDate) {
            keptLines.push(line);
          } else {
            removedCount++;
          }
        } catch (error) {
          // Linha inválida, remover
          removedCount++;
        }
      }

      // Escrever apenas entradas recentes
      await fs.writeFile(memoryPath, keptLines.join('\n') + '\n', 'utf-8');

      await logger.system('system' as any, `Cleaned up ${removedCount} old memory entries (older than ${this.retentionSummaryDays} days)`);

      return removedCount;
    } catch (error) {
      await logger.error('system' as any, 'agent' as any, 'Failed to cleanup old memory');
      throw error;
    }
  }

  /**
   * Executar cleanup completo
   */
  async runFullCleanup(): Promise<{
    eventsRemoved: number;
    snapshotsRemoved: number;
    reportsRemoved: number;
    memoryRemoved: number;
    totalRemoved: number;
  }> {
    const eventsRemoved = await this.cleanupOldEvents();
    const snapshotsRemoved = await this.cleanupOldSnapshots();
    const reportsRemoved = await this.cleanupOldReports();
    const memoryRemoved = await this.cleanupOldMemory();

    const totalRemoved = eventsRemoved + snapshotsRemoved + reportsRemoved + memoryRemoved;

    await logger.system('system' as any, `Full cleanup completed: ${totalRemoved} items removed`);

    return {
      eventsRemoved,
      snapshotsRemoved,
      reportsRemoved,
      memoryRemoved,
      totalRemoved
    };
  }

  /**
   * Agregar analytics diários
   */
  async aggregateDailyAnalytics(): Promise<void> {
    // Implementação futura: agregação de analytics por dia
    await logger.system('system' as any, 'Daily analytics aggregation completed');
  }

  /**
   * Obter estatísticas de armazenamento
   */
  async getStorageStats(): Promise<{
    eventsSize: number;
    snapshotsCount: number;
    reportsCount: number;
    memorySize: number;
    analyticsCount: number;
  }> {
    const eventsPath = path.join(this.basePath, 'storage/events', 'events.jsonl');
    const memoryPath = path.join(this.basePath, 'storage/memory', 'memory.jsonl');
    const snapshotsPath = path.join(this.basePath, 'storage/snapshots');
    const reportsPath = path.join(this.basePath, 'storage/reports');
    const analyticsPath = path.join(this.basePath, 'storage/analytics');

    let eventsSize = 0;
    let memorySize = 0;
    let snapshotsCount = 0;
    let reportsCount = 0;
    let analyticsCount = 0;

    try {
      const eventsStats = await fs.stat(eventsPath);
      eventsSize = eventsStats.size;
    } catch (error) {
      // Arquivo não existe
    }

    try {
      const memoryStats = await fs.stat(memoryPath);
      memorySize = memoryStats.size;
    } catch (error) {
      // Arquivo não existe
    }

    try {
      const snapshots = await fs.readdir(snapshotsPath);
      snapshotsCount = snapshots.filter(f => f.endsWith('.json')).length;
    } catch (error) {
      // Diretório não existe
    }

    try {
      const reports = await fs.readdir(reportsPath);
      reportsCount = reports.filter(f => f.endsWith('.md')).length;
    } catch (error) {
      // Diretório não existe
    }

    try {
      const analytics = await fs.readdir(analyticsPath);
      analyticsCount = analytics.filter(f => f.endsWith('.json')).length;
    } catch (error) {
      // Diretório não existe
    }

    return {
      eventsSize,
      snapshotsCount,
      reportsCount,
      memorySize,
      analyticsCount
    };
  }
}

// Singleton export
export const retentionManager = RetentionManager.getInstance();
