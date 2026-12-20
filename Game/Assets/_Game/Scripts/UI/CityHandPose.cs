using Game.Combat;
using UnityEngine;

namespace Game.UI
{
    internal enum CityGrip
    {
        KnifeOneHand,
        KatanaTwoHand,
        HammerTwoHand,
        PistolExtended,
        SubmachineGunTwoHand,
        CarbineShoulder,
        RifleTwoHand,
        ShotgunTwoHand,
        BowDraw
    }

    internal enum CityHandAction
    {
        Idle,
        Moving,
        Firing,
        Reloading,
        Melee,
        BowDraw,
        Blocked,
        Dodging,
        Switching,
        Dead
    }

    // Pure presentation. Only an accepted action in WeaponController starts a contact pose.
    internal sealed class CityHandPose
    {
        private readonly SpriteRenderer first,second,trail;
        private static readonly Sprite[] Draws=new Sprite[24], Sweeps=new Sprite[4];
        private readonly CityLimb firing, supportArm;
        private readonly SpriteRenderer magazine;
        internal Vector2 Muzzle {get; private set;}
        internal Vector2 Elbow=>firing.Elbow;

        private void HideLimbs()
        {
            firing.Hide();
            supportArm.Hide();
            magazine.enabled=false;
        }
        private string active;
        private float at=-10;
        private Vector2 locked;

        internal CityGrip Grip { get; private set; } = CityGrip.KnifeOneHand;
        internal CityHandAction Action { get; private set; } = CityHandAction.Idle;
        internal Vector2 Aim { get; private set; } = Vector2.down;
        internal Vector2 ShoulderAnchor { get; private set; }
        internal Vector2 SupportAnchor { get; private set; }
        internal Vector2 MainWrist { get; private set; }
        internal Vector2 SupportWrist { get; private set; }
        internal float Recoil01 { get; private set; }
        internal float Reach { get; private set; }
        internal bool Visible { get; private set; }
        internal bool HasSupport => second != null && second.enabled;
        internal SpriteRenderer MainHand => first;
        internal SpriteRenderer SupportHand => second;
        internal SpriteRenderer SweepRenderer => trail;
        internal string ActiveIcon => active;
        internal int ResetCount { get; private set; }

        internal CityHandPose(SpriteRenderer a,SpriteRenderer b,SpriteRenderer fx)
        {
            first=a; second=b; trail=fx;
            firing=new CityLimb(a,0x297967,0x654032);
            supportArm=new CityLimb(a,0x20564e,0x50342e);
            magazine=CityLimb.Part(a,"Reload",0x586579);
            first.sprite=CityLimb.Piece(2,0xdf955f);
            second.sprite=CityLimb.Piece(2,0xc17a54);
            first.transform.localScale=second.transform.localScale=Vector3.one*.2f;
        }

        internal static CityGrip GripFor(CityFamily family) => family switch
        {
            CityFamily.Knife => CityGrip.KnifeOneHand,
            CityFamily.Katana => CityGrip.KatanaTwoHand,
            CityFamily.Hammer => CityGrip.HammerTwoHand,
            CityFamily.Pistol => CityGrip.PistolExtended,
            CityFamily.SubmachineGun => CityGrip.SubmachineGunTwoHand,
            CityFamily.Carbine => CityGrip.CarbineShoulder,
            CityFamily.Rifle => CityGrip.RifleTwoHand,
            CityFamily.Shotgun => CityGrip.ShotgunTwoHand,
            CityFamily.Bow => CityGrip.BowDraw,
            _ => CityGrip.KnifeOneHand
        };

        internal static bool UsesSupportHand(CityGrip grip) =>
            grip is CityGrip.KatanaTwoHand or CityGrip.HammerTwoHand or CityGrip.SubmachineGunTwoHand
                or CityGrip.CarbineShoulder or CityGrip.RifleTwoHand or CityGrip.ShotgunTwoHand or CityGrip.BowDraw;

