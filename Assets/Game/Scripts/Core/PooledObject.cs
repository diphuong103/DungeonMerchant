using UnityEngine;

namespace DungeonMerchant.Core
{
    /// <summary>Marks an instance created by <see cref="PrefabPool"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class PooledObject : MonoBehaviour
    {
        internal int PrefabKey;
        internal bool IsIdle;
        public bool IsPooled => PrefabKey != 0;
    }
}
