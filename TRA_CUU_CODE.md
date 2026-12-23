# Tra cứu nhanh code (Ctrl + Shift + F)

Mở thư mục project trong VS Code hoặc Visual Studio, bấm **Ctrl + Shift + F** rồi gõ một cụm từ trong cột đầu.
Mỗi chỗ trong code có 2 dòng comment: `// [TÌM] ...` (có dấu) và `// [TIM] ...` (không dấu), gõ có dấu hay không dấu đều ra.
Gõ `[TÌM]` để xem toàn bộ các vị trí đã đánh dấu.

Quy ước: **màn 1** = Hầm Mộ Vong Hồn (scene Level01_Crypt), **màn 2** = Tàn Tích Đầm Lầy (scene level2_v2), **sảnh / ngoài trời** = scene Gameplay.
Mẹo: gõ ngắn thì ra nhiều kết quả hơn, ví dụ `sát thương` hoặc `màn 1`.


## Người chơi

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| đọc input người chơi ; xử lý phím bấm | Player/TopDownCharacterController.cs | `private void Update()` |
| di chuyển nhân vật ; di chuyển người chơi | Player/TopDownCharacterController.cs | `private void FixedUpdate()` |
| tốc độ di chuyển ; tính vận tốc nhân vật | Player/TopDownCharacterController.cs | `private Vector2 GetLocomotionVelocity(float surfaceMultiplier)` |
| chạy nhanh người chơi | Player/TopDownCharacterController.cs | `private void UpdateSprintState(bool isMoving)` |
| lướt né người chơi | Player/TopDownCharacterController.cs | `private void BeginDodge()` |
| nhảy người chơi | Player/TopDownCharacterController.cs | `private void BeginJump()` |
| đánh thường người chơi ; người chơi tấn công | Player/TopDownCharacterController.cs | `private void BeginAttack()` |
| tính sát thương người chơi ; tính chí mạng | Player/TopDownCharacterController.cs | `private int ComputeAttackDamage()` |
| người chơi gây sát thương quái màn 1 / màn 2 / ngoài trời ; kiểm tra trúng đòn cận chiến | Player/TopDownCharacterController.cs | `private int ApplyAttackDamage(` |
| kỹ năng gây sát thương vùng | Player/TopDownCharacterController.cs | `public int DealAreaSkillDamageAt(Vector2 center, float radius, int damage, float` |
| animation người chơi ; hoạt ảnh nhân vật | Player/TopDownCharacterController.cs | `private void UpdateLocomotionSprite(bool isMoving, float speedMultiplier, float ` |
| rigidbody người chơi ; trọng lực bằng 0 | Player/TopDownCharacterController.cs | `body.gravityScale = 0f;` |
| giới hạn biên bản đồ | Player/TopDownCharacterController.cs | `private void ClampInsideMapBounds()` |
| lấy component người chơi ; getcomponent | Player/TopDownCharacterController.cs | `body = GetComponent<Rigidbody2D>();` |
| đổi vũ khí | Inventory/PlayerEquipment.cs | `public bool SwapWeapons()` |

## Túi đồ, trang bị, chế tạo, nhiệm vụ

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| trang bị nhân vật | Inventory/PlayerEquipment.cs | `public sealed class PlayerEquipment : MonoBehaviour` |
| độ bền vũ khí ; trừ độ bền | Inventory/PlayerEquipment.cs | `public bool ConsumeWeaponDurability(ItemData item, int amount = 1)` |
| mặc trang bị | Inventory/PlayerEquipment.cs | `public bool TryEquip(string itemId)` |

