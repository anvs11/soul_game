using System.Collections.Generic;
using Game.UI;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private SpriteRenderer portrait;
        private Vector2 lastFoot;
        private float stride;
        // A coroutine may run between the physics tick and LateUpdate.
        private Phase renderedPhase;
        internal string ArtPhase => renderedPhase.ToString();
        internal SpriteRenderer Portrait => portrait;

        private void LateUpdate()
        {
            if(IsDead || !Skin.enabled)
            {
                if(portrait!=null) portrait.enabled=false;
                HideArms();
                return;
            }
            if(portrait==null)
            {
                Skin.forceRenderingOff=true;
                portrait=new GameObject("CITY Boss").AddComponent<SpriteRenderer>();
                portrait.transform.SetParent(transform,false);
                portrait.sortingOrder=3;
                if(district==3)
                    GetComponentInParent<Game.StreetMap.StreetMapScreen>()?.GetComponentInChildren<Game.StreetMap.SewerLighting>()?.Track(portrait);
                lastFoot=transform.position;
            }
            var foot=(Vector2)transform.position;
            float travel=Vector2.Distance(foot,lastFoot);
            lastFoot=foot;
            if(Time.timeScale==0 && portrait.sprite!=null) return;
            renderedPhase=phase;
            PresentWarning();
            stride+=travel*4;
            int step=travel>.001f ? Mathf.RoundToInt(Mathf.Sin(stride)) : 0;
            Vector2 look=phase==Phase.Spin?(Vector2)(Quaternion.Euler(0,0,SpinDegrees)*Vector2.right):
                phase is Phase.Windup or Phase.Roll?aim:Look;
            int face=look.y>.68f?2:look.y<-.68f?0:1;
            if(district==0)face=OfficerRig.Face(look);
            bool roll=phase==Phase.Roll || phase==Phase.AcidRoll && clock>=actionAt;
            float rotation=phase==Phase.Roll?1-(actionAt-clock)/.65f:
                (clock-actionAt)*CityBossTuning.PoliceSpeed*1.5f/CityBossTuning.PoliceRoll;
            float bob=Mathf.Abs(step)*.068f+Mathf.Sin(clock*4)*.022f;
            if(district==0 && travel>.001f)bob-=.075f*Mathf.Abs(Mathf.Cos(stride));
            portrait.enabled=true;
            portrait.flipX=look.x<0;
            portrait.transform.localPosition=Vector3.up*(roll?0:.53f+bob-(phase==Phase.Windup?.15f:0));
            portrait.transform.localRotation=Quaternion.Euler(0,0,roll?(look.x<0?1:-1)*360*rotation:0);
            portrait.transform.localScale=roll?new Vector3(.92f,.74f,1):
                district==0?OfficerRig.BodyScale:Vector3.one;
            bool raised=phase is Phase.PoliceReload or Phase.Reload ||
                (phase is Phase.IceVolley or Phase.FishVolley or Phase.Windup && actionAt-clock<.4f);
            if(district==3)
            {
                raised=phase is Phase.Absorb or Phase.Flood or Phase.VineWindup;
                portrait.color=Skin.color;
                if(!roll)step=Mathf.RoundToInt(Mathf.Sin(clock*(raised?10:4)));
                if(CoreOpen)
                {
                    float pulse=.5f+.5f*Mathf.Sin(clock*12);
                    nucleus.color=Color.Lerp(new Color(1,.35f,.08f),new Color(1,.98f,.48f),pulse);
                    nucleus.transform.localScale=Vector3.one*((.76f+.14f*pulse)/nucleus.sprite.bounds.size.x);
                }
            }
            portrait.sprite=HeavyFrames.Body(district,Stage,face,step,raised,roll);
            CityBossScaleStudy.ApplyScale(portrait,ProductionScale);
            CityBossScaleStudy.Apply(portrait);
            if(district==3 && CoreOpen)
            {
                nucleus.sprite=HeavyFrames.ExposedCore();
                nucleus.transform.localPosition=portrait.transform.localPosition-
                    Vector3.up*(17f/32*portrait.transform.localScale.y);
            }
            if(district is 1 or 2)ShowHeldMelee();
            if(district==0) PoseOfficer(roll,step);
            if(district==1) PoseBlade(false);
            if(district==2) PoseGiant();
            if(district==0 && phase==Phase.Windup && cue!=null)
                cue.color=new Color(1,.48f,.12f,.25f+.18f*Mathf.Clamp01(1-(actionAt-clock)/.7f));
        }
    }

    internal static partial class HeavyFrames
    {
        private static readonly Dictionary<int,Sprite> Cache=new();
        private const int Ink=0x110f1c, Steel=0x495674, Rim=0x8798ab, Deep=0x22263c,
            Gold=0xe7a454, Skin=0x818457, Shade=0x474739, Light=0xb3a472;
        internal static Sprite Body(int district,int stage,int face,int step,bool reload,bool roll)
        {
            int id=((((district*4+stage)*3+face)*3+step+1)*2+(reload?1:0))*2+(roll?1:0);
            if(Cache.TryGetValue(id,out var sprite)) return sprite;
            var p=new CityPixels(104,96);
            if(district==0) Officer(p,stage,face,step,reload,roll);
            if(district==2) Giant(p,stage,face,step,reload);
            if(district==3) Recluse(p,stage,face,step,reload);
            if(district==1) Butcher(p,stage,face,step,reload);
            string label="CITY heavy "+id;
            sprite=Sprite.Create(p.Finish(label),new Rect(0,0,104,96),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            sprite.name=label;
            // Diagnostic scale study (POLISH-04): record the foot line while pixels are readable.
            CityBossScaleStudy.RecordFootLine(sprite,p.LowestOpaqueRow());
            return Cache[id]=sprite;
        }

        private static void Round(CityPixels p,int x,int y,int w,int h,int baseTone,int lit)
        {
            p.Oval(x,y,w,h,Ink);
            p.Oval(x,y,w-2,h-2,baseTone);
            p.Oval(x-1,y+h/4,w-3,h*2/3,lit);
        }

        private static void Butcher(CityPixels p,int stage,int face,int step,bool raised)
        {
            const int Snow=0xdceded, Ice=0x70c9ed, Frost=0x4376a1, Blood=0x822d44;
            int x=52+(face==1?4:0);
            for(int i=-1;i<=1;i+=2)
            {
                int leg=52+i*10,y=9+Mathf.Max(0,i*step*6);
                Round(p,leg,y+14,6,16,Deep,Steel);
                p.Frame(leg-6,y,15,8,Deep,Ink,Frost);
                p.Box(leg-4,y+2,9,2,0x535268);
                int shoulder=52+i*19;
                Round(p,shoulder,51,12,12,Frost,Ice);
                for(int k=-1;k<=1;k++)
                {
                    p.Line(shoulder+4*k,54,i*(6+k),10-k*4,Frost,4);
                    p.Line(shoulder+4*k,56,i*(6+k),10-k*4,Snow,2);
                }
                p.Frame(shoulder-6,43,12,6,Frost,Ink,Snow);
                if(raised)p.Line(shoulder,55,i*11,14,Ice,3);
            }
            Round(p,52,47,21,21,Deep,Frost);
            p.Frame(35,21,35,34,0x9a8b90);
            p.Line(38,25,0,26,Snow,2);
            p.Line(67,24,-3,25,Blood,2);
            p.Box(40,28,21,25,0xe3cbbb);
            p.Line(41,32,1,18,Snow,3);
            p.Frame(37,39,31,6,0x503035,Ink,0x905855);
            p.Frame(49,38,7,8,Gold);
            for(int k=0;k<6;k++)
            {
                int a=43+k*4,y=27+k*7%11;
                p.Line(a,y,-1,-(3+k%4),Blood,2);
                p.Box(a-2,y,4,2,Blood);
            }
            if(face==2)
            {
                p.Frame(35,21,35,34,Deep,Ink,Frost);
                p.Line(39,53,24,-24,Steel,5);
                p.Line(63,53,-24,-24,Steel,5);
                p.Line(40,54,24,-24,Snow,2);
                p.Line(64,54,-24,-24,Snow,2);
                p.Frame(36,30,33,5,0x684554,Ink,0xb58a71);
                p.Line(51,32,5,-10,Blood,3);
                p.Line(51,32,-7,-7,Snow,2);
            }
            Round(p,x,64,12,14,Shade,Skin);
            for(int i=-1;i<=1;i+=2)
            {
                p.Line(x+i*7,70,i*6,7,Ice,3);
                p.Line(x+i*7,72,i*6,7,Snow);
            }
            if(face==2)return;
            p.Box(x-9,63,19,5,Ink);
            for(int i=-1;i<=1;i+=2)p.Box(x+i*5-1,64,3,3,stage==1?Gold:Ice);
            p.Oval(x,56,9,7,Frost);
            for(int j=-3;j<=3;j++)p.Line(x+2*j,58,1,-10+2*Mathf.Abs(j),j%2==0?Snow:Ice,2);
            p.Oval(x,59,5,2,Ink);
        }
        private static Sprite heart;
        internal static Sprite ExposedCore()
        {
            if(heart!=null)return heart;
            var p=new CityPixels(32,32);
            p.Oval(16,16,15,15,0xff6824,135);
            p.Oval(16,16,11,11,0xf96524);
            p.Oval(16,16,8,9,0xffd66a);
            p.Oval(15,17,5,7,0xffffff);
            for(int i=-1;i<=1;i+=2)
            {
                p.Line(16+11*i,15,4*i,0,0xffffff,2);
                p.Line(15,16+11*i,0,4*i,0xffffff,2);
            }
            return heart=p.Unit("CITY exposed core");
        }

        private static void Recluse(CityPixels p,int stage,int face,int step,bool raised)
        {
            int sap=stage==1?0x9fe128:stage==2?0xd4e22c:0xffb52b;
            const int bark=0x493039,moss=0x636331;
            for(int i=-1;i<=1;i+=2)
            for(int k=0;k<4;k++)
            {
                int curl=step*i*(k%2==0?1:-1);
                int a=52+i*(24+k*5+curl*2),y=k*18+10+(raised?8:0)+curl*3;
                p.Line(47,31,i*(24+k*5),y-35,Ink,10);
                p.Line(49,33,i*(24+k*5),y-35,bark,6);
                p.Line(a-4,y,i*(7-k),k*6-7,Ink,7);
                p.Line(a-2,y,i*(7-k),k*6-7,moss,4);
                p.Line(a-1,y+2,i*(7-k),k*6-7,sap,1);
                Round(p,a,y,6,6,bark,moss);
                p.Line(a-2,y+2,i*4,2,0xd3e579,2);
                p.Line(a-1,y-2,-i*6,-4,0xa9b157);
                if(stage>=2)
                {
                    p.Line(a,y,i*6,7+curl,sap,2);
                    p.Oval(a,y+3,3,3,sap);
                    p.Box(a-1,y+4,2,2,0xffffbd);
                }
                if(stage==3)
                {
                    p.Line(a,y+2,-i*3,11+curl,0xe3753a,3);
                    p.Line(a,y+4,-i*3,10+curl,0xffdf62);
                }
            }
            Round(p,52,39,30,30,bark,moss);
            for(int j=-3;j<=3;j++)
            {
                int a=52+j*7;
                p.Line(a-3,36,j*3,-25+Mathf.Abs(j)*3,Ink,7);
                p.Line(a-2,36,j*3,-24+Mathf.Abs(j)*3,bark,5);
                Round(p,a,54+3*(j%2),6,9,Shade,sap);
                p.Box(a-2,57+3*(j%2),2,3,0xffffab);
            }
            int x=52+(face==1?7:0);
            Round(p,x,64,16,16,bark,Shade);
            for(int j=-2;j<=2;j++) p.Line(x+6*j,74,j*3,11-Mathf.Abs(j),moss,3);
            if(face!=2)
            {
                p.Oval(x,63,12,8,Ink);
                for(int i=-1;i<=1;i+=2)p.Line(x+3*i,64,i*5,3,sap,3);
                for(int j=-2;j<=2;j++)p.Box(x+4*j,56,2,4,Light);
            }
            Round(p,52,31,15,14,bark,Ink);
            for(int i=-1;i<=1;i+=2)p.Line(52,30,i*9,8,sap,2);
            for(int i=-1;i<=1;i+=2)
            {
                p.Line(52+i*12,32,i*4,-11,0x958646,2);
                p.Line(52+i*16,22,i*4,7,sap);
                p.Line(x+i*7,74,i*7,stage*4+step*i,sap,2);
                if(face==2)continue;
                p.Glow(x+i*6,65,10,sap,.68f);
                p.Oval(x+i*5,65,2,3,0xffffae);
            }
            p.Oval(52,31,5+stage+step,5+stage+step,sap);
            p.Oval(52,32,3,4,0x303524);
            p.Line(51,30,1,4,0xfcffa3,2);
            p.Glow(52,31,18,sap,.42f);
        }

        private static void Giant(CityPixels p,int stage,int face,int step,bool raised)
        {
            int armor=stage==1?0x694047:stage==2?0x923c39:0xb22f28;
            int edge=stage==1?0xaf7963:0xfa703b;
            int x=52+(face==1?6:0);
            for(int i=-1;i<=1;i+=2)
            {
                int a=52+i*16,y=6+Mathf.Max(0,i*step*6);
                Round(p,a,y+15,12,16,Deep,Steel);
                p.Frame(a-10,y+6,21,14,armor,Ink,edge);
                p.Frame(a-11,y,24,9,Deep,Ink,Steel);
                p.Box(a-6,y+1,13,2,Ink);
            }
            Round(p,52,48,31,26,Shade,Skin);
            for(int i=-1;i<=1;i+=2)
            {
                int a=52+i*31;
                int top=raised?68:65;
                p.Frame(a-10,41,20,19,Deep,Ink,Steel);
                p.Line(a-6,43,i*5,10,edge,3);
                Round(p,a,58,16,16,Deep,armor);
                p.Line(a-10,top,11,5,edge,2);
                p.Line(a-12,54,9,-7,Ink,2);
                p.Line(a-11,56,9,-6,Steel,2);
                p.Frame(a-7,59,12,5,Deep,Ink,Steel);
                p.Line(a-4,61,4,0,Gold,2);
                for(int k=-1;k<=1;k++)p.Box(a+k*7,54+Mathf.Abs(k)*2,3,3,Gold);
                p.Line(52+i*20,60,-i*8,-29,Ink,7);
                p.Line(53+i*20,60,-i*8,-29,0x573637,4);
            }
            p.Frame(28,27,48,9,Deep,Ink,Steel);
            p.Frame(41,40,22,12,Deep,Ink,Rim);
            for(int j=0;j<4;j++)p.Frame(42+5*j,41,5,10,0x805038,Ink,Gold);
            for(int j=0;j<5;j++)p.Frame(30+j*9,26,8,10,armor,Ink,edge);
            if(face==2)p.Frame(35,42,34,29,Steel,Ink,Rim);
            Round(p,x,69,18,18,Deep,Steel);
            p.Line(x-12,78,10,5,Rim,2);
            if(face==2)return;
            for(int i=-1;i<=1;i+=2)
            {
                Round(p,x+i*7,71,7,7,0x912427,0xff3220);
                p.Box(x+i*7-2,70,3,4,0xfffbc5);
                Round(p,x+i*10,57,6,6,Deep,Steel);
            }
            p.Frame(x-7,52,15,14,Steel,Ink,Rim);
            for(int j=-1;j<=1;j++)p.Box(x+j*4,55,2,8,Ink);
        }
        private static void Officer(CityPixels p,int stage,int face,int step,bool reload,bool roll)
        {
            bool back=face==2;
            int x=52+(face==1?5:0);
            for(int i=-1;i<=1;i+=2)
            {
                int leg=52+i*(roll?9:14),y=8+Mathf.Max(0,i*step*4)+(roll?8:0);
                Round(p,leg,y+12,10,14,Deep,Steel);
                p.Line(leg-6,y+11,8,2,Deep,2);
                Round(p,leg+i*2,y+5,11,6,0x231e2b,0x503839);
                p.Box(leg-5,y+7,7,1,0x96705b);
                p.Box(leg-8,y+1,17,2,Ink);
            }
            Round(p,52,48,30,25,Deep,Steel);
            Round(p,52,36,26,19,Deep,back?Steel:0x906463);
            if(!back)
            {
                p.Oval(x-1,39,19,13,0xc4997c);
                p.Oval(x-5,41,12,10,0xdfb790);
                p.Line(x+6,42,5,-8,0x843740,2);
                p.Box(x,34,3,2,0x68444a);
                p.Line(x-16,57,15,-9,Ink,5);
                p.Line(x,48,11,10,Ink,5);
                p.Line(x-16,59,15,-9,Rim,2);
                p.Line(x,50,11,10,Rim,2);
                p.Frame(x-16,52,7,7,Gold,Ink,0xffeb9f);
            }
            else
            {
                p.Line(35,32,14,5,Deep,2);
                p.Line(51,35,13,-4,Deep,2);
                p.Oval(52,42,24,16,Steel);
                p.Line(52,31,0,23,Deep,2);
                p.Line(51,33,0,18,0x697793);
                for(int i=-1;i<=1;i+=2)
                {
                    p.Line(55+i*5,40,i*13,-5,Deep,3);
                    p.Line(52+i*7,39,i*10,-5,0x5d6b8a,2);
                    p.Line(52+i*4,52,i*13,-1,Rim,2);
                }
                p.Frame(35,51,35,7,Steel,Ink,Rim);
                p.Line(32,32,39,0,Deep,3);
            }
            p.Frame(31,22,42,8,0x513739,Ink,0x957153);
            p.Frame(32,20,8,9,Deep,Ink,Steel);
            p.Frame(64,20,8,9,Deep,Ink,Steel);
            p.Box(35,24,2,1,Gold);
            p.Box(67,24,2,1,Gold);
            if(!back)
            {
                p.Frame(x-5,21,10,9,Gold,Ink,0xffdc83);
                p.Box(x-2,24,5,3,Deep);
            }
            for(int i=-1;i<=1;i+=2)
            {
                if(!roll)continue;
                int arm=52+i*(face==1?24:29),y=reload?25:32+i*step*3;
                Round(p,arm,51,13,14,Deep,Steel);
                p.Line(arm-8,57,9,4,Rim,2);
                p.Frame(arm-4,49,8,8,Gold,Deep);
                p.Box(arm-2,51,4,4,Steel);
                Round(p,arm,y+5,10,12,Shade,Skin);
                p.Line(arm-6,y+6,8,5,Light,2);
                p.Frame(arm-8,y-2,16,6,0x52383a);
                Round(p,arm-i*2,y-4,9,7,Shade,Skin);
                for(int f=-1;f<2;f++)p.Box(arm+f*3,y-7,1,4,Shade);
            }
            int h=reload?60:63;
            Round(p,x,h,16,14,Shade,back?Deep:Skin);
            if(back)
            {
                p.Oval(x,h-2,13,7,Shade);
                p.Line(x-8,h-7,15,0,Skin,2);
                p.Frame(x-14,h-3,29,11,Deep,Ink,Steel);
                p.Line(x-11,h-1,21,0,0x323447,2);
            }
            if(!back)
            {
                int a=x+(face==1?5:0);
                p.Oval(a,h-5,9,5,Ink);
                for(int j=0;j<4;j++)p.Box(a-6+4*j,h-4-j%2,3,2,0xf4d18e);
                p.Line(a-5,h-8,7,-1,0x9e3f49,2);
                p.Box(a-10,h+1,21,6,Ink);
                p.Line(a-11,h-1,4,-1,Light);
                p.Line(a-5,h-2,3,2,Shade,2);
                p.Box(a-1,h-2,2,1,Skin);
                for(int j=-1;j<=1;j+=2) p.Box(a+6*j-2,h+2,4,3,stage==3?0xff4a29:0xffdd52);
            }
            Round(p,x,h+12,20,9,Deep,Steel);
            p.Line(x-14,h+14,11,3,Rim,2);
            p.Frame(x-16,h+6,34,6,Deep,Ink,Gold);
            if(back)return;
            p.Oval(x+(face==1?6:1),h+6,16,3,Ink);
            int crest=x+(face==1?7:0);
            p.Frame(crest-4,h+9,9,8,Gold,Ink,0xffec9e);
            p.Box(crest-1,h+11,3,4,0xa65a34);
            p.Box(crest-2,h+13,5,1,0xffdc89);
        }
    }
}
