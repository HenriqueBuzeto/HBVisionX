const fs = require('fs');
const path = require('path');

function walk(dir) {
    const files = fs.readdirSync(dir);
    for (const file of files) {
        const fullPath = path.join(dir, file);
        if (fs.statSync(fullPath).isDirectory()) {
            if (file.includes('invoiceId')) {
                fs.appendFileSync('invoice_dirs.txt', fullPath + '\n');
            }
            walk(fullPath);
        }
    }
}

try {
    fs.unlinkSync('invoice_dirs.txt');
} catch (e) {}

walk('app');
console.log('done');
