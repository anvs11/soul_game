using Game.UI;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private readonly CityLimb[] arms=new CityLimb[2];
        private readonly SpriteRenderer[] fists=new SpriteRenderer[2], flashes=new SpriteRenderer[2];
        private float saluteUntil, muzzleTime=-10;
        internal float ProductionScale=>district==0?OfficerRig.PortraitScale:district==1?1.3f:1f;

        private void HideArms()
        {
            officer?.Hide();
            for(int i=0;i<2;i++)
            {
                arms[i]?.Hide();
                if(fists[i]!=null)fists[i].enabled=false;
                if(flashes[i]!=null)flashes[i].enabled=false;
            }
        }

        private void Hold(int i,Vector2 wrist,float width,float shoulderSpan,int color,int order=4)
        {
            var fist=fists[i]??=CityLimb.Part(portrait,"Grip",0x849060);
            bool ice=district==1;
            fist.sprite=CityLimb.Piece(2,ice?0x859d9c:0x756050);
            arms[i]??=new CityLimb(portrait,color,ice?0x7295a6:0x58596b);
            int side=i==0?-1:1;
            Vector2 shoulder=(Vector2)portrait.transform.localPosition+(Vector2)(portrait.transform.localRotation*new Vector3(side*shoulderSpan,.11f));
            arms[i].Pose(shoulder,wrist,new Vector2(side*.32f,-.5f),width,order);
            fist.sortingOrder=order+2;
            fist.transform.localPosition=wrist;
            fist.transform.localScale=Vector3.one*width*1.08f;
            fist.flipX=i==1;
            fist.transform.localRotation=Quaternion.Euler(0,0,Mathf.Clamp((wrist.y-arms[i].Elbow.y)*42,-42,42)*-side);
            fist.enabled=true;
        }

        private void Flash(int i,Vector2 tip,float size)
        {
            var f=flashes[i]??=CreateMarker("CITY muzzle",Color.white);
            f.sprite=CityIcons.Get("Spark");
            f.sortingOrder=6;
            f.enabled=district==0?policeShots[i].Fired && clock-policeShots[i].At<.055f:clock-muzzleTime<.055f;
            f.transform.localPosition=tip;
            f.transform.localScale=Vector3.one*size;
            f.color=new Color(1,.72f,.24f);
        }

        private static Sprite frozenBill;
        private static Sprite FrozenMarlin()
        {
            if(frozenBill!=null)return frozenBill;
            var p=new CityPixels(64,64);
            const int ink=0x141d35,blue=0x488abe,sea=0x265077,white=0xeaffff;
            for(int side=-1;side<=1;side+=2)
            {
                p.Line(1,30+side*11,12,-side*11,ink,4);
                p.Line(2,31+side*11,11,-side*11,blue,2);
                p.Line(16,31,9,side*9,sea,3);
            }
            for(int j=0;j<7;j++)
                p.Line(16+3*j,36,4,5+j%3,ink,3);
            p.Line(10,30,51,0,ink,4);
            p.Line(12,32,49,0,white);
            p.Oval(29,32,18,8,ink);
            p.Oval(29,32,16,7,sea);
            p.Oval(30,31,15,5,blue);
            p.Oval(30,29,14,2,white);
            for(int j=0;j<5;j++)
            {
                p.Line(20+3*j,32,2,4,0x82e0ff,2);
                p.Line(22+3*j,27,0,-(j%3+2),0x92e6ff,2);
            }
            p.Line(33,31,-8,-6,sea,2);
            p.Oval(40,34,3,3,ink);p.Box(39,34,2,2,white);
            p.Line(36,31,-2,4,white);
            return frozenBill=p.Unit("Frozen marlin");
        }

        private void PoseBlade(bool giant)
        {
            if(heldMelee==null || !heldMelee.enabled){HideArms();return;}
            var blade=heldMelee.transform;
            Vector2 dir=blade.right;
            float side=dir.x<0?-1:1;
            float lead=Mathf.Clamp(dir.x*2.7f,-1,1);
            float drop=Mathf.Clamp01(-dir.y*2-1);
            float radius=giant?3.25f:2.5f;
            float wind=phase==Phase.Windup?Mathf.Clamp01((actionAt-clock)/(giant?.85f:.45f)):0;
            bool stab=!giant && strikes==2 && phase==Phase.Windup;
            bool cast=phase is Phase.IceVolley or Phase.FishVolley;
            if(!giant)heldMelee.sprite=FrozenMarlin();
            if(cast)
            {
                blade.localRotation=Quaternion.Euler(0,0,side*62);
                dir=blade.right;
            }
            float swing=phase==Phase.Windup?1:0;
            Vector2 center=portrait.transform.localPosition;
            float heave=stab?Mathf.Lerp(-8,9,wind):lead*(swing>0?8:3);
            portrait.transform.localRotation=Quaternion.Euler(0,0,-heave);
            var baseGrip=center+new Vector2(lead*(giant?.74f:.57f)*(1-swing)+
                drop*(giant?1.1f:.82f)*(1-Mathf.Abs(lead))*(1-swing),
                cast?.13f:Mathf.Lerp(-.21f,.16f,drop));
            float extension=stab?Mathf.Pow(1-wind,3):0;
            Vector2 grip=baseGrip+dir*(.26f+.18f*swing+extension*.74f);
            float length=giant?3.15f:2.56f;
            // Keep the circular sweep within the telegraph while retaining the tail pivot.
            if(swing>0 && !stab)
            {
                var tip=grip+dir*length*.77f;
                grip-=tip-Vector2.ClampMagnitude(tip,radius);
            }
            blade.localPosition=grip+(giant?.37f:.295f)*length*dir;
            blade.localScale=Vector3.one*length;
            heldMelee.flipY=side<0;
            heldMelee.sortingOrder=5;
            int order=heldMelee.sortingOrder-1;
            for(int i=0;i<2;i++)
            {
                float along=(i==0?-1:1)*(giant?.28f:.19f);
                Hold(i,grip+dir*along,giant?.65f:.49f,giant?1.12f:.67f,giant?0x80423d:0x5883ad,order);
            }
        }

        private OfficerRig officer;

        private void PoseOfficer(bool roll,int step)
        {
            if(roll) { HideArms(); return; }
            officer ??= new OfficerRig(portrait);
            Vector2 direction = phase == Phase.Spin ? (Vector2)(Quaternion.Euler(0,0,SpinDegrees)*Vector3.right) :
                phase == Phase.Windup ? aim : FacingHero();
            bool reload = phase == Phase.PoliceReload;
            bool flash=policeShots[0].Fired && clock-policeShots[0].At<.055f ||
                       policeShots[1].Fired && clock-policeShots[1].At<.055f;
            officer.Draw(direction, flash || phase is Phase.StreetBurst or Phase.Spin, step,
                0, reload && !flash ? 1-(actionAt-clock)/CityBossTuning.PoliceReload : -1,
                Mathf.Clamp01((saluteUntil-clock)/.46f),policeShots,clock);
            for(int i=0;i<2;i++)
            {
                var arm=officer.Hands[i];
                Flash(i,transform.InverseTransformPoint(arm.Muzzle),.65f);
                flashes[i].transform.rotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,arm.Barrel));
            }
        }
    }
}
