using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonMerchant.Levels
{
    [DisallowMultipleComponent]
    public sealed class Level02ForestHUD : MonoBehaviour
    {
        [SerializeField] private SwampRuinsController level;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text runeText;
        [SerializeField] private TMP_Text interactionText;
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private TMP_Text bossTitle;
        [SerializeField] private Image bossFill;

        private void Update()
        {
            if (level == null) level = FindFirstObjectByType<SwampRuinsController>();
            if (level == null) return;

            if (objectiveText != null) objectiveText.text = level.CurrentObjective;
            if (runeText != null) runeText.text = $"ẤN RỪNG     {Mathf.Clamp(level.ActivatedRunes, 0, 3)} / 3";
            if (interactionText != null)
            {
                interactionText.text = level.InteractionPrompt;
                interactionText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(level.InteractionPrompt));
            }

            bool showBoss = level.BossHudVisible;
            if (bossPanel != null) bossPanel.SetActive(showBoss);
            if (showBoss)
            {
                if (bossTitle != null)
                    bossTitle.text = string.IsNullOrEmpty(level.BossPhaseLabel) ? "MẪU THÂN RỪNG NGẬP" : "MẪU THÂN RỪNG NGẬP   •   " + level.BossPhaseLabel;
                if (bossFill != null) bossFill.fillAmount = level.BossHealthRatio;
            }
        }
    }
}
