"""Remove trailing whitespace only on YAML lines added by the current diff."""
import pathlib
import re
import subprocess

root = pathlib.Path(__file__).resolve().parents[2]
for name in ('Assets/Game/Scenes/Gameplay/Gameplay.unity',
             'Assets/Game/Scenes/Gameplay/Level01_Crypt.unity',
             'Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset'):
    patch = subprocess.run(['git', 'diff', '--unified=0', '--', name], cwd=root, capture_output=True,
                           encoding='utf-8', errors='replace', check=True).stdout
    added, line_number = set(), 0
    for line in patch.splitlines():
        match = re.match(r'@@ -\d+(?:,\d+)? \+(\d+)', line)
        if match:
            line_number = int(match[1])
        elif line.startswith('+') and not line.startswith('+++'):
            added.add(line_number)
            line_number += 1
        elif line.startswith(' '):
            line_number += 1
    path = root / name
    with path.open(encoding='utf-8', newline='') as handle:
        lines = handle.readlines()
    changed = 0
    for index in added:
        old = lines[index - 1]
        end = '\r\n' if old.endswith('\r\n') else '\n' if old.endswith('\n') else ''
        lines[index - 1] = old.rstrip('\r\n').rstrip(' \t') + end
        changed += old != lines[index - 1]
    if changed:
        with path.open('w', encoding='utf-8', newline='') as handle:
            handle.writelines(lines)
    print(f'{name}: {changed} added lines cleaned')