        internal static float ShoulderBack(CityGrip grip) => grip switch
        {
            CityGrip.KnifeOneHand => .16f,
            CityGrip.KatanaTwoHand => .28f,
            CityGrip.HammerTwoHand => .30f,
            CityGrip.PistolExtended => .13f,
            CityGrip.SubmachineGunTwoHand => .22f,
            CityGrip.CarbineShoulder => .32f,
            CityGrip.RifleTwoHand => .30f,
            CityGrip.ShotgunTwoHand => .28f,
            CityGrip.BowDraw => .18f,
            _ => .2f
        };

        internal void Contact(WeaponController w)
        {
            if(w==null) return;
            active=w.Icon;
            at=Time.time;
            locked=w.AimDirection;
        }

        internal void ResetPose()
        {
            ResetCount++;
            HideLimbs();
            active=null;
            at=-10;
            locked=default;
            first.enabled=second.enabled=trail.enabled=false;
            Visible=false;
            Recoil01=0;
            Action=CityHandAction.Switching;
        }

        internal void ClearContact()
        {
            active=null;
            at=-10;
            locked=default;
        }

        private void Block(CityHandAction action)
        {
            first.enabled=second.enabled=trail.enabled=false;
            Visible=false;
            Recoil01=0;
            Action=action;
            HideLimbs();
        }

