import { NextResponse } from 'next/server';
import fs from 'fs/promises';
import path from 'path';

const repoRoot = path.join(process.cwd(), '../../');
const snapshotsPath = path.join(repoRoot, '.dev-agents/snapshots');
const qualityGatesPath = path.join(repoRoot, '.dev-agents/quality-gates');

async function loadJSONFile(filePath: string) {
  try {
    const data = await fs.readFile(filePath, 'utf8');
    return JSON.parse(data);
  } catch (error) {
    return null;
  }
}

export async function GET() {
  const qualityGate = await loadJSONFile(path.join(qualityGatesPath, 'gate-result.json'));
  const preDeploy = await loadJSONFile(path.join(snapshotsPath, 'last-pre-deploy-check.json'));

  const result = {
    passed: qualityGate?.passed || false,
    status: qualityGate?.status || 'unknown',
    blockers: qualityGate?.blockers || [],
    warnings: qualityGate?.warnings || [],
    recommendedActions: qualityGate?.recommendedActions || [],
    preDeployReady: preDeploy?.overall?.ready || false,
    preDeployRisk: preDeploy?.overall?.riskLevel || 'unknown',
    lastUpdated: new Date().toISOString()
  };

  return NextResponse.json(result);
}
