// Compatibility pass for the isolated Next 16 candidate, after the official codemod.
// Fail rather than silently introducing a Promise into a synchronous call site.
const fs = require('node:fs');
const path = require('node:path');
const ts = require('typescript');
const change = (file, fn) => fs.writeFileSync(file, fn(fs.readFileSync(file, 'utf8')));
// The codemod can emit an obsolete UnsafeUnwrappedCookies assertion.
// Rebuild this small helper from the original, audited source rather than editing its assertion.
const originalAuth = require('node:child_process').execFileSync('git', ['show', 'HEAD:app/api/_proxy/backendAuth.ts'], {encoding:'utf8'});
fs.writeFileSync('app/api/_proxy/backendAuth.ts', originalAuth
  .replace('export function getAccessTokenFromCookies(requestHeaders?: Headers): string | null', 'export async function getAccessTokenFromCookies(requestHeaders?: Headers): Promise<string | null>')
  .replace('const jar = cookies();', 'const jar = await cookies();'));
change('lib/auth/sessionCookies.ts', s => s
  .replace(/export function (setCsrfCookie|setAuthCookies|setPermissionsCookie|clearPermissionsCookie|clearAuthCookies)\(/g, 'export async function $1(')
  .replace(/const jar = cookies\(\);/g, 'const jar = await cookies();'));
change('app/api/_proxy/backendFetch.ts', s => s.replace(/function (getTenantId|getBranchId)\(/g, 'async function $1('));
change('app/api/admin/users/[userId]/route.ts', s => s.replace('return PATCH(request, { params });', 'return PATCH(request, { params: Promise.resolve(params) });'));
const names = new Set(['getAccessTokenFromCookies', 'setCsrfCookie', 'setAuthCookies', 'setPermissionsCookie', 'clearPermissionsCookie', 'clearAuthCookies']);
function walk(dir) {
  if (!fs.existsSync(dir)) return;
  for (const ent of fs.readdirSync(dir, {withFileTypes:true})) {
    const file = path.join(dir, ent.name);
    if (ent.isDirectory()) { walk(file); continue; }
    if (!/\.tsx?$/.test(file) || file.endsWith('.d.ts')) continue;
    let src = fs.readFileSync(file,'utf8');
    src = src.replace(/\bRefObject<HTMLInputElement>/g, 'RefObject<HTMLInputElement | null>');
    const ast = ts.createSourceFile(file,src,ts.ScriptTarget.Latest,true);
    const inserts = [];
    function visit(node) {
      if(ts.isCallExpression(node) && ts.isIdentifier(node.expression) &&
          (names.has(node.expression.text) || (file === path.join('app','api','_proxy','backendFetch.ts') && ['getTenantId','getBranchId'].includes(node.expression.text))) &&
          !ts.isAwaitExpression(node.parent)) {
        let scope = node.parent;
        while(scope && !ts.isFunctionLike(scope)) scope=scope.parent;
        if (!scope || !scope.modifiers?.some(m=>m.kind===ts.SyntaxKind.AsyncKeyword)) {
          const line=ast.getLineAndCharacterOfPosition(node.getStart(ast)).line+1;
          throw new Error('Manual async migration required: '+file+':'+line);
        }
        inserts.push(node.getStart(ast));
      }
      ts.forEachChild(node,visit);
    }
    visit(ast);
    for(const pos of inserts.sort((a,b)=>b-a)) src=src.slice(0,pos)+'await '+src.slice(pos);
    if(src!==fs.readFileSync(file,'utf8')) fs.writeFileSync(file,src);
  }
}
for(const dir of ['app','lib','components','features','hooks','services']) walk(dir);
console.log('Next 16 async compatibility pass completed.');
