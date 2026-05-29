const fs = require('fs');
const path = require('path');

const repoRoot = path.join(__dirname, '../../');
const analyticsPath = path.join(repoRoot, '.dev-agents/analytics');
const memoryPath = path.join(analyticsPath, 'engineering-memory');

function loadMemory() {
  const memoryJsonPath = path.join(memoryPath, 'memory.jsonl');
  if (!fs.existsSync(memoryJsonPath)) return [];
  
  const memoryText = fs.readFileSync(memoryJsonPath, 'utf8');
  return memoryText.trim().split('\n').map(line => {
    try { return JSON.parse(line); } catch (e) { return null; }
  }).filter(e => e !== null);
}

function saveMemoryEntry(entry) {
  if (!fs.existsSync(memoryPath)) {
    fs.mkdirSync(memoryPath, { recursive: true });
  }
  
  const memoryJsonPath = path.join(memoryPath, 'memory.jsonl');
  const line = JSON.stringify(entry);
  fs.appendFileSync(memoryJsonPath, line + '\n');
}

function createMemoryEntry(problem, rootCause, solution, workflow, resolutionTime, commit) {
  const entry = {
    id: generateId(),
    timestamp: new Date().toISOString(),
    date: new Date().toLocaleDateString('pt-BR'),
    problem: problem,
    rootCause: rootCause,
    solution: solution,
    workflow: workflow,
    resolutionTime: resolutionTime,
    resolutionTimeFormatted: formatResolutionTime(resolutionTime),
    commit: commit,
    status: 'resolved'
  };
  
  saveMemoryEntry(entry);
  return entry;
}

function generateId() {
  return 'mem_' + Date.now() + '_' + Math.random().toString(36).substr(2, 9);
}

function formatResolutionTime(minutes) {
  if (minutes < 60) {
    return minutes + ' minutes';
  }
  const hours = Math.floor(minutes / 60);
  const remainingMinutes = minutes % 60;
  return hours + 'h ' + remainingMinutes + 'm';
}

function searchMemory(query) {
  const memory = loadMemory();
  const queryLower = query.toLowerCase();
  
  return memory.filter(entry => {
    return entry.problem.toLowerCase().includes(queryLower) ||
           entry.rootCause.toLowerCase().includes(queryLower) ||
           entry.solution.toLowerCase().includes(queryLower) ||
           entry.workflow.toLowerCase().includes(queryLower);
  });
}

function getSimilarProblems(problem) {
  const memory = loadMemory();
  const problemLower = problem.toLowerCase();
  
  const similar = memory.filter(entry => {
    const similarity = calculateSimilarity(problemLower, entry.problem.toLowerCase());
    return similarity > 0.3;
  });
  
  return similar.map(entry => ({
    ...entry,
    similarity: calculateSimilarity(problemLower, entry.problem.toLowerCase())
  })).sort((a, b) => b.similarity - a.similarity);
}

function calculateSimilarity(str1, str2) {
  const words1 = str1.split(' ');
  const words2 = str2.split(' ');
  
  let matches = 0;
  for (const word of words1) {
    if (words2.includes(word)) {
      matches++;
    }
  }
  
  return matches / Math.max(words1.length, words2.length);
}

function getMemoryStatistics() {
  const memory = loadMemory();
  
  const stats = {
    totalEntries: memory.length,
    byWorkflow: {},
    averageResolutionTime: 0,
    mostCommonProblems: {},
    recentEntries: memory.slice(-10)
  };
  
  if (memory.length > 0) {
    const totalResolutionTime = memory.reduce((sum, entry) => sum + (entry.resolutionTime || 0), 0);
    stats.averageResolutionTime = Math.round(totalResolutionTime / memory.length);
    
    memory.forEach(entry => {
      if (entry.workflow) {
        stats.byWorkflow[entry.workflow] = (stats.byWorkflow[entry.workflow] || 0) + 1;
      }
      
      if (entry.problem) {
        const problemKey = entry.problem.split(' ').slice(0, 3).join(' ');
        stats.mostCommonProblems[problemKey] = (stats.mostCommonProblems[problemKey] || 0) + 1;
      }
    });
  }
  
  return stats;
}

