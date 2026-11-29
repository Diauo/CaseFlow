#!/usr/bin/env python3
"""Aggregate actual verification logs and verify exact packaged bytes."""
from pathlib import Path
import json,hashlib,zipfile,datetime
ROOT=Path(__file__).resolve().parents[1]
LOGS=['final-unit-and-data.log','final-server-http.log','final-real-flowstorage-http.log','final-restart.log']
def sha(data):return hashlib.sha256(data).hexdigest()
def main():
    evidence={};unique=set()
    for name in LOGS:
        text=(ROOT/'evidence/repair'/name).read_text()
        if 'FAIL:' in text or 'Unhandled exception' in text:raise RuntimeError(f'Failed verification log: {name}')
        checks=[line.removeprefix('PASS: ').strip() for line in text.splitlines() if line.startswith('PASS: ')]
        if not checks:raise RuntimeError(f'Empty verification log: {name}')
        evidence[name]={'checks':len(checks),'sha256':sha(text.encode()),'names':checks};unique.update(checks)
    build=json.loads((ROOT/'dist/BUILD.json').read_text())
    for path,digest in build['sources'].items():assert sha((ROOT/path).read_bytes())==digest,f'Source changed: {path}'
    for product in build['products']:
        path=ROOT/'dist'/product['name'];assert sha(path.read_bytes())==product['sha256']
        with zipfile.ZipFile(path) as z:
            assert z.testzip() is None
            manifest=json.loads(z.read('MANIFEST.json'))
            for entry,digest in manifest['files'].items():assert sha(z.read(entry))==digest
            dlls=[x for x in z.namelist() if x.endswith('.dll')];assert len(dlls)==1 and dlls[0].split('/')[-1].startswith('CaseFlow.')
    report={'createdAt':datetime.datetime.now().astimezone().isoformat(timespec='seconds'),'uniquePassedChecks':len(unique),'evidence':evidence,'packages':build['products'],'sourceFingerprintVerified':True,'packageCrcAndHashesVerified':True,'gameAcceptance':'not run; player-operated PC tests required','productionDeployment':'not performed'}
    (ROOT/'evidence/repair/VERIFICATION.json').write_text(json.dumps(report,ensure_ascii=False,indent=2))
    print(json.dumps({'uniquePassedChecks':len(unique),'logCounts':{k:v['checks'] for k,v in evidence.items()},'packages':[p['name'] for p in build['products']]},indent=2))
if __name__=='__main__':main()