## Người chơi

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| người chơi nhận sát thương ; người chơi mất máu ; người chơi chết | Player/PlayerHealth.cs | `public void TakeDamage(int amount, Vector2 hitDirection, float knockback = 0f)` |
| tự thêm component người chơi | Player/PlayerHealth.cs | `if (GetComponent<PlayerConsumableUse>() == null) gameObject.AddComponent<PlayerC` |
| chỉ số nhân vật | Player/PlayerStats.cs | `public sealed class PlayerStats : MonoBehaviour` |
| lên cấp ; cộng kinh nghiệm | Player/PlayerStats.cs | `public bool AddExperience(int amount)` |
| cộng điểm tiềm năng | Player/PlayerStats.cs | `public bool TrySpendSkillPoint()` |
| trừ thể lực | Player/PlayerStats.cs | `public bool TrySpendStamina(float amount, float regenPauseSeconds = 0.45f)` |
| trừ mana | Player/PlayerStats.cs | `public bool TrySpendMana(int amount)` |
| sự kiện c# event ; observer | Player/PlayerStats.cs | `public event Action Changed;` |
| hiệu ứng lên cấp | Player/LevelUpFeedback.cs | `private void OnLevelChanged(int level)` |
| dùng thuốc hồi máu ; dùng vật phẩm | Inventory/PlayerConsumableUse.cs | `public bool UseItem(string itemId)` |

## Chiến đấu chung

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| công thức sát thương ; giảm sát thương theo phòng thủ | Combat/DamageMath.cs | `public static int Mitigate(int amount, int defense)` |
| interface nhận sát thương ; đa hình | Combat/IDamageable.cs | `public interface IDamageable` |
| hiện số sát thương | Combat/CombatFeedback.cs | `public static void DamageNumber(Vector3 worldPosition, int amount, bool crit, bo` |
| dừng hình khi đánh trúng ; hit stop | Combat/CombatFeedback.cs | `public static void HitStop(float seconds)` |
| rung camera | Combat/CombatFeedback.cs | `public static void Shake(float intensity, float duration)` |

## Màn 1 – Hầm Mộ Vong Hồn

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| quản lý màn 1 ; màn 1 hầm mộ | Levels/CryptLevelController.cs | `public sealed class CryptLevelController : MonoBehaviour` |
| sinh quái màn 1 ; đợt quái màn 1 | Levels/CryptLevelController.cs | `private void BeginWave(int wave)` |
| quái màn 1 bắn đạn | Levels/CryptLevelController.cs | `public void Fire(Vector2 point, Vector2 heading, int damage, Color tint)` |
| quái màn 1 chết ; rơi đồ màn 1 | Levels/CryptLevelController.cs | `public void EnemyDied(CryptEnemyCombat enemy)` |
| giới hạn số quái tấn công cùng lúc | Levels/CryptLevelController.cs | `public bool TryMelee(CryptEnemyCombat enemy) { if (melee.Count >= 2) return fals` |
| tìm đường quái màn 1 ; thuật toán BFS | Levels/CryptLevelController.cs | `private HashSet<Vector3Int> ReachableCells(Vector2 startPoint, float radius, int` |
| nhặt ấn màn 1 | Levels/CryptLevelController.cs | `public bool TakeSeal(int index)` |
| triệu hồi boss màn 1 ; dâng ấn | Levels/CryptLevelController.cs | `private IEnumerator Ritual()` |
| thắng màn 1 | Levels/CryptLevelController.cs | `private void Win()` |
| thua màn 1 ; người chơi chết màn 1 | Levels/CryptLevelController.cs | `private void PlayerDied()` |
| hồi ánh sáng màn 1 ; nhặt hạt sáng | Levels/CryptLevelController.cs | `public void RechargeLight() { if (darkness != null) darkness.SetPlayerRadius(Mat` |
| hướng dẫn màn 1 | Levels/CryptLevelController.cs | `public void Tutorial(string id, string value)` |
| về sảnh từ màn 1 | Levels/CryptLevelController.cs | `public void ReturnToHub()` |
| cấu hình màn 1 ; chỉ số quái màn 1 | Levels/CryptLevelDefinition.cs | `public sealed class CryptLevelDefinition : ScriptableObject` |
| AI quái màn 1 ; quái màn 1 đuổi theo người chơi | Levels/CryptEnemyCombat.cs | `public sealed class CryptEnemyCombat : MonoBehaviour` |
| quái màn 1 tuần tra | Levels/CryptEnemyCombat.cs | `private void Patrol()` |
| quái màn 1 tấn công người chơi ; đòn đánh thường quái màn 1 | Levels/CryptEnemyCombat.cs | `private IEnumerator Basic(bool ranged)` |
| gây sát thương quái màn 1 lên người chơi ; quái màn 1 gây sát thương người chơi | Levels/CryptEnemyCombat.cs | `private void Hit(CryptTelegraph mark, int damage, bool sight)` |
| chiêu đặc biệt boss màn 1 ; chiêu hộ vệ màn 1 | Levels/CryptEnemyCombat.cs | `private IEnumerator Special()` |
| boss màn 1 chuyển giai đoạn 2 | Levels/CryptEnemyCombat.cs | `private IEnumerator Transition()` |
| boss màn 1 triệu hồi quái | Levels/CryptEnemyCombat.cs | `private IEnumerator Summon()` |
| bóng tối màn 1 ; ánh sáng màn 1 | World/CryptDarkness.cs | `public sealed class CryptDarkness : MonoBehaviour` |
| nhặt vật phẩm màn 1 ; mở rương màn 1 ; đài nghỉ màn 1 | Levels/CryptPickup.cs | `bool success = false;` |

