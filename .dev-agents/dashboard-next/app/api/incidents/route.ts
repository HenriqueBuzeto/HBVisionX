import { NextResponse } from 'next/server';
import fs from 'fs/promises';
import path from 'path';

const repoRoot = path.join(process.cwd(), '../../');
const inboxPath = path.join(repoRoot, '.dev-agents/inbox');

async function loadJSONFile(filePath: string) {
  try {
    const data = await fs.readFile(filePath, 'utf8');
    return JSON.parse(data);
  } catch (error) {
    return null;
  }
}

export async function GET() {
  const inbox = await loadJSONFile(path.join(inboxPath, 'inbox.json'));

  const result = {
    incidents: inbox?.incidents || [],
    summary: inbox?.summary || {
      total: 0,
      new: 0,
      investigating: 0,
      resolved: 0,
      criticalPriority: 0,
      highPriority: 0
    },
    lastUpdated: new Date().toISOString()
  };

  return NextResponse.json(result);
}
