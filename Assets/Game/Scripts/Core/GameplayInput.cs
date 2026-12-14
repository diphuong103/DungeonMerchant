using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonMerchant.Core
{
    public static class GameplayInput
    {
        public static string InteractionLabel => "[" + GameInputService.Label("Gameplay/Interact") + "]";
        public static bool InteractionPressed
        {
            get
            {
                return GameInputService.Pressed("Interact");
            }
        }
    }
}
