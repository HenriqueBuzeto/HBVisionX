const fs = require('fs');
const path = require('path');

// Get repository root
const repoRoot = path.join(__dirname, '../../');

// Analyze controller size
function analyzeControllerSize(filePath) {
  if (!fs.existsSync(filePath)) {
    return null;
  }
  
  const content = fs.readFileSync(filePath, 'utf8');
  const lines = content.split('\n').length;
  
  // Count methods
  const methodMatches = content.match(/public\s+\w+\s*\(/g) || [];
  const methodCount = methodMatches.length;
  
  // Calculate average lines per method
  const avgLinesPerMethod = methodCount > 0 ? lines / methodCount : 0;
  
  return {
    path: filePath,
    lines,
    methodCount,
    avgLinesPerMethod,
    isLarge: lines > 300 || methodCount > 10
  };
}

// Detect business logic in controller
function detectBusinessLogicInController(filePath) {
  if (!fs.existsSync(filePath)) {
    return null;
  }
  
  const content = fs.readFileSync(filePath, 'utf8');
  
  // Patterns that indicate business logic
  const businessLogicPatterns = [
    /if\s*\(\s*.*\.price\s*.*\)/gi,
    /if\s*\(\s*.*\.discount\s*.*\)/gi,
    /if\s*\(\s*.*\.stock\s*.*\)/gi,
    /calculate\w*\(/gi,
    /validate\w*\(/gi,
    /compute\w*\(/gi,
    /\.\s*toFixed\(/gi,
    /\.\s*round\(/gi
  ];
  
  const detectedPatterns = [];
  
  for (const pattern of businessLogicPatterns) {
    const matches = content.match(pattern);
    if (matches) {
      detectedPatterns.push({
        pattern: pattern.source,
        count: matches.length
      });
    }
  }
  
  return {
    path: filePath,
    hasBusinessLogic: detectedPatterns.length > 0,
    patterns: detectedPatterns
  };
}

// Detect duplicate logic
function detectDuplicateLogic(directories) {
  const duplicates = [];
  const fileContents = {};
  
  // Collect all file contents
  for (const dir of directories) {
    if (!fs.existsSync(dir)) continue;
    
    const files = fs.readdirSync(dir, { withFileTypes: true });
    
    for (const file of files) {
      if (file.isFile() && (file.name.endsWith('.ts') || file.name.endsWith('.js'))) {
        const filePath = path.join(dir, file.name);
        const content = fs.readFileSync(filePath, 'utf8');
        fileContents[filePath] = content;
      }
    }
  }
  
  // Simple duplicate detection (same function signatures)
  const functionSignatures = {};
  
  for (const [filePath, content] of Object.entries(fileContents)) {
    const signatures = content.match(/function\s+\w+\s*\([^)]*\)|\w+\s*\([^)]*\)\s*=>\s*{/g) || [];
    
    for (const sig of signatures) {
      const normalized = sig.replace(/\s+/g, ' ').trim();
      
      if (!functionSignatures[normalized]) {
        functionSignatures[normalized] = [];
      }
      
      functionSignatures[normalized].push(filePath);
    }
  }
  
  // Find duplicates
  for (const [signature, files] of Object.entries(functionSignatures)) {
    if (files.length > 1) {
      duplicates.push({
        signature,
        files,
        count: files.length
      });
    }
  }
  
  return duplicates;
}

// Detect missing services
function detectMissingServices(controllersDir, servicesDir) {
  const missingServices = [];
  
  if (!fs.existsSync(controllersDir)) {
    return missingServices;
  }
  
  const controllers = fs.readdirSync(controllersDir).filter(f => 
    f.endsWith('.ts') || f.endsWith('.js')
  );
  
  if (!fs.existsSync(servicesDir)) {
    // All controllers are missing services
    return controllers.map(c => ({
      controller: c,
      expectedService: c.replace(/Controller\.(ts|js)/, 'Service.$1'),
      status: 'missing'
    }));
  }
  
  const services = fs.readdirSync(servicesDir).filter(f => 
    f.endsWith('.ts') || f.endsWith('.js')
  );
  
  for (const controller of controllers) {
    const expectedService = controller.replace(/Controller\.(ts|js)/, 'Service.$1');
    
    if (!services.includes(expectedService)) {
      missingServices.push({
        controller,
        expectedService,
        status: 'missing'
      });
    }
  }
  
  return missingServices;
}

// Detect business logic in frontend
function detectBusinessLogicInFrontend(frontendDir) {
  const violations = [];
  
  if (!fs.existsSync(frontendDir)) {
    return violations;
  }
  
  // Patterns that should NOT be in frontend
  const forbiddenPatterns = [
    { pattern: /calculate\w*\(/gi, description: 'Calculation logic' },
    { pattern: /validate\w*\(/gi, description: 'Validation logic (unless UI validation)' },
    { pattern: /approve\s*discount/gi, description: 'Discount approval' },
    { pattern: /fiscal\w*\(/gi, description: 'Fiscal logic' },
    { pattern: /nfe\w*\(/gi, description: 'NF-e logic' },
    { pattern: /payment\w*\.validate/gi, description: 'Payment validation' }
  ];
  
  const files = getAllFiles(frontendDir, ['.ts', '.tsx', '.js', '.jsx']);
  
  for (const file of files) {
    const content = fs.readFileSync(file, 'utf8');
    
    for (const { pattern, description } of forbiddenPatterns) {
      const matches = content.match(pattern);
      if (matches) {
        violations.push({
          file: path.relative(repoRoot, file),
          pattern: description,
          count: matches.length
        });
      }
    }
  }
  
  return violations;
}

// Helper to get all files recursively
function getAllFiles(dir, extensions) {
  const files = [];
  
  if (!fs.existsSync(dir)) {
    return files;
  }
  
  const items = fs.readdirSync(dir, { withFileTypes: true });
  
  for (const item of items) {
    const fullPath = path.join(dir, item.name);
    
    if (item.isDirectory()) {
      files.push(...getAllFiles(fullPath, extensions));
    } else if (item.isFile()) {
      const ext = path.extname(item.name);
      if (extensions.includes(ext)) {
        files.push(fullPath);
      }
    }
  }
  
  return files;
}

// Run full architecture analysis
function runArchitectureAnalysis() {
  const analysis = {
    timestamp: new Date().toISOString(),
    largeControllers: [],
    businessLogicInControllers: [],
    duplicateLogic: [],
    missingServices: [],
    businessLogicInFrontend: [],
    riskScore: 0
  };
  
  // Analyze controllers (example paths)
  const controllersDir = path.join(repoRoot, 'backend/src/OticaSaas.Api/Controllers');
  const servicesDir = path.join(repoRoot, 'backend/src/OticaSaas.Domain/Services');
  const frontendDir = path.join(repoRoot, 'app');
  
  // Large controllers
  if (fs.existsSync(controllersDir)) {
    const controllers = fs.readdirSync(controllersDir).filter(f => 
      f.endsWith('.cs')
    );
    
    for (const controller of controllers) {
      const result = analyzeControllerSize(path.join(controllersDir, controller));
      if (result && result.isLarge) {
        analysis.largeControllers.push(result);
        analysis.riskScore += 10;
      }
    }
  }
  
  // Business logic in controllers
  if (fs.existsSync(controllersDir)) {
    const controllers = fs.readdirSync(controllersDir).filter(f => 
      f.endsWith('.cs')
    );
    
    for (const controller of controllers) {
      const result = detectBusinessLogicInController(path.join(controllersDir, controller));
      if (result && result.hasBusinessLogic) {
        analysis.businessLogicInControllers.push(result);
        analysis.riskScore += 15;
      }
    }
  }
  
  // Missing services
  const missingServices = detectMissingServices(controllersDir, servicesDir);
  analysis.missingServices = missingServices;
  analysis.riskScore += missingServices.length * 5;
  
  // Business logic in frontend
  const frontendViolations = detectBusinessLogicInFrontend(frontendDir);
  analysis.businessLogicInFrontend = frontendViolations;
  analysis.riskScore += frontendViolations.length * 20;
  
  // Determine overall risk level
  if (analysis.riskScore >= 50) {
    analysis.riskLevel = 'critical';
  } else if (analysis.riskScore >= 30) {
    analysis.riskLevel = 'high';
  } else if (analysis.riskScore >= 15) {
    analysis.riskLevel = 'medium';
  } else {
    analysis.riskLevel = 'low';
  }
  
  return analysis;
}

// CLI usage
if (require.main === module) {
  const args = process.argv.slice(2);
  
  if (args.includes('--help') || args.includes('-h')) {
    console.log('Usage: node architecture-analyzer.js [options]');
    console.log('Options:');
    console.log('  --analyze     Run full architecture analysis');
    console.log('  --help        Show this help');
    process.exit(0);
  }
  
  if (args.includes('--analyze')) {
    const analysis = runArchitectureAnalysis();
    
    console.log('[Architecture Analysis]');
    console.log('='.repeat(50));
    console.log(`Risk Score: ${analysis.riskScore}`);
    console.log(`Risk Level: ${analysis.riskLevel.toUpperCase()}`);
    console.log();
    
    if (analysis.largeControllers.length > 0) {
      console.log(`Large Controllers: ${analysis.largeControllers.length}`);
      analysis.largeControllers.forEach(c => {
        console.log(`  - ${c.path}: ${c.lines} lines, ${c.methodCount} methods`);
      });
    }
    
    if (analysis.businessLogicInControllers.length > 0) {
      console.log(`Controllers with Business Logic: ${analysis.businessLogicInControllers.length}`);
    }
    
    if (analysis.missingServices.length > 0) {
      console.log(`Missing Services: ${analysis.missingServices.length}`);
    }
    
    if (analysis.businessLogicInFrontend.length > 0) {
      console.log(`Business Logic in Frontend: ${analysis.businessLogicInFrontend.length}`);
    }
    
    // Save analysis
    const snapshotPath = path.join(repoRoot, 'snapshots/last-architecture-analysis.json');
    fs.writeFileSync(snapshotPath, JSON.stringify(analysis, null, 2));
    console.log(`\nAnalysis saved to: ${snapshotPath}`);
  }
}

module.exports = {
  analyzeControllerSize,
  detectBusinessLogicInController,
  detectDuplicateLogic,
  detectMissingServices,
  detectBusinessLogicInFrontend,
  runArchitectureAnalysis
};
