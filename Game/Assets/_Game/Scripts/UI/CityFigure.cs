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

        private static readonly Sprite[] rings=new Sprite[21];
        internal static Sprite Ring(float progress)
        {
            int frame=Mathf.Clamp(Mathf.RoundToInt(progress*20),0,20);
            if(rings[frame]!=null) return rings[frame];
            var p=new CityPixels(97,97);
            p.Oval(48,48,48,48,0xb7312b,78);
            int radius=3+frame*2;
            for(int i=0;i<360;i++)
            {
                float a=i*Mathf.Deg2Rad;
                int x(int r)=>48+Mathf.RoundToInt(Mathf.Cos(a)*r);
                int y(int r)=>48+Mathf.RoundToInt(Mathf.Sin(a)*r);
                p.Box(x(47)-1,y(47)-1,3,3,0xff663c);
                if(i%45<34) p.Box(x(45),y(45),1,1,0xffdfa0);
                p.Box(x(radius)-1,y(radius)-1,2,2,0xffb74b);
            }
            return rings[frame]=p.Unit("CITY Landing "+frame);
        }

        // Head, shoulder, bent knees and boots follow separate tracks around the hips.
        private static readonly (int x,int y,int kx,int ky,int fx,int fy)[] tumble={
            (20,28,21,9,10,3),(22,20,16,10,6,6),(22,12,10,16,6,22),
            (14,10,12,23,21,25),(9,12,21,17,26,10),(10,18,21,9,24,4),(16,28,20,10,21,3)
        };
        internal static Sprite Roll(int step,int direction)
        {
            int face=Mathf.Abs(direction);
            var key=(-1,face,step,10,0);
            if(Frames.TryGetValue(key,out var sprite) && sprite!=null) return sprite;
            var p=new CityPixels(32,48);
            const int ink=0x171724,coat=0x329d87,hair=0x35434d;
            var (x,y,kx,ky,fx,fy)=tumble[step];
            bool side=face==1;
            if(!side)
            {
                x=16; kx=21; fx=22;
                if(face==2 && step is 2 or 3 or 4) { y=28; ky=12; fy=6; }
            }
            p.Oval(15,16,11,11,ink); p.Oval(15,16,10,10,coat);
            p.Frame(x>16?3:16,11,13,12,0x714338,ink,0xbd8452);
            for(int i=0;i<2;i++)
            {
                int dx=i==0?0:side?-3:-12;
                p.Line(kx+dx-3,ky-3,fx-kx,fy-ky,ink,7);
                p.Line(kx+dx-2,ky-2,fx-kx,fy-ky,0x434054,5);
                p.Frame(fx+dx-4,fy-2,9,6,0x65443a);
            }
            p.Oval(x,y,10,10,ink); p.Oval(x,y,9,9,hair);
            bool show=side?step!=3:face==0?step<2||step>4:step==3;
            if(show)
            {
                int sign=step<3?1:-1;
                int sx=side?x+sign*3:x;
                int sy=y+(step is 2 or 4?2:-2);
                p.Frame(sx-6,sy-5,13,10,0xf2bc76,ink,0xc17a45);
                p.Box(sx+(side?sign*3:-4),sy,2,3,ink);
                if(!side)p.Box(sx+3,sy,2,3,ink);
                p.Box(sx-5,sy-4,11,2,0xa9473d);
            }
            p.Box(x-5,y+6,8,2,0x71858c);
            p.Box(x+4,y+4,3,3,0xffcb68);
            p.Frame(9,8,9,9,coat,ink,0x78bda9);
            p.Frame(14,7,7,6,0xf2bc76);
            return Frames[key]=p.Unit("CITY Roll "+key);
        }

        private static readonly Sprite[] dust=new Sprite[16];
        internal static Sprite Dust(float progress,bool shock)
        {
            int t=Mathf.Clamp((int)(progress*8),0,7);
            int id=t+(shock?8:0);
            if(dust[id]!=null)return dust[id];
            var p=new CityPixels(97,97);
            int r=10+t*5;
            if(shock)
                for(int i=0;i<360;i+=2)
                {
                    if(i%60>48)continue;
                    float a=i*Mathf.Deg2Rad;
                    p.Box(47+(int)(r*Mathf.Cos(a)),47+(int)(r*Mathf.Sin(a)),2,2,0xffdd9d);
                }
            for(int i=0;i<(shock?17:6);i++)
            {
                float a=i*2.4f;
                int x=48+(int)((r-i%6)*Mathf.Cos(a)), y=48+(int)(r*Mathf.Sin(a)*(shock?1f:.38f));
                p.Oval(x,y,5-t/2,4-t/2,0xe6c698,172);
                p.Box(x,y+5,2,2,0xffefcb);
            }
            return dust[id]=p.Unit("CITY Dust "+id);
        }

        private static readonly Dictionary<(int,int),Color32[]> DepartureCast = new();
        internal static System.ReadOnlySpan<Color32> DepartureHero(int direction,int step)
        {
            int face=Mathf.Abs(direction);
            var key=(face,step);
            if(!DepartureCast.TryGetValue(key,out var pixels))
                pixels=DepartureCast[key]=PaintFigure(-1,face,step,0,0,false).CopyPixels();
            return pixels;
        }

        internal static Sprite Draw(int district,int direction,int step,int reach=0,int role=0,bool separateArms=false)
        {
            int face=Mathf.Abs(direction);
            var key=(district,face,step,reach,separateArms?role+100:role);
            if(Frames.TryGetValue(key,out var frame) && frame!=null) return frame;
            return Frames[key]=PaintFigure(district,face,step,reach,role,separateArms).Unit("CITY Figure "+key);
        }

        private static CityPixels PaintFigure(int district,int face,int step,int reach,int role,bool separateArms)
        {
            var p=new CityPixels(32,48);
            const int ink=0x171724;
            bool undead=district>=0, side=face==1, back=face==2;
            int coat=district switch {-2=>0xbd7740,-3=>0x69598c,-4=>0x97633d,0=>0xa46443,1=>0xad4643,2=>0x7294a9,3=>0x857633,_=>0x329d87};
            int skin=undead?0x8cb383:0xf2bc76, shade=undead?0x547669:0xba6746;
            bool heavy=role==2, airborne=heavy&&reach==3;
            int x=16+(undead?(side?3:-1):0), y=step==0?0:1;
            if(separateArms)
            {
                x+=side?(role switch {3=>2,5=>1,6=>-3,8=>2,_=>0}):0;
                y+=role switch {3=>-1,4=>1,5=>1,6=>2,7=>-2,8=>-4,_=>0};
            }
            if(heavy) y+=airborne?3:reach==-2?-5:reach==-1?-3:0;
            for(int i=-1;i<=1;i+=2)
            {
                int foot=16+i*(side?2+step*6:5), lift=Mathf.Max(0,step*i)*(undead&&i<0?1:5);
                if(separateArms)
                {
                    int span=role switch {3=>6,4=>8,5=>4,6=>3,7=>9,_=>5};
                    int stride=role switch {3=>5,4=>2,5=>6,6=>3,7=>2,_=>4};
                    foot=16+i*(span+(side?stride*step:0))+(role==8?-2:0);
                    int boot=role is 4 or 7?5:3;
                    lift=step*i>0?role switch {3=>6,5=>5,6=>3,_=>2}:0;
                    p.Line(foot-boot+1,lift+2,16+i*(span-1)-foot,12+y-lift,ink,boot*2);
                    p.Line(foot-boot+2,lift+3,16+i*(span-1)-foot,11+y-lift,0x353547,boot*2-2);
                    p.Frame(foot-boot,lift+1,boot*2+2,6,0x514041,ink,0x986047);
                    continue;
                }
                if(heavy)
                {
                    if(airborne){ lift=7; foot-=side?3:0; }
                    p.Frame(foot-5,lift+1,11,14,0x373542,ink,0x837579);
                    if(airborne)p.Box(foot-4,lift+2,8,2,0xa67952);
                }
                else p.Frame(foot-4,lift+1,8,12,0x353547,ink,0x73717b);
                p.Box(foot-3,lift+2,6,3,0x59423c);
            }
            int width=heavy?(side?10:11):(side?7:undead?8:9);
            if(separateArms)width=role switch {3=>8,4=>12,5=>5,6=>7,7=>11,_=>9};
            p.Frame(16-width,9+y,width*2+1,18,coat,ink,0x8ec0ac);
            p.Box(17-width,10+y,3,15,0x284452);
            p.Box(16-width,10+y,width*2,3,0x442f36);
            if(back||side) p.Frame(side?5:10,13+y,side?7:13,11,0x70483b,ink,0xb47c48);
            else
            {
                p.Box(11,13+y,2,11,0x403640); p.Box(20,13+y,2,11,0x403640);
                p.Box(15,13+y,2,9,0xc0ad76);
            }
            int neck=y+(undead?-3+step:0)-(heavy?3:0);
            if(separateArms)
            {
                neck+=role switch {3=>-2,4=>1,5=>-2,6=>2,7=>-1,_=>-3};
                if(role==4)
                {
                    p.Oval(16,21+y,14,9,ink);
                    p.Oval(16,21+y,13,8,0x94413e);
                }
                if(role==5)p.Line(9,24,7,5,0x355978,4);
                if(role==8)
                {
                    p.Oval(8,19,8,9,ink);
                    p.Oval(8,19,7,8,0x834951);
                    p.Line(2,20,8,3,0xcd9254,2);
                }
            }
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
            if(role==3)
            {
                p.Frame(x-11,36+neck,23,9,0xc04337,ink,0xff8152);
                p.Box(x-8,37+neck,20,2,0xfeba50);
                p.Frame(12,13+y,10,5,0xffe6ae);
            }
            if(role==4)
            {
                p.Frame(8,8+y,16,15,0xf7dcc3,ink,0xfff9df);
                p.Line(11,17+y,6,-5,0x972d36,2);
                p.Box(17,10+y,2,6,0xc34642);
                p.Frame(x-10,37+neck,21,8,0xe4d1bf,ink,0xffffff);
                p.Line(x-6,37+neck,3,5,0x952930,2);
            }
            if(role==5)
            {
                p.Frame(x-11,36+neck,22,8,0x295a6f,ink,0x68a4bd);
                p.Line(10,21+y,12,-8,0xf9cf55,3);
                p.Box(10,13+y,12,2,0x2d5157);
            }
            if(role==6)
            {
                p.Box(12,13+y,9,8,0xeee9dd);
                p.Line(16,20+y,-2,-8,0xa23339,3);
                if(!back)
                {
                    p.Box(x-8,32+neck,19,1,ink);
                    for(int i=side?1:-1;i<=1;i+=2)
                    {
                        p.Frame(x+5*i-4,28+neck,9,7,0x395261);
                        p.Box(x+5*i,30+neck,2,3,0xffcf77);
                    }
                }
            }
            if(role==7)
            {
                p.Oval(x,37+neck,11,8,ink);
                p.Oval(x,37+neck,10,7,0xe88d21);
                p.Frame(x-12,34+neck,24,4,0xffc549);
                p.Frame(x-3,36+neck,7,7,0xfffab5);
                p.Box(9,14+y,14,2,0xf2bc48);
            }
            if(role==8)
            {
                p.Oval(x,35+neck,12,12,ink);
                p.Oval(x,35+neck,11,11,0x704364);
                p.Oval(x+(side?4:0),32+neck,8,7,back?0x57344d:ink);
                if(!back) for(int j=0;j<2;j++) p.Box(x-5+j*8+(side?5:0),31+neck,3,3,0xffbe29);
                p.Frame(4,11+y,9,11,0x392937,ink,0xba9456);
                for(int j=0;j<3;j++)p.Box(5+j*3,12+y,1,9,0xbda270);
            }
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
                p.Frame(5,14+y,22,5,0xaa2d4d,ink,0xf96854);
                p.Box(8,12+y,16,2,0x6a313f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                if(separateArms || role==9 || (side&&i<0)) continue;
                int a=side?16:16+i*(width+2), b=20+y;
                int handX=side?Mathf.Clamp(a+(undead?7:0)-step*5+reach*7,4,28):a+i*reach;
                int handY=b-(undead?5:8)+step*i*(undead?2:4)+reach*(back?6:side?5:-4);
                if(heavy)
                {
                    a=side?14:16+10*i;
                    handX=side?(airborne?27:reach<0?8:21):16+11*i;
                    handY=airborne?19:reach<0?6:11+step*i;
                    p.Oval(a,b,6,6,ink);p.Oval(a,b,5,5,coat);
                    p.Line(a-5,b-5,handX-a,handY-b,ink,11);
                    p.Line(a-4,b-4,handX-a,handY-b,0x8e433b,9);
                    p.Frame(handX-5,handY-5,11,11,skin,ink,shade);
                    p.Box(handX-3,handY-3,6,2,0x496450);
                    continue;
                }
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
            return p;
        }
    }

    internal sealed class CityCombatFigure : MonoBehaviour
    {
        private SpriteRenderer face, tool, shadow, impact;
        private ShootingEnemy shooter;
        private JumpingEnemy jumper;
        private int role;
        internal CityHeavyBoss DepthBoss { private get; set; }
        private int frontOrder;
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
        private CityHandPose hands;
        private SpriteRenderer dust,trim;
        private bool wasRolling;
        private float dustAt=-1;
        private Vector3 dustPoint;
        internal CityHandPose Hands => hands;
        internal SpriteRenderer Tool => tool;
        internal SpriteRenderer Face => face;
        internal void ApplyPoseNow() => LateUpdate();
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
            face=Layer("CITY Body",zone<0?10:0);
            frontOrder=face.sortingOrder;
            if(weapon!=null || jumper!=null) { dust=Layer("CITY Dust",-1); dust.enabled=false; }
            shadow=Layer("CITY Shadow",-2);
            shadow.sprite=CityIcons.Get("Shadow");
            shadow.transform.localPosition=Vector3.down*.54f;
            shadow.transform.localScale=jumper!=null?new Vector3(1.8f,.64f,1):new Vector3(1.35f,.48f,1);
            impact=Layer("CITY Impact",5);
            impact.sprite=CityIcons.Get("Spark");
            impact.enabled=false;
            if(shooter!=null) tool=Layer("CITY Hand",1);
            if(weapon!=null)
            {
                tool=Layer("CITY Hand",1);
                trim=Layer("CITY Module",2);
                trim.transform.SetParent(tool.transform,false);
                trim.sprite=CityActorArt.Solid;
                trim.transform.localScale=new Vector3(.115f,.055f,1);
                trim.transform.localPosition=Vector3.left*.21f;
                hands=new CityHandPose(Layer("Grip",1),Layer("Support",1),Layer("Sweep",1));
                weapon.Struck+=Strike;
                weapon.GripChanged+=GripChanged;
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
            if(weapon!=null)
            {
                weapon.Struck-=Strike;
                weapon.GripChanged-=GripChanged;
            }
            if(health!=null) health.DamageApplied-=Hurt;
        }
        private void GripChanged(CityFamily _) => hands?.ResetPose();
        private void Hurt(DamageResult damage)
        {
            if(!damage.Applied) return;
            hurtUntil=Time.time+.16f;
            recoil=damage.HealthLost+damage.ArmorLost>=15 ? .16f : .055f;
            push=target!=null?((Vector2)(transform.position-target.position)).normalized:
                weapon!=null?-weapon.AimDirection:Vector2.zero;
        }
        private void Shot(WeaponController who,Vector2 _) { if(who==weapon) { hands.Contact(who); actionUntil=Time.time+.14f; } }
        private void Strike() { hands.Contact(weapon); actionUntil=Time.time+.24f; }

        private void LateUpdate()
        {
            if(face==null) return;
            // Both actors' paths are anchored at ground contact, not the sprite centre or gun.
            if (district<0) {
                var bossArt=DepthBoss!=null && DepthBoss.isActiveAndEnabled ? DepthBoss.Portrait : null;
                Vector3 p=transform.position;
                bool behind=bossArt!=null && bossArt.enabled &&
                    p.y>DepthBoss.transform.position.y+.025f &&
                    Mathf.Abs(p.x-bossArt.bounds.center.x)<bossArt.bounds.extents.x+.75f &&
                    p.y < bossArt.bounds.max.y+1f;
                face.sortingOrder=behind ? bossArt.sortingOrder-6 : frontOrder;
            }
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
            else if(attack || weapon!=null && aim.sqrMagnitude>.001f) direction=CityFigure.Face(aim);
            else if(delta.sqrMagnitude>.000001f) direction=CityFigure.Face(delta);
            bool walking=t<movingUntil&&!dead&&!rolling;
            int phase=(int)(stride*5)%6;
            int step=!walking?0:district<0?(phase%3==0?0:phase<3?1:-1):phase<3?1:phase==4?-1:0;
            bool flying=jumper!=null && jumper.Phase==JumpingEnemy.AttackPhase.Dash;
            float recovery=jumper!=null?jumper.RestElapsed:-1;
            if(flying || (warn && jumper!=null)) direction=CityFigure.Face(jumper.DashDirection);
            int pose=flying?3:recovery>=0 && recovery<.18f?-2:recovery>=.18f && recovery<.38f?-1:
                prepare || (warn && jumper!=null)?-1:attack&&!dead?1:0;
            float roll=rolling?Mathf.Clamp01((PlayerDodgeController.Cooldown-dodge.CooldownRemaining)/PlayerDodgeController.Duration):0;
            face.sprite=rolling?CityFigure.Roll(Mathf.Min(6,(int)(roll*7)),direction):
                CityFigure.Draw(district,direction,flying||recovery>=0||warn?0:step,pose,weapon!=null&&!dead?9:role);
            if(dust!=null)
            {
                if(rolling && !wasRolling) {dustAt=t; dustPoint=pos+Vector2.down*.43f;}
                wasRolling=rolling;
                float age=jumper!=null?recovery:t-dustAt;
                dust.enabled=!dead && age>=0 && age<.27f;
                if(dust.enabled)
                {
                    dust.sprite=CityFigure.Dust(age/.27f,jumper!=null);
                    dust.color=new Color(1,1,1,1-age/.27f);
                    dust.transform.position=jumper!=null?transform.position:dustPoint;
                    dust.transform.localScale=Vector3.one*((jumper!=null?3:1.26f)/transform.lossyScale.x);
                }
            }
            face.flipX=direction<0;
            face.enabled=district<0 || !dead;
            float hit=Mathf.Clamp01((hurtUntil-t)/.16f);
            float sway=district<0?step*2:step*5+3*Mathf.Sin(t*2.7f+GetInstanceID()%31);
            float lean=prepare?-12:swing?15:flying?Mathf.Lerp(9,24,jumper.Flight):
                jumper!=null && warn?12:recovery>=0?Mathf.Lerp(16,0,recovery/JumpingEnemy.RestTime):sway;
            face.color=Color.Lerp(warn?new Color(1,.86f,.22f):Color.white,new Color(1,.3f,.23f),hit);
            face.transform.localRotation=Quaternion.Euler(0,0,(direction<0?1:-1)*(fall*90+hit*15+(rolling||dead?0:lean)));
            face.transform.localScale=Vector3.one*ArtScale;
            // The first opaque row is 23 pixels below the centre at 32 pixels per unit.
            float lift=.14f+23f/32*(ArtScale-1);
            if(flying)lift+=1.55f*Mathf.Sin(Mathf.PI*jumper.Flight);
            Vector3 offset=(Vector3)push*(recoil*Mathf.Sin(hit*Mathf.PI));
            face.transform.localPosition=offset+Vector3.up*(rolling ? lift : Mathf.Lerp(lift+.018f*Mathf.Sin(t*4),-.24f,fall));
            // Depth within the same sorting order follows the ground contact, even in flight.
            var local=face.transform.localPosition;
            local.z=Mathf.Clamp(pos.y*.001f,-.2f,.2f);
            face.transform.localPosition=local;
            shadow.enabled=face.enabled;
            impact.sortingOrder=face.sortingOrder+3;
            impact.enabled=hit>.45f;
            impact.transform.localPosition=face.transform.localPosition-(Vector3)push*.35f;
            impact.transform.localScale=Vector3.one*(1.12f-hit*.65f);
            if(tool==null) return;
            tool.enabled=!dead&&!rolling;
            bool knife=weapon!=null && weapon.State.IsMelee;
            tool.sprite=weapon!=null?CityIcons.Get(weapon.Icon,weapon.Loadout?[weapon.ActiveFamily]??CityTier.I):CityIcons.Get("Gun");
            if(trim!=null)
            {
                trim.enabled=tool.enabled && weapon.Effective.Module!=CityModule.Standard;
                trim.color=weapon.Module switch
                {
                    CityModule.Fire=>Color.red, CityModule.Toxic=>Color.green, CityModule.Piercing=>Color.cyan,_=>Color.yellow
                };
            }
            float angle=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
            tool.transform.localRotation=Quaternion.Euler(0,0,angle);
            tool.flipY=aim.x<0;
            tool.transform.localScale=Vector3.one*((weapon!=null && weapon.Icon is not ("Knife" or "Gun"))?.9f:.64f)*ArtScale;
            tool.transform.localPosition=offset+tool.transform.localRotation*Vector3.right*(attack && !knife ? .54f : .68f);
            tool.sortingOrder=face.sortingOrder+(aim.y>.65f?-2:1);
            hands?.Apply(weapon,tool,offset,dead||rolling,
                dead?CityHandAction.Dead:rolling?CityHandAction.Dodging:CityHandAction.Blocked,t<movingUntil);
            if(hands!=null && hands.SweepRenderer.enabled && face.sortingOrder!=frontOrder) hands.SweepRenderer.sortingOrder=face.sortingOrder-2;
            if(trim!=null) trim.sortingOrder=tool.sortingOrder+1;
            if(tool.enabled && weapon!=null && weapon.Family!=CityFirearm.Bow && attack && !knife && actionUntil-t>.065f && hit==0)
            {
                impact.enabled=true;
                impact.sortingOrder=tool.sortingOrder+2;
                impact.transform.localPosition=hands.Muzzle;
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
