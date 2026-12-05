using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    // Local lights keep combat tells readable through the existing multiplicative darkness mask.
    public sealed class CryptReadability : MonoBehaviour
    {
        private static readonly HashSet<CryptReadability> active = new HashSet<CryptReadability>();
        public static IEnumerable<CryptReadability> Active => active;
        public float Radius = 1.2f;
        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();
    }
}
