"""Read-only source audit and proposed copy manifest; never copies/imports game assets."""
from pathlib import Path
import collections
import csv
import hashlib
import json
import re

PROJECT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
SOURCE = Path(r"C:/Users/Admin/Downloads/quai-pixel-sprites")
ART = "Assets/Game/Art/Environments/Level01_Crypt/Enemies"
ARCHIVE = "Artifacts/Level01IntegrationPlan/SourceArchive"
roster = json.loads((PROJECT / ART / "enemy_roster.json").read_text(encoding="utf-8"))
existing = {x["source"]: x for x in roster["assets"]}
inventory = json.loads((OUT / "source-inventory.json").read_text(encoding="utf-8"))
small = {
    "Chuot-Xuong_sheet.png": "Area01_Entrance/Regular/BoneRat/bone_rat_sheet.png",
    "Coc-Doc_sheet.png": "Area03_CursedChamber/Regular/PoisonToad/poison_toad_sheet.png",
    "Doi-Phap-Su_sheet.png": "Area02_AncientCorridor/Regular/BatMage/bat_mage_sheet.png",
    "Gioi-Nuot-Xac_sheet.png": "Area03_CursedChamber/Regular/CorpseMaggot/corpse_maggot_sheet.png",
    "Nhan-Ma_spritesheet.png": "Area04_AncientSanctum/Regular/EvilEye/evil_eye_sheet.png",
    "Nhen-Chua-Mau_spritesheet.png": "Area03_CursedChamber/Regular/BloodSpider/blood_spider_sheet.png",
}
minis = {
    "dao_phu_xieng_xich": "Area01_Entrance/Miniboss/ChainExecutioner/chain_executioner",
    "da_nu_vu": "Area02_AncientCorridor/Miniboss/NightWitch/night_witch",
    "xa_nu_doc": "Area03_CursedChamber/Miniboss/VenomSerpentPriestess/venom_serpent_priestess",
    "ma_vuong_bon_tay": "Area04_AncientSanctum/Miniboss/FourArmedDemon/four_armed_demon",
}
monsters = {
    "e1": ("crypt_acolyte", "Area01_Entrance/Regular/CryptAcolyte", True),
    "e2": ("restless_spirit", "Area01_Entrance/Regular/RestlessSpirit", True),
    "m1": ("brute_hammer", "_Reference/LegacyConcepts/BruteHammer", False),
    "m1_v1": ("greatsword_knight", "_Reference/LegacyConcepts/GreatswordKnight", False),
    "m2": ("lantern_reaper", "_Reference/LegacyConcepts/LanternReaper", False),
    "m2_v4": ("spear_priest", "_Reference/LegacyConcepts/SpearPriest", False),
}

