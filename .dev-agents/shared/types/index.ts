// Shared Types for Otica Agent Command Center

export enum Severity {
  CRITICAL = 'critical',
  HIGH = 'high',
  MEDIUM = 'medium',
  LOW = 'low',
  INFO = 'info'
}

export enum Module {
  FISCAL = 'fiscal',
  FINANCEIRO = 'financeiro',
  PDV = 'pdv',
  RBAC = 'rbac',
  MULTI_TENANT = 'multi-tenant',
  MIGRACAO = 'migracao',
  BACKEND = 'backend',
  FRONTEND = 'frontend',
  SYSTEM = 'system',
  UNKNOWN = 'unknown'
}

export enum Source {
  AGENT = 'agent',
  SCRIPT = 'script',
  COMMAND = 'command',
  DASHBOARD = 'dashboard',
  SYSTEM = 'system',
  SERVER = 'server'
}

export interface BaseEvent {
  id: string;
  correlationId: string;
  timestamp: string;
  severity: Severity;
  module: Module;
  source: Source;
  metadata?: Record<string, any>;
}

export interface IncidentEvent extends BaseEvent {
  type: 'incident';
  message: string;
  error?: string;
  stack?: string;
  workflow?: string;
}

export interface SystemEvent extends BaseEvent {
  type: 'system';
  message: string;
  status: 'online' | 'offline' | 'partial';
}

export interface QualityGateEvent extends BaseEvent {
  type: 'quality-gate';
  status: 'passed' | 'warning' | 'blocked';
  blockers?: string[];
  warnings?: string[];
}

export interface DeployEvent extends BaseEvent {
  type: 'deploy';
  status: 'success' | 'failed' | 'in-progress';
  buildId?: string;
  commitHash?: string;
}

export interface AnalyticsEvent extends BaseEvent {
  type: 'analytics';
  metric: string;
  value: number;
  unit?: string;
}

export type Event = IncidentEvent | SystemEvent | QualityGateEvent | DeployEvent | AnalyticsEvent;

export interface EventSubscription {
  id: string;
  callback: (event: Event) => void;
  filter?: (event: Event) => boolean;
}

export interface StorageConfig {
  basePath: string;
  retentionDays: number;
  compressionEnabled: boolean;
}

export interface LoggerConfig {
  level: 'debug' | 'info' | 'warn' | 'error';
  includeTimestamp: boolean;
  includeCorrelationId: boolean;
  output: 'console' | 'file' | 'both';
}

export interface RuntimeConfig {
  agents: string[];
  healthCheckInterval: number;
  autoRestart: boolean;
}
