"""Compile current runtime sources using Unity's existing response file, into Artifacts only."""
import pathlib
import subprocess
import json

root = pathlib.Path(__file__).resolve().parents[2]
responses = list((root / 'Library/Bee/artifacts').glob('*.dag/Assembly-CSharp.rsp'))
source = max(responses, key=lambda p: p.stat().st_mtime)
out = root / 'Artifacts/PlanAudit/Compile'
out.mkdir(parents=True, exist_ok=True)
lines = source.read_text(encoding='utf-8-sig').splitlines()
lines = [s for s in lines if not s.startswith(('-out:', '-refout:'))]
lines.append('-out:"Artifacts/PlanAudit/Compile/Assembly-CSharp.dll"')
for path in (root / 'Assets/Game/Scripts').rglob('*.cs'):
    relative = path.relative_to(root).as_posix()
    if not any(s.strip('"').replace('\\', '/') == relative for s in lines):
        lines.append('"' + relative + '"')
rsp = out / 'runtime.rsp'
rsp.write_text('\n'.join(lines), encoding='utf-8')
compiler = pathlib.Path('C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data/DotNetSdkRoslyn/csc.dll')
dotnet = pathlib.Path('C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data/NetCoreRuntime/dotnet.exe')
result = subprocess.run([str(dotnet), str(compiler), '@' + str(rsp)], cwd=root, capture_output=True, text=True, encoding='utf-8', errors='replace')
(out / 'compile.log').write_text(result.stdout + result.stderr, encoding='utf-8')
(out.parent / 'compile-result.json').write_text(json.dumps(dict(passed=result.returncode == 0,
    compiler=str(compiler), responseFile=str(source.relative_to(root)),
    diagnostics=(result.stdout + result.stderr).splitlines(),
    scope='Runtime source compilation only; not a player build or runtime test'), indent=2), encoding='utf-8')
print(result.stdout + result.stderr)
raise SystemExit(result.returncode)