## Quái (dùng chung) và màn 2

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| rigidbody quái | Enemies/EnemyBrain.cs | `body.gravityScale = 0f; body.freezeRotation = true; body.collisionDetectionMode ` |
| AI quái màn 2 ; máy trạng thái quái ; FSM quái | Enemies/EnemyBrain.cs | `private void Update()` |
| quái màn 2 tuần tra | Enemies/EnemyBrain.cs | `private void Patrol()` |
| quái màn 2 tấn công người chơi | Enemies/EnemyBrain.cs | `private void BeginAttack()` |
| gây sát thương quái màn 2 lên người chơi ; quái màn 2 gây sát thương người chơi | Enemies/EnemyBrain.cs | `private void UpdateAttack()` |
| chiêu đặc biệt boss màn 2 ; boss cuồng nộ | Enemies/EnemyBrain.cs | `private void BeginSpecial()` |
| quái tránh vật cản | Enemies/EnemyBrain.cs | `private Vector2 ChooseSteering(Vector2 desired)` |
| gây sát thương quái màn 1 / quái màn 2 / quái ngoài trời (quái nhận sát thương) ; quái nhận sát thương ; quái mất máu | Enemies/EnemyBrain.cs | `public void TakeDamage(int amount, Vector2 hitDirection, float knockback = 0f)` |
| quái chết ; giết quái cộng exp vàng ; quái rơi vật phẩm | Enemies/EnemyBrain.cs | `private void Die()` |
| trạng thái quái | Enemies/EnemySpriteAnimator.cs | `public enum EnemyMotionState { Idle, Patrol, Chase, Attack, Hurt, Special, Dead ` |
| animation quái | Enemies/EnemySpriteAnimator.cs | `public void Play(EnemyMotionState next, Vector2 direction, bool shouldLoop, floa` |
| đạn quái gây sát thương | Enemies/EnemyProjectile.cs | `private void OnTriggerEnter2D(Collider2D other)` |
| quản lý màn 2 ; màn 2 đầm lầy | Levels/Level2DungeonDirector.cs | `public sealed class Level2DungeonDirector : MonoBehaviour` |
| chiêu đặc biệt quái màn 2 ; boss màn 2 | Levels/Level2V2SpecialAttacks.cs | `public sealed class Level2V2SpecialAttacks : MonoBehaviour` |
| boss màn 2 đập đất | Levels/Level2V2SpecialAttacks.cs | `private IEnumerator GroundSlam()` |
| hồi sinh màn 2 ; checkpoint màn 2 ; người chơi chết màn 2 | Levels/Level2CheckpointRespawn.cs | `public void RespawnNow()` |
| mở rương màn 2 | Levels/Level2V2TreasureChest.cs | `private void Open()` |
| bàn thờ hồi máu màn 2 | Levels/Level2V2HealingAltar.cs | `public sealed class Level2V2HealingAltar : MonoBehaviour` |
| quái màn 2 rơi bình máu | Levels/Level2HealthPotionDrop.cs | `private void OnOwnerDied(EnemyBrain dead)` |
| nhặt ấn màn 2 | Levels/Level2DungeonKeyPickup.cs | `public sealed class Level2DungeonKeyPickup : MonoBehaviour` |
| mở cổng đá màn 2 | Levels/Level2DungeonSealDoor.cs | `public sealed class Level2DungeonSealDoor : MonoBehaviour` |
| mở cổng thoát màn 2 | Levels/Level2DungeonBossGate.cs | `private void Open(EnemyBrain defeatedBoss)` |
| bẫy gai màn 2 | Levels/Level2DungeonSpikeHazard.cs | `private void OnTriggerStay2D(Collider2D other)` |
| thanh máu boss màn 2 | UI/Level2V2BossHealthUI.cs | `public sealed class Level2V2BossHealthUI : MonoBehaviour` |
| thắng màn 2 ; bảng chiến thắng | Levels/Level2RunResults.cs | `private IEnumerator ShowVictory()` |

