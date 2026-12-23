using System.Collections.Generic;
using UnityEngine;

namespace DungeonMerchant.Core
{
    // [TÌM] object pool
    // [TIM] object pool
    // [BC-POOL] Object Pooling: tái sử dụng hiệu ứng/đạn đã tắt thay vì Instantiate/Destroy liên tục -> giảm rác bộ nhớ (GC), game mượt hơn.
    /// <summary>
    /// Reuses short-lived prefab instances (hit sparks, telegraphs, enemy projectiles) instead of
    /// Instantiate/Destroy. Instances stay in the scene that spawned them, so a scene unload destroys
    /// them; destroyed entries are skipped when popped. Release objects with <see cref="Release"/>.
    /// </summary>
    public static class PrefabPool
    {
        private const int MaxIdlePerPrefab = 48;
        private static readonly Dictionary<int, Stack<PooledObject>> idle = new Dictionary<int, Stack<PooledObject>>();

        // Mô tả: Unity tự gọi khi bắt đầu chạy game: xóa các pool của lần chạy trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => idle.Clear();

        // Mô tả: Phiên bản generic: lấy (hoặc tạo) một bản sao của prefab rồi trả về component kiểu T trên nó.
        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            if (prefab == null) return null;
            GameObject instance = Spawn(prefab.gameObject, position, rotation);
            return instance.GetComponent<T>();
        }

        // Mô tả: Lấy một đối tượng từ pool: nếu còn bản sao đang nghỉ thì đặt lại vị trí, góc xoay, scale rồi bật lên;
        //   nếu hết thì Instantiate bản mới và gắn PooledObject để biết nó thuộc pool của prefab nào.
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            int key = prefab.GetInstanceID();
            if (idle.TryGetValue(key, out Stack<PooledObject> stack))
            {
                while (stack.Count > 0)
                {
                    PooledObject pooled = stack.Pop();
                    if (pooled == null) continue; // destroyed with its scene
                    Transform t = pooled.transform;
                    t.SetPositionAndRotation(position, rotation);
                    t.localScale = prefab.transform.localScale;
                    pooled.IsIdle = false;
                    pooled.gameObject.SetActive(true);
                    return pooled.gameObject;
                }
            }

            GameObject created = Object.Instantiate(prefab, position, rotation);
            PooledObject marker = created.GetComponent<PooledObject>();
            if (marker == null) marker = created.AddComponent<PooledObject>();
            marker.PrefabKey = key;
            marker.IsIdle = false;
            return created;
        }

        // Mô tả: Trả đối tượng về pool thay vì Destroy: tắt đối tượng và đẩy vào ngăn xếp nghỉ.
        //   Đối tượng không thuộc pool thì Destroy; mỗi prefab giữ tối đa 48 bản nghỉ, dư thì Destroy; trả 2 lần liên tiếp bị bỏ qua.
        /// <summary>Returns a pooled instance; anything that did not come from the pool is destroyed.</summary>
        public static void Release(GameObject instance)
        {
            if (instance == null) return;
            PooledObject pooled = instance.GetComponent<PooledObject>();
            if (pooled == null || pooled.PrefabKey == 0) { Object.Destroy(instance); return; }
            if (pooled.IsIdle) return; // already released this frame (e.g. two trigger contacts)

            if (!idle.TryGetValue(pooled.PrefabKey, out Stack<PooledObject> stack))
            {
                stack = new Stack<PooledObject>();
                idle[pooled.PrefabKey] = stack;
            }
            if (stack.Count >= MaxIdlePerPrefab) { Object.Destroy(instance); return; }
            pooled.IsIdle = true;
            instance.SetActive(false);
            stack.Push(pooled);
        }

        // Mô tả: Đếm số bản sao đang nghỉ trong pool của một prefab (dùng cho kiểm thử).
        /// <summary>Idle instances currently held for a prefab (for validation).</summary>
        public static int IdleCount(GameObject prefab)
        {
            if (prefab == null || !idle.TryGetValue(prefab.GetInstanceID(), out Stack<PooledObject> stack)) return 0;
            int count = 0;
            foreach (PooledObject pooled in stack) if (pooled != null) count++;
            return count;
        }
    }
}
