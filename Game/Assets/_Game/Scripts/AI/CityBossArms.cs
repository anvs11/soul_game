using Game.UI;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private readonly CityLimb[] arms=new CityLimb[2];
        private readonly SpriteRenderer[] fists=new SpriteRenderer[2], flashes=new SpriteRenderer[2];
        private float saluteUntil, muzzleTime=-10;
        internal float ProductionScale=>district==0?1.2f:1f;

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