## Sảnh và ngoài trời

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| AI quái ngoài trời ; quái ngoài trời gây sát thương người chơi | World/FourSeasons/OutdoorEnemy.cs | `void Update()` |
| hồi sinh quái ngoài trời ; bãi quái | World/FourSeasons/OutdoorCampController.cs | `slot.readyAt=Time.time+slot.camp.respawnSeconds;` |
| hái nguyên liệu ; hái lượm | World/FourSeasons/FSForageable.cs | `public bool Harvest()` |
| tương tác bia đá | UI/SteleInteractionController.cs | `public void TryInteract(SteleInteractable stele)` |
| mở popup bia đá | UI/SteleServicePopupUI.cs | `public void OpenFor(string value)` |
| mua vật phẩm | UI/SteleServicePopupUI.cs | `int totalCost = item.BuyPrice * qty;` |
| bán vật phẩm | UI/SteleServicePopupUI.cs | `int sellQty = Mathf.Min(qty, owned);` |
| cổng dịch chuyển về sảnh | World/FourSeasons/SeasonalPortalGate.cs | `public bool TravelToHub()` |
| bản đồ thế giới ; chọn hầm ngục ; mở khóa màn | UI/WorldMapProgress.cs | `public static class WorldMapProgress` |

## Kỹ năng

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| tung kỹ năng ; hồi chiêu kỹ năng | Magic/PlayerSkillCaster.cs | `private bool CommitCast(int slot, SpellDefinition def, int level, Vector2 aim, V` |
| bắn tên ; đạn của người chơi ; sóng kiếm | Player/PlayerArrowProjectile.cs | `public static PlayerArrowProjectile Spawn(` |
| chọn vùng kỹ năng | Magic/PlayerGroundTargeting.cs | `public sealed class PlayerGroundTargeting : MonoBehaviour` |
| học kỹ năng ; nâng cấp kỹ năng | Magic/PlayerSpellbook.cs | `public bool TryLearnOrUpgrade(string spellId, PlayerInventory inventory, PlayerS` |
| dữ liệu kỹ năng | Magic/SpellCatalog.cs | `public static SpellDefinition Get(string spellId)` |

## Túi đồ, trang bị, chế tạo, nhiệm vụ

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| túi đồ | Inventory/PlayerInventory.cs | `public sealed class PlayerInventory : MonoBehaviour` |
| thêm vật phẩm vào túi ; nhặt vật phẩm | Inventory/PlayerInventory.cs | `public bool AddItem(ItemData item, int amount = 1)` |
| chế tạo vật phẩm | Inventory/CraftingRecipeCatalog.cs | `public static bool TryCraft(CraftingRecipe recipe, PlayerInventory inventory, Pl` |
| cường hóa trang bị | Inventory/ForgeEnhancementCatalog.cs | `public static bool TryEnhance(ItemData item, PlayerInventory inventory, PlayerEq` |
| sửa vũ khí | Inventory/ForgeEnhancementCatalog.cs | `public static bool TryRepair(ItemData item, PlayerInventory inventory, PlayerEqu` |
| trao đổi vật phẩm | Inventory/TradeExchangeCatalog.cs | `public static bool TryExchange(TradeExchangeOffer offer, PlayerInventory invento` |
| dữ liệu vật phẩm ; scriptableobject vật phẩm | Inventory/ItemData.cs | `public class ItemData : ScriptableObject` |
| kéo thả vật phẩm | Inventory/InventoryDragSource.cs | `public sealed class InventoryDragSource : MonoBehaviour, IBeginDragHandler, IDra` |
| sổ nhiệm vụ | Quests/PlayerQuestLog.cs | `public sealed class PlayerQuestLog : MonoBehaviour` |
| nhận nhiệm vụ | Quests/PlayerQuestLog.cs | `public bool Accept(string id)` |
| cập nhật tiến độ nhiệm vụ | Quests/PlayerQuestLog.cs | `public void NotifyEvent(string eventKey, int amount)` |
| nhận thưởng nhiệm vụ | Quests/PlayerQuestLog.cs | `public bool TryClaim(string id, out string message)` |

