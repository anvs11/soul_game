using Game.UI;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private readonly CityLimb[] arms=new CityLimb[2];
        private readonly SpriteRenderer[] fists=new SpriteRenderer[2], flashes=new SpriteRenderer[2];
        private float saluteUntil, muzzleTime=-10;
        internal float ProductionScale=>district==0?1.2f:district==1?1.3f:1f;

        private void HideArms()
        {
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
            arms[i]??=new CityLimb(portrait,color,0x646148);
            int side=i==0?-1:1;
            Vector2 shoulder=(Vector2)portrait.transform.localPosition+new Vector2(side*shoulderSpan,.11f);
            arms[i].Pose(shoulder,wrist,new Vector2(side*.32f,-.5f),width,order);
            fist.sortingOrder=order+2;
            fist.transform.localPosition=wrist;
            fist.transform.localScale=Vector3.one*width*.85f;
            fist.enabled=true;
        }

        private void Flash(int i,Vector2 tip,float size)
        {
            var f=flashes[i]??=CreateMarker("CITY muzzle",Color.white);
            f.sprite=CityIcons.Get("Spark");
            f.sortingOrder=6;
            f.enabled=clock-muzzleTime<.055f;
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
            var baseGrip=center+new Vector2(side*(giant?.74f:.57f)*(1-swing),cast?.13f:-.21f);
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
            heldMelee.sortingOrder=dir.y>.7f?1:5;
            int order=heldMelee.sortingOrder-1;
            for(int i=0;i<2;i++)
            {
                float along=(i==0?-1:1)*side*(giant?.28f:.19f);
                Hold(i,grip+dir*along,giant?.57f:.42f,giant?1.12f:.67f,giant?0x80423d:0x5883ad,order);
            }
        }

        private void PoseOfficer(bool roll,int step)
        {
            HideArms();
            if(roll)
            {
                foreach(var gun in guns) if(gun!=null)gun.enabled=false;
                return;
            }
            DrawGuns();
            for(int i=0;i<2;i++)
            {
                var gun=guns[i];
                int side=i==0?-1:1;
                float kick=Mathf.Clamp01(1-(clock-muzzleTime)/(.105f+i*.022f));
                bool reload=phase==Phase.PoliceReload;
                float lift=reload?.35f*Mathf.Sin(7*(actionAt-clock)+i*2):0;
                float call=i==1 && clock<saluteUntil?Mathf.Sin((saluteUntil-clock)*Mathf.PI/.46f):0;
                var axis=gun.transform.right;
                Vector3 center=portrait.transform.localPosition;
                Vector3 anchor=center+new Vector3(side*.89f,-.25f+lift+.06f*step*side+call*.65f,0);
                if(phase is Phase.StreetBurst or Phase.Spin)
                    anchor=center*.51f+new Vector3(side*.15f,0,0)+gun.transform.up*(side*.63f);
                gun.transform.localPosition=anchor+axis*((reload?.27f:.52f)-kick*.18f);
                gun.transform.Rotate(0,0,(gun.flipY?-1:1)*(kick*19+call*70+lift*65));
                gun.transform.localScale=Vector3.one*.97f;
                Hold(i,gun.transform.localPosition-gun.transform.right*.24f-gun.transform.up*(gun.flipY?-.10f:.10f),.48f,1f,0x455679);
                Flash(i,gun.transform.localPosition+gun.transform.right*.49f,.65f);
            }
        }
    }
}
