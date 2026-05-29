/**
 * Cache Manager - FASE 8.3
 * 
 * Implementa cache em memória com TTL.
 * 
 * Benefícios:
 * - Reduz I/O de disco
 * - Acelera leituras frequentes
 * - TTL automático
 * - Estatísticas de cache
 */
export class CacheManager {
  private static instance: CacheManager;
  private cache: Map<string, { value: any; expiresAt: number }>;
  private defaultTTL: number; // milliseconds
  private stats: {
    hits: number;
    misses: number;
    sets: number;
    deletes: number;
  };

  private constructor(defaultTTL: number = 5 * 60 * 1000) { // 5 minutos padrão
    this.cache = new Map();
    this.defaultTTL = defaultTTL;
    this.stats = {
      hits: 0,
      misses: 0,
      sets: 0,
      deletes: 0
    };

    // Limpar cache expirado a cada minuto
    setInterval(() => this.cleanupExpired(), 60 * 1000);
  }

  static getInstance(defaultTTL?: number): CacheManager {
    if (!CacheManager.instance) {
      CacheManager.instance = new CacheManager(defaultTTL);
    }
    return CacheManager.instance;
  }

  /**
   * Definir valor no cache
   */
  set(key: string, value: any, ttl?: number): void {
    const expiresAt = Date.now() + (ttl || this.defaultTTL);
    this.cache.set(key, { value, expiresAt });
    this.stats.sets++;
  }

  /**
   * Obter valor do cache
   */
  get(key: string): any | null {
    const entry = this.cache.get(key);

    if (!entry) {
      this.stats.misses++;
      return null;
    }

    if (Date.now() > entry.expiresAt) {
      this.cache.delete(key);
      this.stats.misses++;
      return null;
    }

    this.stats.hits++;
    return entry.value;
  }

  /**
   * Verificar se chave existe
   */
  has(key: string): boolean {
    const entry = this.cache.get(key);

    if (!entry) {
      return false;
    }

    if (Date.now() > entry.expiresAt) {
      this.cache.delete(key);
      return false;
    }

    return true;
  }

  /**
   * Deletar chave
   */
  delete(key: string): boolean {
    const deleted = this.cache.delete(key);
    if (deleted) {
      this.stats.deletes++;
    }
    return deleted;
  }

  /**
   * Limpar todo o cache
   */
  clear(): void {
    const size = this.cache.size;
    this.cache.clear();
    this.stats.deletes += size;
  }

  /**
   * Limpar cache expirado
   */
  private cleanupExpired(): number {
    let cleaned = 0;
    const now = Date.now();

    for (const [key, entry] of this.cache.entries()) {
      if (now > entry.expiresAt) {
        this.cache.delete(key);
        cleaned++;
      }
    }

    return cleaned;
  }

  /**
   * Obter ou definir (get-or-set)
   */
  getOrSet(key: string, factory: () => any, ttl?: number): any {
    const cached = this.get(key);
    if (cached !== null) {
      return cached;
    }

    const value = factory();
    this.set(key, value, ttl);
    return value;
  }

  /**
   * Obter estatísticas
   */
  getStats(): {
    size: number;
    hits: number;
    misses: number;
    hitRate: number;
    sets: number;
    deletes: number;
  } {
    const total = this.stats.hits + this.stats.misses;
    const hitRate = total > 0 ? (this.stats.hits / total) * 100 : 0;

    return {
      size: this.cache.size,
      hits: this.stats.hits,
      misses: this.stats.misses,
      hitRate,
      sets: this.stats.sets,
      deletes: this.stats.deletes
    };
  }

  /**
   * Resetar estatísticas
   */
  resetStats(): void {
    this.stats = {
      hits: 0,
      misses: 0,
      sets: 0,
      deletes: 0
    };
  }

  /**
   * Obter todas as chaves
   */
  keys(): string[] {
    return Array.from(this.cache.keys());
  }

  /**
   * Obter tamanho do cache
   */
  size(): number {
    return this.cache.size;
  }
}

// Singleton export
export const cacheManager = CacheManager.getInstance();
