import express, { Request, Response } from 'express';
import cors from 'cors';
import { Source, Module } from '../shared/types';
import { eventBus } from '../core/event-bus';
import { storageManager } from '../core/storage-manager';
import { logger } from '../core/logger';

/**
 * Local API Server - FASE 8.2
 * 
 * Dashboard Next.js não deve ler arquivos diretamente.
 * Dashboard consome estas APIs locais.
 * 
 * Benefícios:
 * - Desacoplamento
 * - Performance
 * - Streaming
 * - Arquitetura limpa
 */
const app = express();
const PORT = process.env.PORT || 3011;

// Middleware
app.use(cors());
app.use(express.json());

// Health check
app.get('/health', (req: Request, res: Response) => {
  res.json({ status: 'ok', timestamp: new Date().toISOString() });
});

// Events API
app.get('/api/events', async (req: Request, res: Response) => {
  try {
    const limit = req.query.limit ? parseInt(req.query.limit as string) : undefined;
    const events = await storageManager.readEvents(limit);
    res.json({ events });
  } catch (error) {
    await logger.error(Module.SYSTEM, Source.SERVER, 'Failed to fetch events');
    res.status(500).json({ error: 'Failed to fetch events' });
  }
});

// Risk API
app.get('/api/risk', async (req: Request, res: Response) => {
  try {
    const snapshot = await storageManager.readSnapshot('last-risk-analysis');
    res.json(snapshot || { riskScore: 0, riskLevel: 'unknown' });
  } catch (error) {
    await logger.error(Module.SYSTEM, Source.SERVER, 'Failed to fetch risk');
    res.status(500).json({ error: 'Failed to fetch risk' });
  }
});

// Quality Gate API
app.get('/api/quality-gate', async (req: Request, res: Response) => {
  try {
    const gateResult = await storageManager.readSnapshot('gate-result');
    const preDeployCheck = await storageManager.readSnapshot('last-pre-deploy-check');
    
    res.json({
      status: gateResult?.status || 'unknown',
      passed: gateResult?.passed || false,
      blockers: gateResult?.blockers || [],
      warnings: gateResult?.warnings || [],
      preDeployCheck: preDeployCheck || null
    });
  } catch (error) {
    await logger.error(Module.SYSTEM, Source.SERVER, 'Failed to fetch quality gate');
    res.status(500).json({ error: 'Failed to fetch quality gate' });
  }
});

// Timeline API
app.get('/api/timeline', async (req: Request, res: Response) => {
  try {
    const limit = req.query.limit ? parseInt(req.query.limit as string) : 20;
    const events = await storageManager.readEvents(limit);
    
    // Filtrar eventos de timeline
    const timelineEvents = events.filter(e => 
      e.type === 'incident' || e.type === 'system' || e.type === 'quality-gate'
    );
    
    res.json({ events: timelineEvents });
  } catch (error) {
    await logger.error(Module.SYSTEM, Source.SERVER, 'Failed to fetch timeline');
    res.status(500).json({ error: 'Failed to fetch timeline' });
  }
});

// Incidents API
app.get('/api/incidents', async (req: Request, res: Response) => {
  try {
    const inbox = await storageManager.readSnapshot('inbox');
    res.json(inbox || { incidents: [], summary: { total: 0, criticalPriority: 0 } });
  } catch (error) {
    await logger.error(Module.SYSTEM, Source.SERVER, 'Failed to fetch incidents');
    res.status(500).json({ error: 'Failed to fetch incidents' });
  }
});

// CTO Summary API
app.get('/api/cto-summary', async (req: Request, res: Response) => {
  try {
    const ctoSummary = await storageManager.readSnapshot('ai-cto-summary');
    const dailySummary = await storageManager.readReport('daily-summary');
    
    res.json({
      ctoSummary: ctoSummary || null,
      dailySummary: dailySummary || null
    });
  } catch (error) {
    await logger.error(Module.SYSTEM, Source.SERVER, 'Failed to fetch CTO summary');
    res.status(500).json({ error: 'Failed to fetch CTO summary' });
  }
});

// Overview API
app.get('/api/overview', async (req: Request, res: Response) => {
  try {
    const health = await storageManager.readSnapshot('last-health-check');
    const risk = await storageManager.readSnapshot('last-risk-analysis');
    const gate = await storageManager.readSnapshot('gate-result');
    const preDeploy = await storageManager.readSnapshot('last-pre-deploy-check');
    
    res.json({
      systemHealth: health?.status || 'unknown',
      riskScore: risk?.riskScore || 0,
      riskLevel: risk?.riskLevel || 'unknown',
      qualityGate: gate?.status || 'unknown',
      qualityGateBlockers: gate?.blockers?.length || 0,
      buildStatus: preDeploy?.buildStatus || 'unknown',
      deployReadiness: preDeploy?.deployReadiness || 'unknown'
    });
  } catch (error) {
    await logger.error(Module.SYSTEM, Source.SERVER, 'Failed to fetch overview');
    res.status(500).json({ error: 'Failed to fetch overview' });
  }
});

// Event Bus Stream (SSE - Server-Sent Events)
app.get('/api/events/stream', (req: Request, res: Response) => {
  res.setHeader('Content-Type', 'text/event-stream');
  res.setHeader('Cache-Control', 'no-cache');
  res.setHeader('Connection', 'keep-alive');

  const sendEvent = (event: any) => {
    res.write(`data: ${JSON.stringify(event)}\n\n`);
  };

  // Subscribe to event bus
  const subscriptionId = eventBus.subscribe(sendEvent);

  // Send initial events
  eventBus.getHistory(10).forEach(sendEvent);

  req.on('close', () => {
    eventBus.unsubscribe(subscriptionId);
  });
});

// Error handler
app.use((err: any, req: Request, res: Response, next: any) => {
  logger.error(Module.SYSTEM, Source.SERVER, `Server error: ${err.message}`);
  res.status(500).json({ error: 'Internal server error' });
});

// Start server
export function startServer() {
  return new Promise<void>((resolve) => {
    app.listen(PORT, () => {
      logger.system(Module.SYSTEM, `Local API Server running on port ${PORT}`);
      resolve();
    });
  });
}

export default app;
