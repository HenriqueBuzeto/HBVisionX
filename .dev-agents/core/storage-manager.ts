import { promises as fs } from 'fs';
import path from 'path';
import { Event, StorageConfig } from '../shared/types';
import { eventBus } from './event-bus';

/**
 * Unified Storage Layer - FASE 8.1
 * 
 * Padroniza escrita/leitura de:
 * - eventos
 * - relatórios
 * - snapshots
 * - analytics
 * - memória
 * 
 * Benefícios:
 * - Centraliza leitura/escrita
 * - Padroniza formatos
 * - Facilita cache
 * - Gerencia retenção
 * - Simplifica limpeza
 */
export class StorageManager {
  private static instance: StorageManager;
  private config: StorageConfig;
  private cache: Map<string, any> = new Map();
  private cacheMaxSize = 100;

  private constructor(config?: Partial<StorageConfig>) {
    this.config = {
      basePath: path.join(process.cwd(), '.dev-agents'),
      retentionDays: 7,
      compressionEnabled: false,
      ...config
    };

    this.ensureDirectories();
  }

  static getInstance(config?: Partial<StorageConfig>): StorageManager {
    if (!StorageManager.instance) {
      StorageManager.instance = new StorageManager(config);
    }
    return StorageManager.instance;
  }

  /**
   * Garantir que diretórios existam
   */
  private async ensureDirectories(): Promise<void> {
    const dirs = [
      'storage/events',
      'storage/reports',
      'storage/snapshots',
      'storage/memory',
      'storage/analytics',
      'storage/retention'
    ];

    for (const dir of dirs) {
      const fullPath = path.join(this.config.basePath, dir);
      try {
        await fs.mkdir(fullPath, { recursive: true });
      } catch (error) {
        console.error(`Failed to create directory ${fullPath}:`, error);
      }
    }
  }

  /**
   * Escrever evento (JSONL)
   */
  async writeEvent(event: Event): Promise<void> {
    const eventsPath = path.join(this.config.basePath, 'storage/events', 'events.jsonl');
    const line = JSON.stringify(event) + '\n';

    try {
      await fs.appendFile(eventsPath, line, 'utf-8');
      
      // Invalidar cache
      this.cache.delete('events');
      
      // Emitir evento de escrita
      eventBus.emit({
        type: 'analytics' as any,
        metric: 'events_written',
        value: 1,
        severity: 'info' as any,
        module: 'system' as any,
        source: 'system' as any,
        message: 'Event written to storage',
        id: crypto.randomUUID(),
        correlationId: crypto.randomUUID(),
        timestamp: new Date().toISOString()
      } as any);
    } catch (error) {
      console.error('Failed to write event:', error);
      throw error;
    }
  }

  /**
   * Ler eventos (JSONL)
   */
  async readEvents(limit?: number, filter?: (event: Event) => boolean): Promise<Event[]> {
    const cacheKey = `events:${limit || 'all'}`;
    
    // Verificar cache
    if (this.cache.has(cacheKey)) {
      return this.cache.get(cacheKey);
    }

    const eventsPath = path.join(this.config.basePath, 'storage/events', 'events.jsonl');
    
    try {
      const content = await fs.readFile(eventsPath, 'utf-8');
      const lines = content.trim().split('\n').filter(line => line.trim());
      let events = lines.map(line => JSON.parse(line));

      // Aplicar filtro
      if (filter) {
        events = events.filter(filter);
      }

      // Aplicar limite
      if (limit) {
        events = events.slice(-limit);
      }

      // Cache
      if (this.cache.size < this.cacheMaxSize) {
        this.cache.set(cacheKey, events);
      }

      return events;
    } catch (error) {
      // Arquivo não existe ainda
      if ((error as any).code === 'ENOENT') {
        return [];
      }
      console.error('Failed to read events:', error);
      throw error;
    }
  }

  /**
   * Salvar snapshot (JSON)
   */
  async saveSnapshot(name: string, data: any): Promise<void> {
    const snapshotPath = path.join(this.config.basePath, 'storage/snapshots', `${name}.json`);

    try {
      await fs.writeFile(snapshotPath, JSON.stringify(data, null, 2), 'utf-8');
      
      // Emitir evento
      eventBus.emit({
        type: 'analytics' as any,
        metric: 'snapshot_saved',
        value: 1,
        severity: 'info' as any,
        module: 'system' as any,
        source: 'system' as any,
        message: `Snapshot ${name} saved`,
        id: '',
        correlationId: '',
        timestamp: new Date().toISOString()
      });
    } catch (error) {
      console.error(`Failed to save snapshot ${name}:`, error);
      throw error;
    }
  }

  /**
   * Ler snapshot (JSON)
   */
  async readSnapshot(name: string): Promise<any> {
    const snapshotPath = path.join(this.config.basePath, 'storage/snapshots', `${name}.json`);
    const cacheKey = `snapshot:${name}`;

    // Verificar cache
    if (this.cache.has(cacheKey)) {
      return this.cache.get(cacheKey);
    }

    try {
      const content = await fs.readFile(snapshotPath, 'utf-8');
      const data = JSON.parse(content);

      // Cache
      if (this.cache.size < this.cacheMaxSize) {
        this.cache.set(cacheKey, data);
      }

      return data;
    } catch (error) {
      // Arquivo não existe
      if ((error as any).code === 'ENOENT') {
        return null;
      }
      console.error(`Failed to read snapshot ${name}:`, error);
      throw error;
    }
  }

