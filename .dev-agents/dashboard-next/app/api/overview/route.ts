import { NextResponse } from 'next/server';
import fs from 'fs/promises';
import path from 'path';

const repoRoot = path.join(process.cwd(), '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');

async function loadJSONFile(filePath: string) {
  try {
    const data = await fs.readFile(filePath, 'utf8');
    return JSON.parse(data);
  } catch (error) {
    return null;
  }
}

export async function GET() {
  const healthCheck = await loadJSONFile(path.join(snapshotsPath, 'last-health-check.json'));
  const riskScores = await loadJSONFile(path.join(analyticsPath, 'risk-scores.json'));
  const qualityGate = await loadJSONFile(path.join(snapshotsPath, 'last-pre-deploy-check.json'));
  const moduleHealth = await loadJSONFile(path.join(analyticsPath, 'module-health.json'));

  const latestRisk = riskScores?.scores?.[riskScores.scores.length - 1] || null;

  const overview = {
    systemHealth: healthCheck?.summary?.health || 'unknown',
    riskScore: latestRisk?.score || 0,
    riskLevel: latestRisk?.level || 'unknown',
    qualityGate: qualityGate?.overall?.ready ? 'ready' : 'blocked',
    qualityGateBlockers: qualityGate?.overall?.blockers?.length || 0,
    qualityGateWarnings: qualityGate?.overall?.warnings?.length || 0,
    buildStatus: healthCheck?.buildStatus || 'unknown',
    deployReadiness: qualityGate?.overall?.ready ? 'ready' : 'not-ready',
    lastUpdated: new Date().toISOString()
  };

  return NextResponse.json(overview);
}
