using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Unified visual overlay helper for item icon slots across Inventory, Equipment, Forge, and Trade UIs.
/// Displays: rarity accent, equipped/owned badge (top-left), enhancement +N badge (top-right),
/// broken tint overlay, and durability bar (bottom).
/// </summary>
public static class ItemSlotBadgeHelper
{
    public static Color GetRarityColor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common: return new Color(0.72f, 0.76f, 0.82f);
            case ItemRarity.Uncommon: return new Color(0.36f, 0.88f, 0.49f);
            case ItemRarity.Rare: return new Color(0.32f, 0.68f, 1f);
            case ItemRarity.Epic: return new Color(0.76f, 0.44f, 1f);
            case ItemRarity.Legendary: return new Color(1f, 0.70f, 0.25f);
            case ItemRarity.Mythic: return new Color(1f, 0.36f, 0.48f);
            default: return Color.white;
        }
    }

    public static string GetRarityHex(ItemRarity rarity)
    {
        return "#" + ColorUtility.ToHtmlStringRGB(GetRarityColor(rarity));
    }

    public static string GetRarityLabel(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Common: return "Thường";
            case ItemRarity.Uncommon: return "Khá";
            case ItemRarity.Rare: return "Hiếm";
            case ItemRarity.Epic: return "Sử thi";
            case ItemRarity.Legendary: return "Huyền thoại";
            case ItemRarity.Mythic: return "Thần thoại";
            default: return rarity.ToString();
        }
    }

    public static void Apply(
        Transform slot,
        ItemData item,
        PlayerEquipment equipment = null,
        bool showEquippedBadge = true,
        bool showOwnedCheck = false,
        int ownedCount = 0,
        TMP_FontAsset font = null,
        bool isCatalogPreview = false)
    {
        if (slot == null) return;

        bool hasItem = item != null;
        int enhanceLevel = !isCatalogPreview && hasItem && item.IsEquipment && equipment != null
            ? equipment.GetEnhancementLevel(item) : 0;
        bool isEquipped = !isCatalogPreview && hasItem && showEquippedBadge && equipment != null && equipment.IsEquipped(item);
        bool hasDurability = hasItem && item.Durability > 0 && (isCatalogPreview || equipment != null);
        int maxDur = hasDurability ? (isCatalogPreview ? item.Durability : equipment.GetMaxDurability(item)) : 0;
        int curDur = hasDurability ? (isCatalogPreview ? maxDur : equipment.GetDurability(item)) : 0;
        bool isBroken = hasDurability && curDur <= 0;

        // 0. Hover tooltip with item name (+ enhancement level) across Inventory, Equipment, Trade & Forge
        if (hasItem)
        {
            string tipTitle = enhanceLevel > 0 ? $"{item.ItemName} +{enhanceLevel}" : item.ItemName;
            string tipSub = isBroken ? "Đã hỏng (0 độ bền)" : null;
            DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, tipTitle, tipSub);
        }
        else
        {
            DungeonMerchant.UI.UIHoverTooltipTrigger.Set(slot, null);
        }

        // 1. Subtle rarity accent strip along the top edge
        Image rarityStrip = GetOrCreateImage(slot, "Runtime Rarity Accent",
            new Vector2(0.08f, 1f), new Vector2(0.92f, 1f), new Vector2(0f, -3f), new Vector2(0f, 0f));
        rarityStrip.enabled = hasItem;
        if (hasItem)
        {
            Color c = GetRarityColor(item.Rarity);
            rarityStrip.color = new Color(c.r, c.g, c.b, 0.85f);
        }

        // 2. Broken red tint overlay (when item durability == 0)
        Image brokenOverlay = GetOrCreateImage(slot, "Runtime Broken Overlay",
            Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
        brokenOverlay.enabled = isBroken;
        if (isBroken)
            brokenOverlay.color = new Color(0.85f, 0.12f, 0.12f, 0.34f);

        // 3. Top-Left badge: B (Broken) > E (Equipped) > O (Owned in Shop/Forge)
        bool showTopLeft = hasItem && (isBroken || isEquipped || (showOwnedCheck && ownedCount > 0));
        TMP_Text topLeft = GetOrCreateBadgeText(slot, "Runtime Owner Badge",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(18f, 15f),
            TextAlignmentOptions.Center, font);
        topLeft.transform.parent.gameObject.SetActive(showTopLeft);
        if (showTopLeft)
        {
            if (isBroken)
            {
                topLeft.text = "B";
                topLeft.fontSize = 11f;
                topLeft.color = new Color(1f, 0.36f, 0.36f);
            }
            else if (isEquipped)
            {
                topLeft.text = "E";
                topLeft.fontSize = 11f;
                topLeft.color = new Color(1f, 0.85f, 0.35f);
            }
            else
            {
                topLeft.text = "O";
                topLeft.fontSize = 11f;
                topLeft.color = new Color(0.45f, 0.95f, 0.56f);
            }
        }

        // 4. Top-Right badge: +1 .. +5 enhancement level
        bool showEnhance = hasItem && enhanceLevel > 0;
        TMP_Text topRight = GetOrCreateBadgeText(slot, "Runtime Enhance Badge",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-13f, -10f), new Vector2(26f, 16f),
            TextAlignmentOptions.Center, font);
        topRight.transform.parent.gameObject.SetActive(showEnhance);
        if (showEnhance)
        {
            topRight.text = "+" + enhanceLevel;
            topRight.color = enhanceLevel >= 4 ? new Color(1f, 0.62f, 0.24f) : new Color(1f, 0.84f, 0.38f);
        }

        // 5. Bottom Durability Bar (only for items with Durability > 0)
        Transform barRoot = slot.Find("Runtime Durability Bar");
        if (!hasDurability)
        {
            if (barRoot != null) barRoot.gameObject.SetActive(false);
        }
        else
        {
            if (barRoot == null)
            {
                GameObject trackGo = new GameObject("Runtime Durability Bar", typeof(RectTransform), typeof(Image));
                RectTransform trackRt = (RectTransform)trackGo.transform;
                trackRt.SetParent(slot, false);
                trackRt.anchorMin = new Vector2(0.08f, 0f);
                trackRt.anchorMax = new Vector2(0.92f, 0f);
                trackRt.offsetMin = new Vector2(0f, 3f);
                trackRt.offsetMax = new Vector2(0f, 7f);
                Image trackImg = trackGo.GetComponent<Image>();
                trackImg.color = new Color(0.05f, 0.06f, 0.09f, 0.90f);
                trackImg.raycastTarget = false;

                GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                RectTransform fillRt = (RectTransform)fillGo.transform;
                fillRt.SetParent(trackRt, false);
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = Vector2.one;
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
                Image fillImg = fillGo.GetComponent<Image>();
                fillImg.raycastTarget = false;

                barRoot = trackRt;
            }
            barRoot.gameObject.SetActive(true);
            Transform fill = barRoot.Find("Fill");
            if (fill is RectTransform fillRect)
            {
                float ratio = maxDur > 0 ? Mathf.Clamp01((float)curDur / maxDur) : 0f;
                fillRect.anchorMax = new Vector2(ratio, 1f);
                Image fillImg = fill.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.color = ratio > 0.5f ? new Color(0.36f, 0.88f, 0.49f)
                        : (ratio > 0.2f ? new Color(1f, 0.80f, 0.32f) : new Color(1f, 0.34f, 0.34f));
                }
            }
        }
    }

    private static Image GetOrCreateImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<Image>();

        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text GetOrCreateBadgeText(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        TextAlignmentOptions align,
        TMP_FontAsset font)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.Find("Text").GetComponent<TMP_Text>();

        GameObject bg = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform bgRt = (RectTransform)bg.transform;
        bgRt.SetParent(parent, false);
        bgRt.anchorMin = anchorMin;
        bgRt.anchorMax = anchorMax;
        bgRt.anchoredPosition = anchoredPos;
        bgRt.sizeDelta = sizeDelta;
        Image bgImg = bg.GetComponent<Image>();
        bgImg.color = new Color(0.06f, 0.08f, 0.12f, 0.86f);
        bgImg.raycastTarget = false;

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform textRt = (RectTransform)textGo.transform;
        textRt.SetParent(bgRt, false);
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
        TMP_Text tmp = textGo.GetComponent<TMP_Text>();
        if (font != null) tmp.font = font;
        tmp.fontSize = 11;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