  /**
   * Adicionar à memória (JSONL)
   */
  async appendMemory(entry: any): Promise<void> {
    const memoryPath = path.join(this.config.basePath, 'storage/memory', 'memory.jsonl');
    const line = JSON.stringify(entry) + '\n';

    try {
      await fs.appendFile(memoryPath, line, 'utf-8');
      
      // Invalidar cache
      this.cache.delete('memory');
    } catch (error) {
      console.error('Failed to append memory:', error);
      throw error;
    }
  }

  /**
   * Ler memória (JSONL)
   */
  async readMemory(limit?: number, filter?: (entry: any) => boolean): Promise<any[]> {
    const cacheKey = `memory:${limit || 'all'}`;
    
    // Verificar cache
    if (this.cache.has(cacheKey)) {
      return this.cache.get(cacheKey);
    }

    const memoryPath = path.join(this.config.basePath, 'storage/memory', 'memory.jsonl');
    
    try {
      const content = await fs.readFile(memoryPath, 'utf-8');
      const lines = content.trim().split('\n').filter(line => line.trim());
      let entries = lines.map(line => JSON.parse(line));

      // Aplicar filtro
      if (filter) {
        entries = entries.filter(filter);
      }

      // Aplicar limite
      if (limit) {
        entries = entries.slice(-limit);
      }

      // Cache
      if (this.cache.size < this.cacheMaxSize) {
        this.cache.set(cacheKey, entries);
      }

      return entries;
    } catch (error) {
      // Arquivo não existe ainda
      if ((error as any).code === 'ENOENT') {
        return [];
      }
      console.error('Failed to read memory:', error);
      throw error;
    }
  }

  /**
   * Salvar relatório (Markdown)
   */
  async saveReport(name: string, content: string): Promise<void> {
    const reportPath = path.join(this.config.basePath, 'storage/reports', `${name}.md`);

    try {
      await fs.writeFile(reportPath, content, 'utf-8');
      
      // Emitir evento
      eventBus.emit({
        type: 'analytics' as any,
        metric: 'report_saved',
        value: 1,
        severity: 'info' as any,
        module: 'system' as any,
        source: 'system' as any,
        message: `Report ${name} saved`,
        id: '',
        correlationId: '',
        timestamp: new Date().toISOString()
      });
    } catch (error) {
      console.error(`Failed to save report ${name}:`, error);
      throw error;
    }
  }

  /**
   * Ler relatório (Markdown)
   */
  async readReport(name: string): Promise<string | null> {
    const reportPath = path.join(this.config.basePath, 'storage/reports', `${name}.md`);

    try {
      const content = await fs.readFile(reportPath, 'utf-8');
      return content;
    } catch (error) {
      // Arquivo não existe
      if ((error as any).code === 'ENOENT') {
        return null;
      }
      console.error(`Failed to read report ${name}:`, error);
      throw error;
    }
  }

  /**
   * Salvar analytics (JSON)
   */
  async saveAnalytics(name: string, data: any): Promise<void> {
    const analyticsPath = path.join(this.config.basePath, 'storage/analytics', `${name}.json`);

    try {
      await fs.writeFile(analyticsPath, JSON.stringify(data, null, 2), 'utf-8');
    } catch (error) {
      console.error(`Failed to save analytics ${name}:`, error);
      throw error;
    }
  }

  /**
   * Ler analytics (JSON)
   */
  async readAnalytics(name: string): Promise<any> {
    const analyticsPath = path.join(this.config.basePath, 'storage/analytics', `${name}.json`);
    const cacheKey = `analytics:${name}`;

    // Verificar cache
    if (this.cache.has(cacheKey)) {
      return this.cache.get(cacheKey);
    }

    try {
      const content = await fs.readFile(analyticsPath, 'utf-8');
      const data = JSON.parse(content);

      // Cache
      if (this.cache.size < this.cacheMaxSize) {
        this.cache.set(cacheKey, data);
      }

      return data;
    } catch (error) {
      // Arquivo não existe
      if ((error as any).code === 'ENOENT') {
        return null;
      }
      console.error(`Failed to read analytics ${name}:`, error);
      throw error;
    }
  }

  /**
   * Limpar cache
   */
  clearCache(): void {
    this.cache.clear();
  }

  /**
   * Obter estatísticas
   */
  async getStats(): Promise<{
    cacheSize: number;
    eventsCount: number;
    memoryCount: number;
    snapshotsCount: number;
    reportsCount: number;
  }> {
    const events = await this.readEvents();
    const memory = await this.readMemory();

    const snapshotsPath = path.join(this.config.basePath, 'storage/snapshots');
    const reportsPath = path.join(this.config.basePath, 'storage/reports');

    let snapshotsCount = 0;
    let reportsCount = 0;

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

    return {
      cacheSize: this.cache.size,
      eventsCount: events.length,
      memoryCount: memory.length,
      snapshotsCount,
      reportsCount
    };
  }
}

// Singleton export
export const storageManager = StorageManager.getInstance();
