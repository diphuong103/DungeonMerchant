using Cainos.PixelArtTopDown_Basic;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // Hub panels keep processing UI input while the dungeon simulation is paused.
    [DefaultExecutionOrder(-50)]
    public sealed class CryptMenuPause : MonoBehaviour
    {
        private bool ownsPause;
        private float previousScale;
        private void Update()
        {
            if (DungeonMerchant.Core.WorldInputGate.Blocked)
            {
                if (!ownsPause && Time.timeScale > 0f)
                { previousScale = Time.timeScale; ownsPause = true; Time.timeScale = 0f; }
            }
            else if (ownsPause)
            {
                ownsPause = false;
                if (CryptLevelController.Instance != null && !CryptLevelController.Instance.Failed)
                    Time.timeScale = previousScale;
            }
        }
        private void OnDestroy() { if (ownsPause) Time.timeScale = previousScale; }
    }
}
