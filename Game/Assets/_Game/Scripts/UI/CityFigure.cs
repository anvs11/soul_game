using System.Collections.Generic;
using Game.Actors;
using Game.AI;
using Game.Combat;
using UnityEngine;

namespace Game.UI
{
    // One 32 by 48 canvas in the hall and on the street. Right is mirrored for left.
    internal static class CityFigure
    {
        private static readonly Dictionary<(int,int,int,int,int),Sprite> Frames = new();
        internal static int Face(Vector2 v) => Mathf.Abs(v.x)>Mathf.Abs(v.y) ? (v.x<0?-1:1) : v.y>0?2:0;

        internal static Sprite Draw(int district,int direction,int step,int reach=0,int role=0)
        {
            int face=Mathf.Abs(direction);
            var key=(district,face,step,reach,role);
            if(Frames.TryGetValue(key,out var frame) && frame!=null) return frame;
            var p=new CityPixels(32,48);
            const int ink=0x171724;
            bool undead=district>=0, side=face==1, back=face==2;
            int coat=district switch {-2=>0xbd7740,-3=>0x69598c,-4=>0x97633d,0=>0xa46443,1=>0xad4643,2=>0x7294a9,3=>0x857633,_=>0x329d87};
            int skin=undead?0x8cb383:0xf2bc76, shade=undead?0x547669:0xba6746;
            int x=16+(undead?(side?3:-1):0), y=step==0?0:1;
            for(int i=-1;i<=1;i+=2)
            {
                int foot=16+i*(side?2+step*6:5), lift=Mathf.Max(0,step*i)*(undead&&i<0?1:5);
                p.Frame(foot-4,lift+1,8,12,0x353547,ink,0x73717b);
                p.Box(foot-3,lift+2,6,3,0x59423c);
            }
            int width=(side?7:undead?8:9)-(role==2?2:0);
            p.Frame(16-width,9+y,width*2+1,18,coat,ink,0x8ec0ac);
            p.Box(17-width,10+y,3,15,0x284452);
            p.Box(16-width,10+y,width*2,3,0x442f36);
            if(back||side) p.Frame(side?5:10,13+y,side?7:13,11,0x70483b,ink,0xb47c48);
            else
            {
                p.Box(11,13+y,2,11,0x403640); p.Box(20,13+y,2,11,0x403640);
                p.Box(15,13+y,2,9,0xc0ad76);
            }
            int neck=y+(undead?-3+step:0);
            p.Frame(x-8,20+neck,17,6,undead?0x732f39:0x985139);
            p.Box(x-6,24+neck,13,1,0xe68c4e);
            p.Oval(x,32+neck,10,10,ink);
            p.Frame(x-10,24+neck,21,16,skin,ink,shade);
            p.Box(x-9,25+neck,19,3,shade);
            if(!back)
            {
                foreach(int eye in side?new[]{6}:new[]{-5,5})
                {
                    p.Box(x+eye-2,29+neck,4,5,ink);
                    p.Box(x+eye-1,31+neck,2,2,undead?0xffde68:0xfff0cc);
                }
                if(undead)
                {
                    p.Box(x+(side?3:-4),25+neck,7,3,0x452837);
                    p.Box(x+(side?5:-2),26+neck,2,2,0xffedc4);
                    p.Box(x-7,34+neck,4,2,0x973b39);
                }
            }
            int hair=undead?0x394040:0x35434d;
            p.Frame(x-10,back?26+neck:35+neck,21,back?16:7,hair,ink,0x767985);
            p.Frame(x-7,40+neck,15,5,hair,ink,0x95968d);
            p.Box(x-9,31+neck,side?9:4,8,hair);
            p.Box(x-8,38+neck,3,4,hair);
            p.Box(x+4,38+neck,5,4,hair);
            p.Box(x-5,42+neck,8,1,0x697781);
            p.Box(x-6,40+neck,4,2,0x677381);
            if(!back)
            {
                p.Line(x-5,35+neck,3,3,hair,2);
                p.Box(x+1,34+neck,3,3,hair);
                p.Box(x-8,26+neck,2,4,shade);
                if(!undead) p.Box(x+(side?5:-1),26+neck,3,1,0x904537);
                else p.Line(x-6,36+neck,3,-3,0x8c3631);
            }
            if(district==-2) { p.Frame(4,36,24,7,0x854328);p.Box(5,36,22,2,0xec9742);p.Frame(9,24,14,5,0x553832); }
            else if(district is -3 or -4) { p.Frame(3,29,25,6,0x50758a);p.Box(6,31,7,2,0xade8ec);p.Box(18,31,6,2,0xade8ec); }
            else if(!undead) p.Box(x+5,35+neck,3,3,0xffcb68);
            else if(district==1) p.Frame(x-10,38+neck,22,5,coat);
            else p.Box(x-3,42+neck,4,4,ink);
            if(role==1)
            {
                p.Frame(x-11,36+neck,22,8,0x29697b,ink,0x80b5b9);
                p.Frame(x-9,35+neck,side?22:18,3,0x57b8c2);
                p.Box(x,39+neck,4,3,0xfddd89);
            }
            if(role==2)
            {
                p.Frame(x-10,34+neck,21,5,0xa63854,ink,0xff816c);
                p.Line(x-10,36+neck,-5,-5,0xc53359,3);
                p.Frame(7,19+y,18,5,0xaa2d4d,ink,0xf96854);
            }
            for(int i=-1;i<=1;i+=2)
            {
                if(side&&i<0) continue;
                int a=side?16:16+i*(width+2), b=20+y;
                int handX=side?Mathf.Clamp(a+(undead?7:0)-step*5+reach*7,4,28):a+i*reach;
                int handY=b-(undead?5:8)+step*i*(undead?2:4)+reach*(back?6:side?5:-4);
                p.Line(a-3,b-3,handX-a,handY-b,ink,7);
                p.Line(a-2,b-2,handX-a,handY-b,coat,5);
                p.Frame(handX-3,handY-3,7,7,skin,ink,shade);
            }
            if(district==-4)
            {
                p.Frame(4,38,24,7,0x815439,ink,0xe9c898);
                for(int i=0;i<5;i++) p.Oval(5+5*i,22-Mathf.Min(i,4-i),4,3,0xe1c59b);
                p.Box(14,11,3,9,0xc09968);
            }
            return Frames[key]=p.Unit("CITY Figure "+key);
        }
    }

