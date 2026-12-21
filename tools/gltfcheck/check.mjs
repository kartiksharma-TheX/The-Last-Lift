import validator from 'gltf-validator';
import fs from 'fs';
import path from 'path';
const files = process.argv.slice(2);
let pass=0, fail=0, warn=0;
for (const f of files) {
  try {
    const bytes = new Uint8Array(fs.readFileSync(f));
    const report = await validator.validateBytes(bytes);
    const errs = report.issues.numErrors, warns = report.issues.numWarnings;
    if (errs > 0) { fail++; console.log(`FAIL ${path.basename(f)}: ${errs} errors — ${report.issues.messages.filter(m=>m.severity===0).slice(0,2).map(m=>m.message).join(' | ')}`); }
    else { pass++; if (warns>0) warn++; }
  } catch(e) { fail++; console.log(`THROW ${path.basename(f)}: ${e.message}`); }
}
console.log(`\nvalidated=${files.length} pass=${pass} fail=${fail} (with warnings=${warn})`);