        internal void Apply(WeaponController w,SpriteRenderer item,Vector3 offset,
            bool blocked=false,CityHandAction blockedAction=CityHandAction.Blocked,bool moving=false)
        {
            if(first==null || second==null || trail==null || item==null) return;
            first.enabled=second.enabled=trail.enabled=false;
            if(blocked || !item.enabled || w==null)
            {
                Block(blocked ? blockedAction : CityHandAction.Idle);
                return;
            }
            if(active!=w.Icon) at=-10;
            bool melee=w.State.IsMelee,bow=!melee && w.Family==CityFirearm.Bow;
            float age=Time.time-at, reload=w.State.ReloadFraction;
            Vector2 aim=age<.13f?locked:w.AimDirection;
            if(aim.sqrMagnitude<.0001f) aim=Vector2.down;
            Aim=aim;
            float sign=aim.x<0?-1:1;
            float angle=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
            float reach=w.ActiveFamily switch
            {
                CityFamily.Knife=>.71f,CityFamily.Katana=>.79f,CityFamily.Hammer=>.76f,
                CityFamily.Pistol=>.64f,CityFamily.SubmachineGun=>.58f,CityFamily.Shotgun=>.65f,
                CityFamily.Carbine=>.61f,_=>.63f
            };
            Grip=GripFor(w.ActiveFamily);
            Recoil01=0;
            Action=CityHandAction.Idle;
            bool reloading=reload>0 || w.State.IsReloading;
            if(melee)
            {
                bool hammer=w.Blade==CityBlade.Hammer,katana=w.Blade==CityBlade.Katana;
                float progress=Mathf.Clamp01(age/(hammer?.34f:katana?.18f:.16f));
                if(w.Windup>0) angle+=sign*Mathf.Lerp(122,18,Mathf.Pow(w.Windup/w.Effective.Charge,2));
                else if(progress<1)
                {
                    float arc=hammer?-54:katana?(w.Combo==3?-100:w.Combo==2?72:-72):-35;
                    angle+=sign*arc*Mathf.Sin(progress*Mathf.PI);
                    reach+=(hammer?.24f:.15f)*(1-progress);
                    angle+=sign*Mathf.Lerp(hammer?21:katana?33:15,0,Mathf.SmoothStep(0,1,progress*3));
                    trail.enabled=true;
                    trail.sprite=Sweep(Mathf.Min(3,(int)(progress*4)));
                    trail.transform.localPosition=offset;
                    trail.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
                    trail.transform.localScale=Vector3.one*(hammer?2.45f:katana?2.6f:1.9f);
                    trail.sortingOrder=8;
                    trail.color=hammer?new Color(1,.7f,.32f):w.Combo==3?new Color(1,.28f,.22f):Color.white;
                }
                Action=(w.Windup>0 || progress<1)?CityHandAction.Melee:CityHandAction.Idle;
            }
            else if(bow)
            {
                item.sprite=Draw(w.DrawStrength,age<.13f || w.State.Magazine==0,w.Loadout?[CityFamily.Bow]??CityTier.I);
                reach=.63f+.08f*w.DrawStrength;
                Action=reloading?CityHandAction.Reloading:
                    (w.DrawStrength>0 || age<.13f)?CityHandAction.BowDraw:CityHandAction.Idle;
            }
            else
            {
                float kick=Mathf.Clamp01(1-age/.14f);
                float weight=w.Family switch
                {
                    CityFirearm.Shotgun=>1.6f, CityFirearm.Carbine=>1.22f,
                    CityFirearm.SubmachineGun=>.48f, CityFirearm.Rifle=>.75f,_=>1
                };
                float dip=Mathf.Sin(reload*Mathf.PI);
                angle+=sign*(kick*12*weight-51*dip);
                reach-=.14f*kick*weight+.22f*dip;
                Recoil01=kick*weight;
                Action=reloading?CityHandAction.Reloading:
                    (age<.14f && age>=0f && kick>.01f)?CityHandAction.Firing:CityHandAction.Idle;
            }
            if(Action==CityHandAction.Idle && moving) Action=CityHandAction.Moving;
            Reach=reach;
            var rotation=Quaternion.Euler(0,0,angle);
            item.transform.localRotation=rotation;
            // Pass vertical shots beside the head. Smoothly move to the near shoulder.
            float high=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,1,aim.y));
            float cross=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.60f,-.04f,aim.x));
            float arcLift=4*cross*(1-cross);
            Vector3 socket=offset+new Vector3(high*Mathf.Lerp(-.32f,.59f,cross),
                .12f+high*(.18f+.49f*arcLift),0);
            float low=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,1,-aim.y));
            socket+=new Vector3(.38f*low,.18f*low,0);
            if(melee && w.Windup>0) socket+=Vector3.up*.39f;
            item.transform.localPosition=socket+rotation*Vector3.right*reach;
            float size=item.transform.localScale.x;
            float tip=w.Family==CityFirearm.SubmachineGun?.33f:.48f;
            Muzzle=item.transform.localPosition+rotation*new Vector3(size*tip,
                bow||melee?0:w.Family==CityFirearm.Pistol?.1f*sign:0,0);
            first.enabled=true;
            bool support=bow || UsesSupportHand(Grip) || (Grip==CityGrip.PistolExtended && reloading);
            second.enabled=support;
            first.sortingLayerID=second.sortingLayerID=trail.sortingLayerID=item.sortingLayerID;
            first.sortingOrder=second.sortingOrder=item.sortingOrder+1;
            first.flipX=second.flipX=aim.x<0;
            first.transform.localScale=second.transform.localScale=Vector3.one*.265f;
            float curl=Mathf.Asin(Mathf.Clamp(aim.y,-1,1))*Mathf.Rad2Deg*sign;
            first.transform.localRotation=Quaternion.Euler(0,0,curl*.44f+sign*Recoil01*13);
            second.transform.localRotation=Quaternion.Euler(0,0,curl*.32f);
            Vector3 itemPos=item.transform.localPosition;
            // Pixel anchors relative to the centre of the authored sprite.
            float mainAlong=size*(Grip switch
            {
                CityGrip.BowDraw=>5.5f/32,
                CityGrip.KatanaTwoHand=>-9.75f/24,
                CityGrip.HammerTwoHand=>-9/24f,
                CityGrip.KnifeOneHand=>-6/24f,
                CityGrip.PistolExtended=>-3.5f/24,
                _=>-5.5f/24
            });
            float mainLateral=melee||bow?0f:-size*3.5f/24*sign;
            float feed=reloading&&!bow?Mathf.Sin(reload*Mathf.PI):0;
            float pump=w.Family==CityFirearm.Shotgun ? .12f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((age-.08f)/.32f)):0;
            float stringX=age<.13f||w.State.Magazine==0?13:13-3*Mathf.RoundToInt(w.DrawStrength*4);
            float supportAlong=bow?size*(stringX-15.5f)/32:melee?
                (w.Blade==CityBlade.Hammer?mainAlong+size*(4.25f/24):-.233f):Mathf.Lerp(
                    (w.Family==CityFirearm.SubmachineGun?.145f:.207f)-pump,.015f,feed);
            float supportLateral=melee||bow?0:-(.044f+.32f*feed)*sign;
            first.transform.localPosition=itemPos+rotation*new Vector3(mainAlong,mainLateral,0);
            second.transform.localPosition=itemPos+rotation*new Vector3(supportAlong,supportLateral,0);
            MainWrist=first.transform.localPosition;
            SupportWrist=second.transform.localPosition;
            Vector2 root=(Vector2)offset+Vector2.up*.15f;
            Vector2 span=new Vector2(.27f*(1-Mathf.Abs(aim.x)),.045f*aim.x);
            ShoulderAnchor=root+span;
            SupportAnchor=root-span;
            firing.Pose(ShoulderAnchor,MainWrist,new Vector2(.11f,-.21f),.285f,item.sortingOrder-1);
            if(!support)
                second.transform.localPosition=SupportAnchor+new Vector2(-.06f,-.32f);
            if(Grip==CityGrip.KnifeOneHand && Mathf.Abs(aim.y)<.38f) supportArm.Hide();
            else supportArm.Pose(SupportAnchor,second.transform.localPosition,new Vector2(-.11f,-.15f),.26f,item.sortingOrder-1);
            magazine.enabled=feed>.12f;
            if(magazine.enabled)
            {
                magazine.transform.localRotation=rotation;
                magazine.transform.localPosition=second.transform.localPosition+rotation*Vector3.up*(.08f*sign);
                magazine.transform.localScale=new Vector3(.12f,.29f,1);
                magazine.sortingOrder=item.sortingOrder;
                magazine.color=w.Family==CityFirearm.Shotgun?new Color(1,.38f,.19f):Color.white;
            }
            Visible=true;
        }

        private static Sprite Draw(float pull,bool empty,CityTier tier)
        {
            int k=empty?5:Mathf.RoundToInt(pull*4);
            int key=k+6*(int)tier;
            if(Draws[key]!=null)return Draws[key];
            var p=new CityPixels(32,32);
            int x=empty?13:13-k*3;
            for(int i=-1;i<=1;i+=2)
            {
                p.Line(x,16,13-x,14*i,0xffedb5);
                p.Line(12,15+14*i,8,-11*i,0x1c1422,3);
                p.Line(13,16+14*i,8,-11*i,0xc17a40);
            }
            p.Frame(19,12,5,9,0x834333,0x1c1422,0xfbc45d);
            if(!empty)
            {
                p.Line(x,16,30-x,0,0xffcf82);
                for(int i=-1;i<=1;i+=2)p.Line(30,16,-3,i*2,0xe5f2ff);
            }
            if(tier!=CityTier.I)
            {
                p.Box(20,13,2,6,0xffd468);
                for(int i=-1;i<=1;i+=2)
                    if(tier==CityTier.A)p.Frame(11,14+13*i,6,4,0x74e7d2);
                    else if(tier==CityTier.B)p.Line(15,15+10*i,5,-6*i,0xff9461,3);
            }
            return Draws[key]=p.Unit("CITY draw "+key);
        }
        private static Sprite Sweep(int k)
        {
            if(Sweeps[k]!=null)return Sweeps[k];
            var p=new CityPixels(64,64);
            for(int i=0;i<80;i++)
            {
                float a=(i-40-k*10)*.025f;
                p.Box(32+Mathf.RoundToInt(28*Mathf.Cos(a)),32+Mathf.RoundToInt(28*Mathf.Sin(a)),1+i/36,1+i/36,0xffefd7);
            }
            return Sweeps[k]=p.Unit("CITY contact "+k);
        }
    }
}
