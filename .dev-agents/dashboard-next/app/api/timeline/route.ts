import { NextResponse } from 'next/server';
import fs from 'fs/promises';
import path from 'path';

const repoRoot = path.join(process.cwd(), '../../');
const timelinePath = path.join(repoRoot, '.dev-agents/timeline');

export async function GET() {
  const timelineJsonPath = path.join(timelinePath, 'timeline.jsonl');
  
  try {
    const timelineText = await fs.readFile(timelineJsonPath, 'utf8');
    const timeline = timelineText.trim().split('\n').map(line => {
      try { return JSON.parse(line); } catch (e) { return null; }
    }).filter(e => e !== null);
    
    const recentTimeline = timeline.slice(-20);
    
    return NextResponse.json({
      timeline: recentTimeline,
      total: timeline.length,
      lastUpdated: new Date().toISOString()
    });
  } catch (error) {
    return NextResponse.json({ timeline: [], total: 0, lastUpdated: new Date().toISOString() });
  }
}
