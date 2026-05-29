import { NextResponse } from 'next/server';
import fs from 'fs/promises';
import path from 'path';

const repoRoot = path.join(process.cwd(), '../../');
const logsPath = path.join(repoRoot, '.dev-agents/logs');

export async function GET() {
  const eventsPath = path.join(logsPath, 'events.jsonl');
  
  try {
    const eventsText = await fs.readFile(eventsPath, 'utf8');
    const events = eventsText.trim().split('\n').map(line => {
      try { return JSON.parse(line); } catch (e) { return null; }
    }).filter(e => e !== null);
    
    const recentEvents = events.slice(-50);
    const criticalCount = recentEvents.filter(e => e.severity === 'critical').length;
    const highCount = recentEvents.filter(e => e.severity === 'high').length;
    
    return NextResponse.json({
      events: recentEvents,
      summary: {
        total: recentEvents.length,
        critical: criticalCount,
        high: highCount,
        medium: recentEvents.filter(e => e.severity === 'medium').length,
        low: recentEvents.filter(e => e.severity === 'low').length
      }
    });
  } catch (error) {
    return NextResponse.json({ events: [], summary: { total: 0, critical: 0, high: 0, medium: 0, low: 0 } });
  }
}
