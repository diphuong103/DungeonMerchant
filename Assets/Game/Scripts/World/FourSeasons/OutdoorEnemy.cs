using UnityEngine;
using DungeonMerchant.Enemies;

namespace FourSeasonsWorld
{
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
        private LineRenderer tell;
        private static Material tellMaterial;
        private static readonly float[] angles={0,35,-35,70,-70,110,-110};
        private readonly RaycastHit2D[] hits=new RaycastHit2D[16];
        public void Initialize(OutdoorCampController controller,OutdoorEnemyDefinition definition,Vector2 campCenter)
        {
            world=controller;Definition=definition;home=campCenter;
            body=GetComponent<Rigidbody2D>();animationView=GetComponent<EnemySpriteAnimator>();visual=GetComponent<SpriteRenderer>();Health=GetComponent<EnemyBrain>();
            Health.ConfigureEncounter(definition.id,definition.health,definition.damage,definition.experience,definition.gold,false);
            visual.color=definition.color;Returning=false;attacking=false;chargeUntil=0;readyAt=Time.time+1;
            animationView.Play(EnemyMotionState.Idle,facing,true);ClearTell();
        }
        void OnDisable(){if(body!=null)body.linearVelocity=Vector2.zero;ClearTell();if(world!=null)world.ClearProjectiles(this);}
        void ClearTell(){if(tell!=null)Destroy(tell.gameObject);tell=null;}
        void Update()
        {
            if(world==null || Health==null)return;
            if(Health.IsDead){body.linearVelocity=Vector2.zero;ClearTell();return;}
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
                Returning=true;Health.Invulnerable=true;attacking=false;chargeUntil=0;ClearTell();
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
        void BeginAttack(Vector2 target)
        {
            attacking=true;releaseAt=Time.time+Definition.windup;readyAt=releaseAt+Definition.cooldown;
            attackPoint=Definition.attack==OutdoorAttack.Area?target:body.position;
            animationView.Play(EnemyMotionState.Attack,facing,false);
            ClearTell();var go=new GameObject("Outdoor attack tell");go.transform.SetParent(world.transform);tell=go.AddComponent<LineRenderer>();
            if(tellMaterial==null)tellMaterial=new Material(Shader.Find("Sprites/Default")){hideFlags=HideFlags.HideAndDontSave};
            tell.sharedMaterial=tellMaterial;tell.useWorldSpace=true;tell.widthMultiplier=.08f;tell.sortingLayerName="Layer 3";tell.sortingOrder=10;
            tell.startColor=tell.endColor=Definition.region=="Winter"?new Color(.95f,.2f,.5f):new Color(1,.75f,.15f);
            if(Definition.attack==OutdoorAttack.Charge || Definition.attack==OutdoorAttack.Projectile)
            {
                Vector2 side=new Vector2(-facing.y,facing.x)*.45f;float length=Definition.attack==OutdoorAttack.Charge?5:8;
                tell.positionCount=5;tell.SetPositions(new[]{(Vector3)(attackPoint+side),(Vector3)(attackPoint+facing*length+side),(Vector3)(attackPoint+facing*length-side),(Vector3)(attackPoint-side),(Vector3)(attackPoint+side)});
            }
            else
            {
                float radius=Definition.attack==OutdoorAttack.Area?2.4f:Definition.range;var points=new Vector3[33];
                for(int i=0;i<points.Length;i++){float a=i*Mathf.PI*2/32;points[i]=attackPoint+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;}
                tell.positionCount=points.Length;tell.SetPositions(points);
            }
        }
        void Release()
        {
            attacking=false;ClearTell();ServiceFeedback.Play(gameObject,"outdoor_"+Definition.id);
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
