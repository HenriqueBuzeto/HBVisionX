const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const ROUTES = [
  { path: '/estoque/geral', name: '01_geral' },
  { path: '/estoque/por-filial', name: '02_por_filial' },
  { path: '/estoque/movimentacoes', name: '03_movimentacoes' },
  { path: '/estoque/ajustes', name: '04_ajustes' },
  { path: '/estoque/transferencias', name: '05_transferencias' },
  { path: '/estoque/reservas', name: '06_reservas' },
  { path: '/estoque/inventario', name: '07_inventario' },
  { path: '/estoque/condicional', name: '08_condicional' },
  { path: '/estoque/consignacao', name: '09_consignacao' },
  { path: '/estoque/minimo', name: '10_minimo' },
  { path: '/estoque/parados', name: '11_parados' },
  { path: '/estoque/giro', name: '12_giro' },
  { path: '/estoque/alertas', name: '13_alertas' },
  { path: '/estoque/auditoria', name: '14_auditoria' }
];

(async () => {
  const browser = await chromium.launch({
    executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
    headless: true
  });

  const results = [];

  // Desktop context
  const desktopCtx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const desktopPage = await desktopCtx.newPage();

  // Mobile context
  const mobileCtx = await browser.newContext({ 
    viewport: { width: 390, height: 844 },
    isMobile: true,
    userAgent: 'Mozilla/5.0 (iPhone; CPU iPhone OS 16_0 like Mac OS X) AppleWebKit/605.1.15'
  });
  const mobilePage = await mobileCtx.newPage();

  console.log('Navigating to login page...');
  await desktopPage.goto('http://localhost:3000/login', { waitUntil: 'networkidle' });

  // Locate the visible email and password inputs
  const emailInput = desktopPage.locator('input[type="email"]').first();
  const passwordInput = desktopPage.locator('input[type="password"]').first();
  const submitButton = desktopPage.locator('button[type="submit"]').first();

  console.log('Filling credentials...');
  await emailInput.fill('admin@hbstudiodev.com');
  await passwordInput.fill('hique03@');
  await submitButton.click();

  console.log('Waiting for authentication navigation...');
  await desktopPage.waitForURL(url => !url.pathname.includes('/login') && !url.pathname.includes('/access'), { timeout: 20000 });
  console.log('Desktop logged in, authenticated URL:', desktopPage.url());

  // Share authenticated session cookies with mobile context
  const cookies = await desktopCtx.cookies();
  await mobileCtx.addCookies(cookies);

  for (const r of ROUTES) {
    const res = { route: r.path, desktop: 'FAIL', mobile: 'FAIL', errors: [] };

    try {
      const pageErrors = [];
      desktopPage.on('pageerror', err => pageErrors.push(err.message));
      await desktopPage.goto('http://localhost:3000' + r.path, { waitUntil: 'networkidle', timeout: 25000 });
      await desktopPage.waitForTimeout(1500);
      const deskScreenshotPath = path.join('docs', 'qa', 'screenshots', 'desktop', `${r.name}.png`);
      await desktopPage.screenshot({ path: deskScreenshotPath, fullPage: true });
      res.desktop = 'PASS';
      res.deskPath = deskScreenshotPath;
      if (pageErrors.length > 0) res.errors.push(...pageErrors);
    } catch (e) {
      res.desktopError = e.message;
    }

    try {
      await mobilePage.goto('http://localhost:3000' + r.path, { waitUntil: 'networkidle', timeout: 25000 });
      await mobilePage.waitForTimeout(1500);
      const mobScreenshotPath = path.join('docs', 'qa', 'screenshots', 'mobile', `${r.name}.png`);
      await mobilePage.screenshot({ path: mobScreenshotPath, fullPage: true });
      res.mobile = 'PASS';
      res.mobPath = mobScreenshotPath;
    } catch (e) {
      res.mobileError = e.message;
    }

    console.log(`Route ${r.path} -> Desktop: ${res.desktop}, Mobile: ${res.mobile}`);
    results.push(res);
  }

  await browser.close();
  fs.writeFileSync('docs/qa/qa_visual_results.json', JSON.stringify(results, null, 2));
  console.log('QA VISUAL FINISHED SUCCESSFULLY!');
})();