rows = []
for entry in inventory:
    source = entry["source"]
    p = Path(source)
    status, usage = "archive_reference", "reference_only"
    target = f"{ARCHIVE}/Misc/{p.name.replace('-', '_')}"
    note = "Planned copy only; source is preserved."
    if p.name.startswith("boss_cuoi_Chua_Te_Gai_Sat"):
        target = ""
        status, usage = "excluded_by_user", "not_used"
        note = "Removed from Level 1 by user decision; original remains in Downloads. No destination."
    elif source in existing:
        item = existing[source]
        target = f"{ART}/{item['destination']}"
        status = "reuse_existing"
        usage = "reference_only" if "reference" in item["role"] else "selected"
        if source == "e2_idle_down.png":
            note = "Visual is a hooded archer; keep existing ID, revise display name/behavior."
    elif source in small:
        target = f"{ART}/{small[source]}"
        status, usage = "copy_new", "selected"
    elif source.startswith("files_miniboss/"):
        stem = p.stem.removesuffix("_sheet")
        if stem in minis:
            target = f"{ART}/{minis[stem]}_sheet{p.suffix}"
            status, usage = "copy_new", "selected"
        elif p.name == "fx_projectiles.png":
            target = f"{ART}/_Shared/miniboss_projectiles_sheet.png"
            status, usage = "copy_new", "selected"
        else:
            name = "miniboss_attack_special_overview.png" if p.suffix == ".png" else "miniboss_source_readme.txt"
            target = f"{ARCHIVE}/Miniboss/{name}"
    elif source.startswith("MonsterSprites/MonsterSprites/"):
        parts = p.parts
        if len(parts) == 3:
            target = f"{ART}/_Metadata/monster_sprites_meta.json" if p.suffix == ".json" else f"{ARCHIVE}/MonsterVariants/monster_sprites_readme.txt"
            if p.suffix == ".json":
                status, usage = "copy_new", "metadata"
        else:
            old = parts[2]
            new, folder, selected = monsters[old]
            suffix = p.stem[len(old):].removeprefix("_")
            if "animations" in parts:
                target = f"{ARCHIVE}/MonsterVariants/{new}/{new}_{suffix}_sheet.png"
            elif "preview_gif" in parts:
                target = f"{ARCHIVE}/MonsterVariants/{new}/{new}_{suffix}_preview.gif"
            else:
                suffix = "sheet" if suffix == "master_sheet" else suffix
                target = f"{ART}/{folder}/{new}_{suffix}{p.suffix}"
                status = "copy_new" if selected else "copy_reserve"
                usage = "selected" if selected else "reserve_not_spawned"
            if old == "e2":
                note = "Hooded archer, not an unarmed ghost; retain restless_spirit ID for compatibility."
    elif source.startswith("boss/") or source.startswith("279f61894cfdce03a334-character-animations/"):
        family = "SetB" if source.startswith("boss/") else "SetA"
        stem = p.stem.replace("-", "_")
        if stem.endswith("_sheet") or p.suffix == ".json":
            stem = stem.removesuffix("_sheet") + "_sheet"
        if p.stem.endswith("-sheet") or p.suffix == ".json":
            target = f"{ART}/Area05_FinalBoss/Boss/AbyssOverlord/{family}/abyss_overlord_{stem}{p.suffix}"
            status, usage = "copy_new", "selected_boss_animation"
        else:
            target = f"{ARCHIVE}/AbyssOverlord/{family}/abyss_overlord_{stem}{p.suffix}"
        note = "Selected final boss abyss_overlord. Set B is the locomotion/melee/ranged/death baseline; Set A adds skills after pivot review."
    elif p.name == "preview.gif":
        target = f"{ARCHIVE}/Misc/small_monsters_overview_preview.gif"
    elif p.suffix == ".png" and re.fullmatch(r"[0-9a-f-]{36}", p.stem):
        num = ["0605cd82-2ff0-4995-9aae-a34180f6b593", "44c70dad-0e2e-4dc1-a4fc-2a200703b678", "57614e17-4f46-4912-a4fd-282b1124eb27", "caddcf82-5b84-4075-8716-4640af6e63cc"].index(p.stem) + 1
        target = f"{ARCHIVE}/AbyssOverlord/abyss_overlord_concept_{num:02}.png"
    elif p.name == "Boss pixel phép thuật và chém kiếm-1.png":
        target = f"{ARCHIVE}/AbyssOverlord/abyss_overlord_concept_01.png"
        status = "duplicate_skip"
        note = "Byte-identical to 0605cd82-2ff0-4995-9aae-a34180f6b593.png."
    elif p.name == "Lãnh chúa vực thẳm pixel.png":
        target = f"{ARCHIVE}/AbyssOverlord/abyss_overlord_portrait.png"
    if status == "reuse_existing":
        dest = PROJECT / target
        if not dest.exists() or hashlib.sha256(dest.read_bytes()).hexdigest() != entry["sha256"]:
            raise ValueError(f"Existing asset mismatch: {source}")
    rows.append({
        "source_relative": source,
        "normalized_name": Path(target).name if target else "",
        "destination_project_relative": target,
        "planned_action": status,
        "usage": usage,
        "width": entry.get("width", ""), "height": entry.get("height", ""),
        "image_frames": entry.get("frames", ""), "sha256": entry["sha256"], "note": note,
    })

with (OUT / "asset-mapping.csv").open("w", encoding="utf-8-sig", newline="") as handle:
    writer = csv.DictWriter(handle, fieldnames=rows[0].keys())
    writer.writeheader()
    writer.writerows(rows)
summary = {"source_files": len(rows), "actions": dict(collections.Counter(x["planned_action"] for x in rows)),
           "images": sum("width" in x for x in inventory), "decoded_image_frames": sum(x.get("decoded_frames", 0) for x in inventory),
           "source_unchanged": all(hashlib.sha256((SOURCE / x["source"]).read_bytes()).hexdigest() == x["sha256"] for x in inventory),
           "scope": "Final boss selection updated: Abyss Overlord portrait imported, Iron Thorn Overlord removed from game. Animation-sheet mappings remain planned; gameplay unchanged."}
(OUT / "audit-summary.json").write_text(json.dumps(summary, indent=2), encoding="utf-8")
print(json.dumps(summary))
