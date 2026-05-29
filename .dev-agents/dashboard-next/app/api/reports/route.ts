import { NextResponse } from 'next/server';
import fs from 'fs/promises';
import path from 'path';

const repoRoot = path.join(process.cwd(), '../../');
const reportsPath = path.join(repoRoot, '.dev-agents/reports');
const dailyPath = path.join(repoRoot, '.dev-agents/daily');

async function loadJSONFile(filePath: string) {
  try {
    const data = await fs.readFile(filePath, 'utf8');
    return JSON.parse(data);
  } catch (error) {
    return null;
  }
}

async function loadMarkdownFile(filePath: string) {
  try {
    return await fs.readFile(filePath, 'utf8');
  } catch (error) {
    return null;
  }
}

export async function GET() {
  const ctoSummary = await loadJSONFile(path.join(reportsPath, 'ai-cto-summary.json'));
  const dailySummary = await loadMarkdownFile(path.join(dailyPath, 'daily-summary.md'));
  const triageReport = await loadMarkdownFile(path.join(dailyPath, '../inbox/triage-report.md'));

  const result = {
    ctoSummary: ctoSummary || null,
    dailySummary: dailySummary || null,
    triageReport: triageReport || null,
    lastUpdated: new Date().toISOString()
  };

  return NextResponse.json(result);
}
