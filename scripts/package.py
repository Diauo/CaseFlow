#!/usr/bin/env python3
"""Build two deterministic CaseFlow-only test archives; never deploy."""
from pathlib import Path
import hashlib,json,zipfile,subprocess
ROOT=Path(__file__).resolve().parents[1]
VERSION='1.0.0'
def sha(data):return hashlib.sha256(data).hexdigest()
def archive(component,binary,target):
    # Ship the plugin binary and nothing else: no README, no license, no manifest.
    payload={target:binary.read_bytes()}
    if not payload[target].startswith(b'MZ') or len(payload[target])<1024:raise RuntimeError(f'Invalid/missing binary: {binary}')
    output=ROOT/'dist'/f'CaseFlow-{VERSION}-{component}.zip'
    with zipfile.ZipFile(output,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as z:
        for name,data in sorted(payload.items()):
            info=zipfile.ZipInfo(name,(1980,1,1,0,0,0));info.compress_type=zipfile.ZIP_DEFLATED;info.external_attr=0o100644<<16;z.writestr(info,data)
    with zipfile.ZipFile(output) as z:
        assert z.testzip() is None
        assert set(z.namelist())==set(payload)
        assert sha(z.read(target))==sha(payload[target])
    return {'name':output.name,'sha256':sha(output.read_bytes()),'bytes':output.stat().st_size,'dllSha256':sha(payload[target])}
def main():
    (ROOT/'dist').mkdir(exist_ok=True)
    products=[archive('client',ROOT/'src/CaseFlow.Client/bin/Release/netstandard2.1/CaseFlow.Client.dll','BepInEx/plugins/CaseFlow/CaseFlow.Client.dll'),archive('server',ROOT/'src/CaseFlow.Server/bin/Release/net10.0/CaseFlow.Server.dll','SPT_Runtime/user/mods/CaseFlow/CaseFlow.Server.dll')]
    (ROOT/'dist/SHA256SUMS').write_text(''.join(f"{x['sha256']}  {x['name']}\n" for x in products))
    sources={str(p.relative_to(ROOT)):sha(p.read_bytes()) for folder in ('src','tests') for p in (ROOT/folder).rglob('*') if p.is_file() and not {'bin','obj','__pycache__'}.intersection(p.parts)}
    for name in ('Directory.Build.props','NuGet.Config','build.sh','scripts/package.py','README.md','LICENSE'):
        sources[name]=sha((ROOT/name).read_bytes())
    report={'project':'CaseFlow','version':VERSION,'git':subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip(),'products':products,'sources':sources,'gameAcceptance':'author-verified 1.0.0'}
    (ROOT/'dist/BUILD.json').write_text(json.dumps(report,ensure_ascii=False,indent=2))
    print(json.dumps(products,indent=2))
if __name__=='__main__':main()
