"""Compare serialized pre-existing layout/collision data against the saved baseline."""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BASE = Path(__file__).resolve().parent / "Baseline"
SCENE = Path("Assets/Game/Scenes/Gameplay/Gameplay.unity")

def docs(path):
    text = path.read_text(encoding="utf-8-sig")
    return {int(m[1]): (int(m[0]), m[2]) for m in re.findall(
        r"^--- !u!(\d+) &(\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)", text, re.M | re.S)}

before, after = docs(BASE / SCENE), docs(ROOT / SCENE)
colliders = {58, 60, 61, 64, 66, 68, 70, 197, 198, 199, 200, 201, 202, 203, 256, 146, 154}
out = {"missingOriginalDocuments": [], "changedColliderDocuments": [],
       "changedTransforms": [], "changedTilemapDocuments": [], "changedPrefabLayout": [],
       "colliderDocumentsChecked": 0, "transformsChecked": 0, "tilemapsChecked": 0,
       "prefabInstancesChecked": 0, "changedOriginalActiveStates": [],
       "changedRendererSorting": [], "rendererSortingDocumentsChecked": 0}
for file_id, (kind, body) in before.items():
    if file_id not in after:
        out["missingOriginalDocuments"].append(file_id)
        continue
    new_body = after[file_id][1]
    if kind == 1:
        if re.findall(r"^  m_IsActive:.*$", body, re.M) != re.findall(r"^  m_IsActive:.*$", new_body, re.M):
            out["changedOriginalActiveStates"].append(file_id)
    sorting = re.findall(r"^  m_(?:SortingLayerID|SortingLayer|SortingOrder):.*$", body, re.M)
    if sorting:
        out["rendererSortingDocumentsChecked"] += 1
        if sorting != re.findall(r"^  m_(?:SortingLayerID|SortingLayer|SortingOrder):.*$", new_body, re.M):
            out["changedRendererSorting"].append(file_id)
    if kind in colliders:
        out["colliderDocumentsChecked"] += 1
        if body != new_body:
            out["changedColliderDocuments"].append(file_id)
    if kind == 4:
        out["transformsChecked"] += 1
        fields = r"^  m_(?:LocalRotation|LocalPosition|LocalScale|Father):.*$"
        if re.findall(fields, body, re.M) != re.findall(fields, new_body, re.M):
            out["changedTransforms"].append(file_id)
    if kind == 1839735485:
        out["tilemapsChecked"] += 1
        if body != new_body:
            out["changedTilemapDocuments"].append(file_id)
    if kind == 1001:
        out["prefabInstancesChecked"] += 1
        fields = r"  m_TransformParent:.*|    - target:[^\n]*\n      propertyPath: m_(?:LocalPosition|LocalRotation|LocalScale)[^\n]*\n      value:[^\n]*\n      objectReference:[^\n]*"
        if re.findall(fields, body) != re.findall(fields, new_body):
            out["changedPrefabLayout"].append(file_id)

crypt = Path("Assets/Game/Scenes/Gameplay/Level01_Crypt.unity")
digest = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
out["cryptSceneIdenticalToBaseline"] = digest(BASE / crypt) == digest(ROOT / crypt)
save_dir = Path.home() / "AppData/LocalLow/DefaultCompany/DungeonMerchant"
snapshot = Path(__file__).resolve().parent / "SaveSnapshot"
out["playerSavesUnchanged"] = all(digest(p) == digest(save_dir / p.name) for p in snapshot.glob("*.json"))
out["saveFilesChecked"] = [p.name for p in snapshot.glob("*.json")]
result = Path(__file__).resolve().parent / "layout-validation.json"
result.write_text(json.dumps(out, indent=2), encoding="utf-8")
print(json.dumps(out, indent=2))