## Lưu game và input

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| dữ liệu lưu game | Player/PlayerSaveAgent.cs | `public sealed class PlayerSaveData` |
| lưu game ; hệ thống save | Player/PlayerSaveAgent.cs | `public sealed class PlayerSaveAgent : MonoBehaviour` |
| tự động lưu | Player/PlayerSaveAgent.cs | `private void LateUpdate()` |
| tải game ; đọc file save | Player/PlayerSaveAgent.cs | `private void Load()` |
| ghi file save ; sao lưu file save | Player/PlayerSaveAgent.cs | `public bool Save()` |
| chơi mới xóa save | Player/PlayerSaveAgent.cs | `public static bool ResetProfile(bool currentSaveIsCorrupt = false)` |
| kiểm tra file save | Player/PlayerSaveAgent.cs | `private bool Sanitize(PlayerSaveData data, bool strict, List<string> warnings,` |
| lưu cài đặt | Core/GameSettingsService.cs | `public static class GameSettingsService` |
| input system ; phím điều khiển | Core/GameInputService.cs | `public static class GameInputService` |
| đổi phím | Core/GameInputService.cs | `public static void BeginRebind(string name, int index, Action<bool, string> comp` |
| chặn input khi mở giao diện | Core/WorldInputGate.cs | `public static class WorldInputGate` |

## Âm thanh

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| âm thanh ; audiomixer | Core/AudioService.cs | `public sealed class AudioService : MonoBehaviour` |
| phát nhạc nền | Core/AudioService.cs | `public void PlayMusic(string id)` |
| đổi nhạc theo khu vực | Core/AudioService.cs | `string desired = DesiredTrack();` |
| phát âm thanh hiệu ứng ; sfx | Core/AudioService.cs | `public static bool Cue(string id, float strength = 1f)` |
| chỉnh âm lượng | Core/AudioService.cs | `catalog.mixer.SetFloat("MasterVolume", Decibels(data.master));` |

## Scene, giao diện và khác

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| singleton | Core/AudioService.cs | `public static AudioService Instance { get; private set; }` |

## Âm thanh

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| danh sách âm thanh | Core/AudioCatalog.cs | `public sealed class AudioCatalog : ScriptableObject` |

## Scene, giao diện và khác

| Gõ tìm (mỗi cụm cách nhau dấu ;) | File (trong Assets/Game/Scripts) | Dòng code ngay dưới comment |
|---|---|---|
| chuyển scene ; màn hình tải | Core/SceneLoader.cs | `public sealed class SceneLoader : MonoBehaviour` |
| màn hình chính ; menu chính | UI/IntroScreen.cs | `public sealed class IntroScreen : MonoBehaviour` |
| chơi mới | UI/IntroScreen.cs | `private void BeginJourney()` |
| thanh máu HUD ; cập nhật giao diện | UI/HubPlayerStatsUI.cs | `stats.Changed += Refresh;` |
| minimap | UI/DungeonMinimap.cs | `public sealed class DungeonMinimap : MonoBehaviour` |
| camera theo người chơi | Core/DungeonCameraController.cs | `private void LateUpdate()` |
| sắp xếp lớp theo trục Y ; y sort | World/CryptDepthSorting.cs | `private void LateUpdate()` |
| sổ tay hướng dẫn | UI/Guide/GameGuideService.cs | `public sealed class GameGuideService : MonoBehaviour, IWorldInputBlocker` |
| gợi ý lần đầu | UI/Guide/FirstTimeHints.cs | `public static class FirstTimeHints` |
| object pool | Core/PrefabPool.cs | `public static class PrefabPool` |
| thông báo trên màn hình | Core/GameNotifications.cs | `public static class GameNotifications` |
