using UnityEngine;

namespace DungeonMerchant.Enemies
{
    // [TÌM] trạng thái quái
    // [TIM] trang thai quai
    // [BC-AI] Các trạng thái của máy trạng thái hữu hạn (FSM) cho quái.
    public enum EnemyMotionState { Idle, Patrol, Chase, Attack, Hurt, Special, Dead }
    public enum EnemyAttackType { Melee, Projectile }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class EnemySpriteAnimator : MonoBehaviour
    {
        [Header("Directional frames (side faces right; left is flipped)")]
        [SerializeField] private Sprite[] idleDown, idleUp, idleSide;
        [SerializeField] private Sprite[] walkDown, walkUp, walkSide;
        [SerializeField] private Sprite[] attackDown, attackUp, attackSide;
        [SerializeField] private Sprite[] hurtDown, hurtUp, hurtSide;
        [SerializeField] private Sprite[] specialDown, specialUp, specialSide;
        [SerializeField] private Sprite[] deathDown, deathUp, deathSide;
        [Header("Optional left-facing frames (otherwise mirror Side)")]
        [SerializeField] private Sprite[] idleLeft, walkLeft, attackLeft, hurtLeft, specialLeft, deathLeft;
        [SerializeField] private float idleFps = 6f, walkFps = 10f, attackFps = 12f, hurtFps = 10f, specialFps = 10f, deathFps = 8f;
        private SpriteRenderer spriteRenderer;
        private EnemyMotionState state;
        private Vector2 facing = Vector2.down;
        private float elapsed;
        private bool loop;
        private float fpsOverride;
        private Sprite[] frames;
        private int lastFrame = -1;
        public int FrameIndex { get; private set; }
        public EnemyMotionState State => state;
        public Vector2 Facing => facing;
        public int FrameCount => frames == null ? 0 : frames.Length;
        public float NormalizedTime => frames == null || frames.Length <= 1 ? 1f : FrameIndex / (float)(frames.Length - 1);

        // Mô tả: Lấy SpriteRenderer để đổi hình.
        private void Awake() { spriteRenderer = GetComponent<SpriteRenderer>(); }
        // [TÌM] animation quái
        // [TIM] animation quai
        // [BC-ANIMATION][BC-AI] Phát animation của quái theo trạng thái FSM hiện tại.
        // Mô tả: Chuyển hình động của quái sang trạng thái mới (Idle, Chase, Attack, Hurt, Special, Dead) theo hướng nhìn.
        //   shouldLoop: có lặp lại không; duration > 0: ép cả chuỗi hình chạy đúng trong khoảng thời gian đó (khớp với đòn đánh).
        //   Bỏ qua nếu yêu cầu giống hệt trạng thái hiện tại để hình động không bị chạy lại từ đầu.
        /// <param name="duration">Optional: stretch a one-shot clip so its last frame lands after this many seconds.</param>
        public void Play(EnemyMotionState next, Vector2 direction, bool shouldLoop, float duration = 0f)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (frames != null && next == state && direction == facing && shouldLoop == loop && duration <= 0f) return;
            state = next;
            if (direction.sqrMagnitude > 0.001f) facing = direction;
            loop = shouldLoop;
            elapsed = 0f;
            FrameIndex = 0;
            lastFrame = -1;
            frames = SelectFrames(state, facing);
            fpsOverride = duration > 0f && frames != null && frames.Length > 1 ? (frames.Length - 1) / duration : 0f;
            ApplyFacing();
            ApplyFrame();
        }
        // Mô tả: Đổi hướng nhìn mà không chạy lại hình động: chọn bộ hình theo hướng mới, giữ nguyên frame đang chiếu.
        public void SetFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.001f) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            facing = direction;
            ApplyFacing();
            frames = SelectFrames(state, facing);
            FrameIndex = frames != null && frames.Length > 0 ? Mathf.Min(FrameIndex, frames.Length - 1) : 0;
            lastFrame = -1;
            ApplyFrame();
        }
        // Mô tả: Mỗi frame: tăng thời gian theo tốc độ khung hình của trạng thái (idle 6, đi 10, đánh 12...), tính frame hiện tại (lặp hoặc dừng ở frame cuối) rồi vẽ.
        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            float fps = state == EnemyMotionState.Idle ? idleFps : state == EnemyMotionState.Patrol || state == EnemyMotionState.Chase ? walkFps : state == EnemyMotionState.Attack ? attackFps : state == EnemyMotionState.Hurt ? hurtFps : state == EnemyMotionState.Special ? specialFps : deathFps;
            if (fpsOverride > 0f) fps = fpsOverride;
            elapsed += Time.deltaTime * fps;
            int next = Mathf.FloorToInt(elapsed);
            FrameIndex = loop ? next % frames.Length : Mathf.Min(next, frames.Length - 1);
            ApplyFrame();
        }
        // Mô tả: Gán sprite của frame hiện tại cho SpriteRenderer (chỉ khi frame thay đổi).
        private void ApplyFrame()
        {
            if (frames == null || frames.Length == 0 || lastFrame == FrameIndex) return;
            lastFrame = FrameIndex;
            if (frames[FrameIndex] != null) spriteRenderer.sprite = frames[FrameIndex];
        }
        // Mô tả: Chọn mảng hình theo trạng thái và hướng: ưu tiên hình hướng trái riêng nếu có,
        //   hướng ngang dùng hình 'Side', còn lại chọn hình hướng lên hoặc xuống.
        private Sprite[] SelectFrames(EnemyMotionState s, Vector2 d)
        {
            bool horizontal = Mathf.Abs(d.x) > Mathf.Abs(d.y);
            if (horizontal && d.x < 0f)
            {
                var left = LeftFrames(s);
                if (left != null && left.Length > 0) return left;
            }
            if (horizontal) return s == EnemyMotionState.Idle ? idleSide : s == EnemyMotionState.Patrol || s == EnemyMotionState.Chase ? walkSide : s == EnemyMotionState.Attack ? attackSide : s == EnemyMotionState.Hurt ? hurtSide : s == EnemyMotionState.Special ? specialSide : deathSide;
            bool up = d.y > 0f;
            if (s == EnemyMotionState.Idle) return up ? idleUp : idleDown;
            if (s == EnemyMotionState.Patrol || s == EnemyMotionState.Chase) return up ? walkUp : walkDown;
            if (s == EnemyMotionState.Attack) return up ? attackUp : attackDown;
            if (s == EnemyMotionState.Hurt) return up ? hurtUp : hurtDown;
            if (s == EnemyMotionState.Special) return up ? specialUp : specialDown;
            return up ? deathUp : deathDown;
        }

        // Mô tả: Trả về bộ hình hướng trái của trạng thái (có thể rỗng nếu quái chỉ có hình 'Side' và dùng lật ảnh).
        private Sprite[] LeftFrames(EnemyMotionState s)
        {
            return s == EnemyMotionState.Idle ? idleLeft : s == EnemyMotionState.Patrol || s == EnemyMotionState.Chase ? walkLeft
                : s == EnemyMotionState.Attack ? attackLeft : s == EnemyMotionState.Hurt ? hurtLeft
                : s == EnemyMotionState.Special ? specialLeft : deathLeft;
        }

        // Mô tả: Lật ảnh ngang (flipX) khi quái nhìn sang trái mà không có bộ hình hướng trái riêng.
        private void ApplyFacing()
        {
            var left = LeftFrames(state);
            spriteRenderer.flipX = Mathf.Abs(facing.x) > Mathf.Abs(facing.y) && facing.x < 0f
                && (left == null || left.Length == 0);
        }
    }
}
