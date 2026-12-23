using UnityEngine;
using DungeonMerchant.Enemies;

namespace FourSeasonsWorld
{
    // [BC-AI] Quái ngoài trời (4 miền mùa): đuổi theo, tấn công cận chiến hoặc bắn đạn trong phạm vi bãi quái.
    public sealed class OutdoorEnemy : MonoBehaviour
    {
        public EnemyBrain Health {get;private set;}
        public OutdoorEnemyDefinition Definition {get;private set;}
        public bool Returning {get;private set;}
        private OutdoorCampController world;
        private Rigidbody2D body;
        private EnemySpriteAnimator animationView;
        private SpriteRenderer visual;
        private Vector2 home,facing=Vector2.down,attackPoint;
        private float readyAt,releaseAt,chargeUntil;
        private bool attacking,chargeHit;
        private static readonly float[] angles={0,35,-35,70,-70,110,-110};
        private readonly RaycastHit2D[] hits=new RaycastHit2D[16];
        // Mô tả: Khởi tạo quái ngoài trời từ định nghĩa: gán bãi quái, vị trí gốc, máu/sát thương/EXP/vàng cho EnemyBrain, màu sắc;
        //   đặt lại trạng thái (không quay về, không tấn công) và chờ 1 giây trước đòn đầu tiên.
        public void Initialize(OutdoorCampController controller,OutdoorEnemyDefinition definition,Vector2 campCenter)
        {
            world=controller;Definition=definition;home=campCenter;
            body=GetComponent<Rigidbody2D>();animationView=GetComponent<EnemySpriteAnimator>();visual=GetComponent<SpriteRenderer>();Health=GetComponent<EnemyBrain>();
            Health.ConfigureEncounter(definition.id,definition.health,definition.damage,definition.experience,definition.gold,false);
            visual.color=definition.color;Returning=false;attacking=false;chargeUntil=0;readyAt=Time.time+1;
            animationView.Play(EnemyMotionState.Idle,facing,true);
        }
        // Mô tả: Khi quái bị tắt: dừng chuyển động và xóa các viên đạn nó đã bắn.
        void OnDisable(){if(body!=null)body.linearVelocity=Vector2.zero;if(world!=null)world.ClearProjectiles(this);}
        // [TÌM] AI quái ngoài trời | quái ngoài trời gây sát thương người chơi
        // [TIM] ai quai ngoai troi | quai ngoai troi gay sat thuong nguoi choi
        // Mô tả: AI quái ngoài trời mỗi frame:
        //   - Game tạm dừng: dời các mốc thời gian để không bị lệch, đứng yên.
        //   - Người chơi vào vùng an toàn của Sảnh hoặc quái/người chơi ra ngoài phạm vi bãi (leash): quái bất tử, chạy về gốc, về tới nơi thì khởi tạo lại (hồi đầy máu).
        //   - Đang lao (charge): lao thẳng nhanh gấp 3.4 lần, chạm người chơi thì gây sát thương 1 lần.
        //   - Đang vung đòn: đứng yên tới lúc ra đòn (Release).
        //   - Người chơi xa hơn 12 ô: đứng yên; trong tầm đánh và nhìn thấy: tấn công khi hết hồi chiêu; còn lại: đuổi theo.
        void Update()
        {
            if(world==null || Health==null)return;
            if(Health.IsDead){body.linearVelocity=Vector2.zero;return;}
            animationView.enabled=!world.Paused;
            if(world.Paused)
            {
                readyAt+=Time.deltaTime;
                if(attacking)releaseAt+=Time.deltaTime;
                if(chargeUntil>0)chargeUntil+=Time.deltaTime;
                body.linearVelocity=Vector2.zero;return;
            }
            if(world.Player==null || world.PlayerHealth.IsDead){body.linearVelocity=Vector2.zero;return;}
            Vector2 target=world.Player.position;float distance=Vector2.Distance(body.position,target);
            if(SeasonalDiscoveryProgress.InSafeHub(target) || Vector2.Distance(target,home)>world.definition.leashDistance || Vector2.Distance(body.position,home)>world.definition.leashDistance)
            {
                if(!Returning)world.ClearProjectiles(this);
                Returning=true;Health.Invulnerable=true;attacking=false;chargeUntil=0;
            }
            if(Returning)
            {
                if(Vector2.Distance(body.position,home)<1.5f)
                {Initialize(world,Definition,home);body.linearVelocity=Vector2.zero;}
                else Move(home-body.position,Definition.speed*1.4f);
                return;
            }
            if(chargeUntil>Time.time)
            {
                Move(facing,Definition.speed*3.4f,false);
                if(!chargeHit && distance<1.2f && world.HasSight(body.position,target,transform)){world.PlayerHealth.TakeDamage(Definition.damage,facing,2);chargeHit=true;}
                return;
            }
            if(attacking)
            {
                body.linearVelocity=Vector2.zero;
                if(Time.time>=releaseAt)Release();
                return;
            }
            if(distance>12){body.linearVelocity=Vector2.zero;animationView.Play(EnemyMotionState.Idle,facing,true);return;}
            facing=(target-body.position).normalized;
            if(distance<=Definition.range && world.HasSight(body.position,target,transform))
            {
                body.linearVelocity=Vector2.zero;
                if(Time.time>=readyAt)BeginAttack(target);else animationView.Play(EnemyMotionState.Idle,facing,true);
            }
            else Move(target-body.position,Definition.speed);
        }
        // Mô tả: Di chuyển quái có lái tránh vật cản: thử hướng mong muốn rồi lệch ±35°, ±70°, ±110°;
        //   bỏ hướng đi ra ngoài bãi quái, vào vùng an toàn hoặc bị chặn (Rigidbody2D.Cast). Không có hướng nào thì đứng yên.
        void Move(Vector2 direction,float speed,bool steer=true)
        {
            direction.Normalize();body.linearVelocity=Vector2.zero;
            var filter=new ContactFilter2D();filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));filter.useTriggers=false;
            for(int i=0;i<(steer?angles.Length:1);i++)
            {
                Vector2 candidate=Quaternion.Euler(0,0,angles[i])*direction;
                Vector2 next=body.position+candidate*.65f;
                if(!world.definition.Contains(next) || SeasonalDiscoveryProgress.InSafeHub(next))continue;
                if(body.Cast(candidate,filter,hits,.6f)>0)continue;
                body.linearVelocity=candidate*speed;facing=candidate;animationView.Play(EnemyMotionState.Chase,facing,true);return;
            }
            animationView.Play(EnemyMotionState.Idle,facing,true);
        }
        // Mô tả: Bắt đầu đòn đánh: đặt thời điểm ra đòn (sau thời gian vung 'windup') và thời gian hồi; đòn vùng thì khóa vị trí người chơi lúc này làm tâm nổ.
        void BeginAttack(Vector2 target)
        {
            attacking=true;releaseAt=Time.time+Definition.windup;readyAt=releaseAt+Definition.cooldown;
            attackPoint=Definition.attack==OutdoorAttack.Area?target:body.position;
            animationView.Play(EnemyMotionState.Attack,facing,false);
        }
        // Mô tả: Ra đòn theo kiểu tấn công của quái: bắn đạn, lao tới (0.55 giây), hoặc đánh cận chiến/nổ vùng (bán kính 2.4)
        //   nếu người chơi còn trong phạm vi và không bị tường che thì gây sát thương và đẩy lùi.
        void Release()
        {
            attacking=false;ServiceFeedback.Play(gameObject,"outdoor_"+Definition.id);
            Vector2 target=world.Player.position;
            if(Definition.attack==OutdoorAttack.Projectile)OutdoorProjectile.Create(world,this,body.position+facing*.65f,facing,Definition.damage,Definition.color);
            else if(Definition.attack==OutdoorAttack.Charge){chargeUntil=Time.time+.55f;chargeHit=false;}
            else
            {
                float radius=Definition.attack==OutdoorAttack.Area?2.4f:Definition.range;
                if(Vector2.Distance(target,attackPoint)<=radius && world.HasSight(attackPoint,target,transform))world.PlayerHealth.TakeDamage(Definition.damage,(target-attackPoint).normalized,1.5f);
            }
        }
    }
}