    internal sealed class CityCombatFigure : MonoBehaviour
    {
        private SpriteRenderer face, tool, shadow, impact;
        private ShootingEnemy shooter;
        private JumpingEnemy jumper;
        private int role;
        private float recoil;
        private Vector2 push;
        internal const float ArtScale=1.25f;
        private Transform target;
        private DamageReceiver health;
        private WeaponController weapon;
        private SandboxEnemy zombie;
        private PlayerDodgeController dodge;
        private Vector2 last;
        private int district, direction;
        private float hurtUntil, actionUntil, fallenAt=-1, stride;
        private float movingUntil;

        internal void Bind(int zone,Transform hero=null)
        {
            district=zone;
            target=hero;
            health=GetComponent<DamageReceiver>();
            weapon=GetComponent<WeaponController>();
            zombie=GetComponent<SandboxEnemy>();
            shooter=GetComponent<ShootingEnemy>();
            jumper=GetComponent<JumpingEnemy>();
            role=shooter!=null?1:jumper!=null?2:0;
            health.DamageApplied+=Hurt;
            dodge=GetComponent<PlayerDodgeController>();
            var original=GetComponent<SpriteRenderer>();
            original.forceRenderingOff=true; // map construction still reads the original unit tile
            // Keep the hero above the crowd and below translucent foreground cover.
            face=Layer("CITY Body",zone<0?3:0);
            shadow=Layer("CITY Shadow",-2);
            shadow.sprite=CityIcons.Get("Shadow");
            shadow.transform.localPosition=Vector3.down*.54f;
            shadow.transform.localScale=new Vector3(1.35f,.48f,1);
            impact=Layer("CITY Impact",5);
            impact.sprite=CityIcons.Get("Spark");
            impact.enabled=false;
            if(shooter!=null) tool=Layer("CITY Hand",1);
            if(weapon!=null)
            {
                tool=Layer("CITY Hand",1);
                weapon.Struck+=Strike;
            }
            last=transform.position;
            face.sprite=CityFigure.Draw(zone,0,0);
            SpriteRenderer Layer(string label,int offset)
            {
                var r=new GameObject(label).AddComponent<SpriteRenderer>();
                r.transform.SetParent(transform,false);
                r.sortingLayerID=original.sortingLayerID;
                r.sortingOrder=original.sortingOrder+offset;
                return r;
            }
        }

        private void OnEnable() => WeaponController.Fired+=Shot;
        private void OnDisable() => WeaponController.Fired-=Shot;
        private void OnDestroy()
        {
            if(weapon!=null) weapon.Struck-=Strike;
            if(health!=null) health.DamageApplied-=Hurt;
        }
        private void Hurt(DamageResult damage)
        {
            if(!damage.Applied) return;
            hurtUntil=Time.time+.16f;
            recoil=damage.HealthLost+damage.ArmorLost>=15 ? .16f : .055f;
            push=target!=null?((Vector2)(transform.position-target.position)).normalized:
                weapon!=null?-weapon.AimDirection:Vector2.zero;
        }
        private void Shot(WeaponController who,Vector2 _) { if(who==weapon) actionUntil=Time.time+.14f; }
        private void Strike() => actionUntil=Time.time+.24f;

