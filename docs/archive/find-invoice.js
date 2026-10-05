const fs = require('fs');
const path = require('path');

function findDirs(dir) {
    let results = [];
    const list = fs.readdirSync(dir);
    for (const file of list) {
        const filePath = path.resolve(dir, file);
        try {
            const stat = fs.statSync(filePath);
            if (stat && stat.isDirectory()) {
                if (file === '[invoiceId]') {
                    results.push(filePath);
                } else {
                    results = results.concat(findDirs(filePath));
                }
            }
        } catch (e) {
            // Ignore errors
        }
    }
    return results;
}

const res = findDirs('c:\\Users\\HB Studio Dev\\Documents\\otica system\\app');
console.log(res.join('\n'));