function generateMemoryReport() {
  const memory = loadMemory();
  const stats = getMemoryStatistics();
  
  let md = '# Engineering Memory Report\n\n';
  md += '**Generated:** ' + new Date().toLocaleString('pt-BR') + '\n\n';
  
  md += '## Statistics\n\n';
  md += '- **Total Entries:** ' + stats.totalEntries + '\n';
  md += '- **Average Resolution Time:** ' + stats.averageResolutionTime + ' minutes\n\n';
  
  if (Object.keys(stats.byWorkflow).length > 0) {
    md += '## Workflows Used\n\n';
    for (const [workflow, count] of Object.entries(stats.byWorkflow)) {
      md += '- **' + workflow + '**: ' + count + ' times\n';
    }
    md += '\n';
  }
  
  if (Object.keys(stats.mostCommonProblems).length > 0) {
    md += '## Most Common Problems\n\n';
    const sorted = Object.entries(stats.mostCommonProblems)
      .sort((a, b) => b[1] - a[1])
      .slice(0, 5);
    
    sorted.forEach(([problem, count]) => {
      md += '- **' + problem + '**: ' + count + ' occurrences\n';
    });
    md += '\n';
  }
  
  md += '## Recent Memory Entries\n\n';
  stats.recentEntries.slice(-5).reverse().forEach(entry => {
    md += '### ' + entry.problem + '\n';
    md += '**Date:** ' + entry.date + '\n';
    md += '**Root Cause:** ' + entry.rootCause + '\n';
    md += '**Solution:** ' + entry.solution + '\n';
    md += '**Workflow:** ' + entry.workflow + '\n';
    md += '**Resolution Time:** ' + entry.resolutionTimeFormatted + '\n';
    if (entry.commit) {
      md += '**Commit:** ' + entry.commit + '\n';
    }
    md += '\n';
  });
  
  return md;
}

function saveMemoryReport() {
  const reportPath = path.join(memoryPath, 'memory-report.md');
  const markdown = generateMemoryReport();
  fs.writeFileSync(reportPath, markdown);
}

if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node engineering-memory.js [options]');
    console.log('Options:');
    console.log('  --add <problem> <rootCause> <solution> <workflow> <time> <commit>');
    console.log('  --search <query>              Search memory');
    console.log('  --similar <problem>           Find similar problems');
    console.log('  --stats                       Show statistics');
    console.log('  --report                      Generate report');
    console.log('  --help                        Show this help');
    process.exit(0);
  }

  if (args.includes('--add')) {
    const problem = args[args.indexOf('--add') + 1];
    const rootCause = args[args.indexOf('--add') + 2];
    const solution = args[args.indexOf('--add') + 3];
    const workflow = args[args.indexOf('--add') + 4];
    const resolutionTime = parseInt(args[args.indexOf('--add') + 5]) || 0;
    const commit = args[args.indexOf('--add') + 6] || null;
    
    if (problem && rootCause && solution) {
      const entry = createMemoryEntry(problem, rootCause, solution, workflow, resolutionTime, commit);
      console.log('Memory entry saved: ' + entry.id);
    } else {
      console.error('Missing required arguments: problem, rootCause, solution');
    }
  }

  if (args.includes('--search')) {
    const query = args[args.indexOf('--search') + 1];
    if (query) {
      const results = searchMemory(query);
      console.log('Found ' + results.length + ' results for: ' + query);
      results.forEach(entry => {
        console.log('\n' + entry.problem);
        console.log('  Root Cause: ' + entry.rootCause);
        console.log('  Solution: ' + entry.solution);
        console.log('  Workflow: ' + entry.workflow);
      });
    }
  }

  if (args.includes('--similar')) {
    const problem = args[args.indexOf('--similar') + 1];
    if (problem) {
      const similar = getSimilarProblems(problem);
      console.log('Found ' + similar.length + ' similar problems');
      similar.forEach(entry => {
        console.log('\n' + entry.problem + ' (similarity: ' + (entry.similarity * 100).toFixed(0) + '%)');
        console.log('  Root Cause: ' + entry.rootCause);
        console.log('  Solution: ' + entry.solution);
        console.log('  Workflow: ' + entry.workflow);
      });
    }
  }

  if (args.includes('--stats')) {
    const stats = getMemoryStatistics();
    console.log('\nENGINEERING MEMORY STATISTICS');
    console.log('='.repeat(50));
    console.log('Total Entries: ' + stats.totalEntries);
    console.log('Average Resolution Time: ' + stats.averageResolutionTime + ' minutes');
    console.log('\nWorkflows Used:');
    for (const [workflow, count] of Object.entries(stats.byWorkflow)) {
      console.log('  ' + workflow + ': ' + count);
    }
  }

  if (args.includes('--report')) {
    saveMemoryReport();
    console.log('Report saved to: .dev-agents/analytics/engineering-memory/memory-report.md');
  }
}

module.exports = { 
  createMemoryEntry, 
  searchMemory, 
  getSimilarProblems, 
  getMemoryStatistics, 
  saveMemoryReport 
};
