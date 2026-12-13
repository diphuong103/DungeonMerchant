"""Synchronize authored seasonal items and accessory recipes to the source workbook.
Run: uv run --with openpyxl --python 3.12 Tools/sync_seasonal_economy.py
"""
import copy
import json
import pathlib
import shutil
import openpyxl

root = pathlib.Path(__file__).resolve().parents[1]
resources = root / "Assets/Game/Resources"
materials = json.loads((resources / "SeasonalMaterials.json").read_text(encoding="utf-8"))["materials"]
recipes = json.loads((resources / "CraftingRecipes.json").read_text(encoding="utf-8"))["recipes"]
source = root / "Assets/Game/Data/Items/Dungeon_Merchant_Items_Complete.xlsx"
backup = root / "Artifacts/TaskCompletion/items-source-before-seasonal.xlsx"
if not backup.exists():
    shutil.copy2(source, backup)
book = openpyxl.load_workbook(source)
sheet = book["Items"]
names = {str(sheet.cell(r, 1).value): sheet.cell(r, 2).value for r in range(2, sheet.max_row + 1)}
for item in materials:
    row = next((r for r in range(2, sheet.max_row + 1) if sheet.cell(r, 1).value == item["id"]), sheet.max_row + 1)
    values = [item["id"], item["name"], "Nguyên liệu", "Bốn mùa", 1, 30, item["sellPrice"], "Không", "Có",
              "Quái miền " + item["region"], "D00", "-", "Trao đổi vật tư / phụ kiện", "Icon tạm dùng " + item["iconSource"],
              "Material", "Uncommon", 1.25, item["buyPrice"], item["sellPrice"], 1, 0, 1, 0, "", item["description"]]
    for col, value in enumerate(values, 1):
        cell = sheet.cell(row, col, value)
        cell._style = copy.copy(sheet.cell(2, col)._style)
    names[item["id"]] = item["name"]

recipe_sheet = book["Recipes"]
ingredient_sheet = book["RecipeIngredients"]
for recipe in recipes:
    if recipe["outputItemId"] not in {"I136", "I137", "I138", "I139", "I140", "I141"}:
        continue
    row = next((r for r in range(2, recipe_sheet.max_row + 1) if recipe_sheet.cell(r, 2).value == recipe["outputItemId"]), recipe_sheet.max_row + 1)
    recipe_id = recipe_sheet.cell(row, 1).value or "RS" + recipe["outputItemId"][1:]
    values = [recipe_id, recipe["outputItemId"], names[recipe["outputItemId"]], 1, "Bia Lò Rèn", recipe["goldCost"], "", "",
              "Cấp nhân vật", recipe["requiredLevel"], "", "", "", "", "", "Phụ kiện", "Nguồn runtime: CraftingRecipes.json",
              names[recipe["outputItemId"]], recipe["requiredLevel"], 0, "Blacksmith", 0]
    for col, value in enumerate(values, 1):
        recipe_sheet.cell(row, col, value)._style = copy.copy(recipe_sheet.cell(2, col)._style)
    # Reuse existing rows for this recipe; avoid shifting other formulas and row references.
    ingredient_rows = [r for r in range(2, ingredient_sheet.max_row + 1) if ingredient_sheet.cell(r, 1).value == recipe_id]
    for index, ing in enumerate(recipe["ingredients"]):
        r = ingredient_rows[index] if index < len(ingredient_rows) else ingredient_sheet.max_row + 1
        for col, value in enumerate([recipe_id, ing["itemId"], names[ing["itemId"]], ing["quantity"], "", "", "Phụ kiện"], 1):
            ingredient_sheet.cell(r, col, value)._style = copy.copy(ingredient_sheet.cell(2, col)._style)
    for r in ingredient_rows[len(recipe["ingredients"]):]:
        for col in range(1, ingredient_sheet.max_column + 1):
            ingredient_sheet.cell(r, col).value = None
for sheet in (book["Items"], recipe_sheet, ingredient_sheet):
    for table in sheet.tables.values():
        table.ref = f"A1:{openpyxl.utils.get_column_letter(sheet.max_column)}{sheet.max_row}"
    if sheet.auto_filter.ref:
        sheet.auto_filter.ref = f"A1:{openpyxl.utils.get_column_letter(sheet.max_column)}{sheet.max_row}"
book.save(source)
check = openpyxl.load_workbook(source, read_only=True)
ids = [r[0] for r in check["Items"].iter_rows(min_row=2, values_only=True) if r[0]]
assert len(ids) == len(set(ids)), "Duplicate source item IDs"
assert all(item["id"] in ids for item in materials)
print("Synced 8 seasonal items and 6 accessory recipes; original workbook backed up.")