        private void LateUpdate()
        {
            if(face==null) return;
            float t=Time.time;
            bool dead=health.IsDead, rolling=dodge!=null && dodge.IsDodging;
            if(dead && fallenAt<0) fallenAt=Time.unscaledTime;
            if(!dead) fallenAt=-1;
            float fall=dead?Mathf.Clamp01((Time.unscaledTime-fallenAt)/.32f):0;
            Vector2 pos=transform.position, delta=pos-last;
            last=pos;
            if(delta.sqrMagnitude>.000001f) { stride+=delta.magnitude; movingUntil=t+.06f; }
            bool warn=shooter!=null && shooter.Phase==ShootingEnemy.AttackPhase.Windup ||
                jumper!=null && jumper.Phase==JumpingEnemy.AttackPhase.Windup;
            bool swing=zombie!=null && zombie.Phase==SandboxEnemy.AttackPhase.Swing;
            bool prepare=zombie!=null && zombie.Phase==SandboxEnemy.AttackPhase.Windup;
            bool attack=t<actionUntil || prepare || swing || warn;
            Vector2 aim=weapon!=null?weapon.AimDirection:target!=null?(Vector2)target.position-pos:Vector2.zero;
            if(rolling) direction=CityFigure.Face(dodge.Direction);
            else if(attack) direction=CityFigure.Face(aim);
            else if(delta.sqrMagnitude>.000001f) direction=CityFigure.Face(delta);
            bool walking=t<movingUntil&&!dead&&!rolling;
            int phase=(int)(stride*5)%6;
            int step=!walking?0:district<0?(phase%3==0?0:phase<3?1:-1):phase<3?1:phase==4?-1:0;
            face.sprite=CityFigure.Draw(district,direction,step,attack&&!dead?(prepare?-1:1):0,role);
            face.flipX=direction<0;
            face.enabled=district<0 || !dead;
            float spin=rolling?360*(PlayerDodgeController.Cooldown-dodge.CooldownRemaining)/PlayerDodgeController.Duration:0;
            float hit=Mathf.Clamp01((hurtUntil-t)/.16f);
            float sway=district<0?step*2:step*5+3*Mathf.Sin(t*2.7f+GetInstanceID()%31);
            float lean=prepare?-12:swing?15:jumper!=null&&jumper.Phase==JumpingEnemy.AttackPhase.Dash?22:sway;
            face.color=Color.Lerp(warn?new Color(1,.86f,.22f):Color.white,new Color(1,.3f,.23f),hit);
            face.transform.localRotation=Quaternion.Euler(0,0,(direction<0?1:-1)*(spin+fall*90+hit*15+(rolling||dead?0:lean)));
            face.transform.localScale=Vector3.one*ArtScale;
            // The first opaque row is 23 pixels below the centre at 32 pixels per unit.
            float lift=.14f+23f/32*(ArtScale-1);
            Vector3 offset=(Vector3)push*(recoil*Mathf.Sin(hit*Mathf.PI));
            face.transform.localPosition=offset+Vector3.up*(rolling ? .06f : Mathf.Lerp(lift+.018f*Mathf.Sin(t*4),-.24f,fall));
            shadow.enabled=face.enabled;
            impact.enabled=hit>.45f;
            impact.transform.localPosition=face.transform.localPosition-(Vector3)push*.35f;
            impact.transform.localScale=Vector3.one*(1.12f-hit*.65f);
            if(tool==null) return;
            tool.enabled=!dead&&!rolling;
            bool knife=weapon!=null && weapon.State.IsMelee;
            tool.sprite=CityIcons.Get(knife?"Knife":"Gun");
            float angle=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
            if(attack&&knife) angle+=Mathf.SmoothStep(-85,95,(actionUntil-t)/.24f);
            tool.transform.localRotation=Quaternion.Euler(0,0,angle);
            tool.flipY=aim.x<0;
            tool.transform.localScale=Vector3.one*(.64f*ArtScale);
            tool.transform.localPosition=offset+tool.transform.localRotation*Vector3.right*(attack && !knife ? .54f : .68f);
            tool.sortingOrder=face.sortingOrder+(aim.y>.65f?-1:1);
            if(weapon!=null && attack && !knife && actionUntil-t>.065f && hit==0)
            {
                impact.enabled=true;
                impact.transform.localPosition=tool.transform.localPosition+(Vector3)aim*.43f;
                impact.transform.localScale=Vector3.one*.46f;
            }
        }
    }

    // The enemy can be disabled as soon as the room registers its death.
    // Animate only the picture attached to the persistent search marker.
    internal sealed class CityFallen : MonoBehaviour
    {
        private float elapsed;
        internal static void Attach(GameObject marker,int zone,int role)
        {
            marker.GetComponent<SpriteRenderer>().forceRenderingOff=true;
            var art=new GameObject("Fallen").AddComponent<SpriteRenderer>();
            art.transform.SetParent(marker.transform,false);
            art.sprite=CityFigure.Draw(zone,0,0,0,role);
            art.gameObject.AddComponent<CityFallen>().Pose(0);
        }
        private void Update()
        {
            elapsed+=Time.deltaTime;
            Pose(Mathf.Clamp01(elapsed/.32f));
            if(elapsed>=.32f) enabled=false;
        }
        private void Pose(float f)
        {
            transform.localRotation=Quaternion.Euler(0,0,24+66*f);
            transform.localScale=new Vector3(.66f,.66f,1)*CityCombatFigure.ArtScale;
            transform.localPosition=Vector3.up*(.35f*(1-f));
            var r=GetComponent<SpriteRenderer>();
            r.sortingOrder=f<1?3:-1;
            r.color=Color.Lerp(Color.white,new Color(.53f,.48f,.5f),f);
        }
    }
}
