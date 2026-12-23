using System.Collections;
using DungeonMerchant.Player;
using UnityEngine;

namespace DungeonMerchant.Levels
{
    /// <summary>
    /// Uses PlayerSpawn as the Level 2 checkpoint. With the dungeon overlay, a fall offers "Chơi lại" (reload the level)
    /// or "Về trang chủ"; without it the player revives here and enemies keep their current state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Level2CheckpointRespawn : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float respawnDelay = 1.6f;
        [SerializeField] private Transform initialCheckpoint;

        private PlayerHealth playerHealth;
        private Rigidbody2D playerBody;
        private Coroutine respawnRoutine;
        private Vector3 activeCheckpoint;

        public Vector3 ActiveCheckpoint => activeCheckpoint;

        // Mô tả: Đặt checkpoint mới theo vị trí của một Transform (vd khi người chơi chạm cột checkpoint).
        public void SetCheckpoint(Transform checkpoint)
        {
            if (checkpoint != null) SetCheckpoint(checkpoint.position);
        }

        // Mô tả: Đặt checkpoint mới theo tọa độ (z luôn = 0 cho game 2D).
        public void SetCheckpoint(Vector3 position)
        {
            activeCheckpoint = new Vector3(position.x, position.y, 0f);
        }

        // Mô tả: Đầu màn 2: checkpoint ban đầu = điểm xuất phát; tìm Player, đăng ký sự kiện Died để hồi sinh.
        //   Nếu người chơi đang chết sẵn thì xếp lịch hồi sinh, ngược lại đặt người chơi tại điểm xuất phát.
        private void Start()
        {
            activeCheckpoint = initialCheckpoint != null ? initialCheckpoint.position : transform.position;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogError("Level 2 checkpoint could not find the Player.", this);
                return;
            }

            playerHealth = player.GetComponent<PlayerHealth>();
            playerBody = player.GetComponent<Rigidbody2D>();
            if (playerHealth == null)
            {
                Debug.LogError("Level 2 checkpoint requires PlayerHealth on the Player.", this);
                return;
            }

            playerHealth.Died += QueueRespawn;
            if (playerHealth.IsDead)
                QueueRespawn();
            else
            {
                player.transform.SetPositionAndRotation(activeCheckpoint, player.transform.rotation);
                if (playerBody != null) playerBody.position = activeCheckpoint;
            }
        }

        // Mô tả: Hủy đăng ký sự kiện Died khi đối tượng bị xóa.
        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Died -= QueueRespawn;
        }

        // Mô tả: Người chơi chết ở màn 2: bắt đầu coroutine hồi sinh (chỉ một coroutine tại một thời điểm).
        private void QueueRespawn()
        {
            if (respawnRoutine == null) respawnRoutine = StartCoroutine(RespawnAfterDelay());
        }

        // Mô tả: Chờ 1.6 giây (thời gian thực) rồi hiện bảng THUA kèm thống kê lượt chơi,
        //   cho chọn Chơi lại (RestartLevel) hoặc hồi sinh tại checkpoint (RespawnNow). Không có bảng UI thì hồi sinh luôn.
        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSecondsRealtime(respawnDelay);
            respawnRoutine = null;
            if (playerHealth == null || !playerHealth.IsDead) yield break;

            // With the dungeon overlay present the fall is announced, and the player chooses to replay the level or go home.
            var overlay = DungeonMerchant.UI.DungeonOverlayUI.Instance;
            if (overlay != null)
            {
                var results = Level2RunResults.Instance;
                string summary = results != null ? "\n\n" + results.RunSummary() : string.Empty;
                overlay.ShowGameOver("Bạn đã gục ngã trong hầm ngục." + summary, null, RestartLevel, RespawnNow);
                yield break;
            }
            RespawnNow();
        }

        // Mô tả: Chơi lại màn 2 từ đầu: hồi sinh người chơi, lưu game rồi tải lại scene hiện tại.
        //   Nếu lưu thất bại thì chỉ hồi sinh tại checkpoint (không đổi scene để tránh mất dữ liệu).
        /// <summary>Revives the player (so the save is not left dead), saves and reloads the level from the start.</summary>
        public void RestartLevel()
        {
            RespawnNow();
            if (!PlayerSaveAgent.SaveBeforeTransition())
            {
                Debug.LogWarning("Level 2 restart: the save failed, so the player was revived at the checkpoint instead.", this);
                return;
            }
            Time.timeScale = 1f;
            DungeonMerchant.Core.SceneLoader.Load(gameObject.scene.path);
        }

        // [TÌM] hồi sinh màn 2 | checkpoint màn 2 | người chơi chết màn 2
        // [TIM] hoi sinh man 2 | checkpoint man 2 | nguoi choi chet man 2
        // [BC-LEVEL] Hồi sinh người chơi tại checkpoint (Level 2).
        // Mô tả: Hồi sinh người chơi tại checkpoint: dừng chuyển động, dịch chuyển tới checkpoint, hồi máu (ReviveAtCheckpoint).
        /// <summary>Revives the player at the active checkpoint.</summary>
        public void RespawnNow()
        {
            if (playerHealth == null || !playerHealth.IsDead) return;
            Transform player = playerHealth.transform;
            if (playerBody != null) playerBody.linearVelocity = Vector2.zero;
            player.SetPositionAndRotation(activeCheckpoint, player.rotation);
            if (playerBody != null) playerBody.position = activeCheckpoint;
            playerHealth.ReviveAtCheckpoint();
        }
    }
}
