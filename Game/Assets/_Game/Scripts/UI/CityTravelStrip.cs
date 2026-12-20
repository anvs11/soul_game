using UnityEngine;

namespace Game.UI
{
    // One point-filtered frame buffer for the two in-engine cutscenes; no movie, downloads or per-frame textures.
    internal sealed class CityTravelStrip
    {
        private const int W=268,H=108;
        private readonly CityDeparturePanorama departure=new();
        private readonly Color32[] px=new Color32[W*H];
        private Texture2D texture; private int last=-1;
        private static Color32 C(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        private void Box(int x,int y,int w,int h,int c)
        {
            var col=C(c); int a=Mathf.Clamp(x,0,W),b=Mathf.Clamp(x+w,0,W),d=Mathf.Clamp(y+h,0,H);
            for(int j=Mathf.Max(0,y);j<d;j++)for(int i=a;i<b;i++)px[j*W+i]=col;
        }
        private void Oval(int x,int y,int a,int b,int c)
        {
            for(int k=-b;k<=b;k++){int r=Mathf.RoundToInt(a*Mathf.Sqrt(1f-k*k/(float)(b*b))); Box(x-r,y+k,r*2+1,1,c);}
        }
        private void Friend(int x,int y,int shirt,int step=0)
        {
            Box(x-2,y+9,5,6,0xc79970);Box(x-3,y+14,6,2,0x24313a);
            Box(x-4,y+3,8,7,shirt);Box(x-4,y+4,2,3,0xcdab80);
            Box(x-3-step,y,3,4,0x18202b);Box(x+1+step,y,3,4,0x222735);
        }
        private void Van(int x,int y,bool door,int motion)
        {
            Oval(x+31,y-1,39,3,0x19232b); int body=y+(motion%2);
            Box(x,body+4,62,13,0x18282f);Box(x+2,body+6,58,11,0x587268);
            Box(x+6,body+16,40,9,0x283b40);Box(x+7,body+23,37,2,0x99a292);
            Box(x+9,body+17,15,5,0x7d9690);Box(x+26,body+17,16,5,0x71928c);
            Box(x+45,body+16,7,3,0x3c5555);Box(x+2,body+10,57,2,0xa18e6b);
            Box(x+3,body+8,3,3,0xc9664d);Box(x+58,body+11,4,3,0xffdb94);
            for(int i=0;i<2;i++){int cx=x+12+38*i; Oval(cx,y+3,6,5,0x162028); Oval(cx,y+3,3,3,0x495159);Box(cx+(motion%3)-1,y+3,2,1,0x9ca49a);}
            if(door){Box(x+26,body+6,13,15,0x18282f);Box(x+38,body+6,4,15,0x9ca691);Box(x+28,body+5,11,2,0x838981);}
        }
        // Leaning rescuers at eye level. Their hands meet the edge of the frame as the POV is lifted.
        private void Rescuer(int x,int y,int facing,int shirt,float reach)
        {
            Oval(x,y+21,9,10,0x151f28);Box(x-8,y+18,16,7,0xb18b67);
            Box(x-10,y+25,20,5,0x25313b);Box(x+facing*6-4,y+24,10,2,0x151f28);
            Box(x+facing*4,y+21,2,2,0x23252c);Box(x-4,y+12,8,7,0x987956);
            Oval(x,y+1,19,15,0x17242c);Oval(x,y+1,16,13,shirt);
            Box(x-6,y-9,3,20,0x456064);Box(x+7,y-9,3,20,0x455b58);
            int hand=x+facing*(13+(int)(reach*17));int b=y-4-(int)(reach*4);
            for(int j=0;j<7;j++){int a=Mathf.RoundToInt(Mathf.Lerp(x+facing*10,hand,j/6f));Box(a-3,b+6-j,8,6,shirt);}
            Box(hand-3,b-4,9,7,0xc3a17e);Box(hand-2,b-6,7,2,0x776b59);
        }
        internal Texture2D Draw(int phase,float t)
        {
            if(phase is 1 or 2)return departure.Draw(phase,t);
            t=Mathf.Clamp01(t); int k=Mathf.RoundToInt(t*52);int key=phase*100+k;
            if(texture==null)texture=new Texture2D(W,H,TextureFormat.RGBA32,false){name="CITY travelling",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            if(key==last)return texture;last=key;t=k/52f;
            Box(0,0,W,H,0x263942);Box(0,56,W,29,0x354956);Box(0,52,W,8,0x8e7567);
            Oval(214,87,7,7,0xefc587);
            float scroll=phase==1?112*t:phase==2?112+10*(1-(1-t)*(1-t)):130*t;
            for(int i=-1;i<17;i++){int x=i*25-(int)(scroll*.22f)%25; int h=9+((i+24)*17%24);Box(x,53,22,h,0x293740);Box(x+3,53+h,10,2,0x354651);
                for(int yy=57;yy<50+h;yy+=6)for(int xx=3;xx<20;xx+=5)Box(x+xx,yy,2,3,(xx+yy+i)%3==0?0xc7a779:0x42545a);}
            Box(0,35,W,18,0x314d56);
            for(int i=0;i<25;i++)Box((i*37+k/3)%W,38+i%12,4+i%8,1,i%4==0?0xad8765:0x526d71);
            Box(0,28,W,8,0x46514f);Box(0,33,W,2,0x8a8e7c);Box(0,0,W,28,0x354047);
            for(int i=-1;i<12;i++){int x=i*34-(int)(scroll*1.7)%34;Box(x,15,15,2,0x8a8672);Box(x,35,2,8,0x303f43);}
            Box(0,41,W,1,0x586665);
            int vanX=phase==1?65+(int)(t*10):phase==2?75+(int)(7*(1-(1-t)*(1-t))):72+(int)(Mathf.Max(0,t-.55f)*115);
            int lit=vanX+60;for(int j=0;j<8;j++)Box(lit,22-j,j*5+5,1,0x8d8469);
            Van(vanX,10,phase==2&&t>.25f||phase==3&&t<.53f,k/(phase==2?25:3));
            if(phase==2 && t>.35f){float f=Mathf.InverseLerp(.35f,.92f,t);Friend(vanX+31+(int)(30*f),13-(int)(10*f),0x29867b,k%4==0?1:0);}
            if(phase==3)
            {
                if(t<.49f){
                    float near=Mathf.SmoothStep(0,1,Mathf.Min(1,t/.35f));int z=(int)(near*25);
                    int level=44+(int)(near*6);
                    Rescuer(69+z,level,1,0x81674c,near);Rescuer(200-z,level+3,-1,0x3e736a,near);
                    // Warm ceiling light and sliding doorway mark crossing the van threshold.
                    if(t>.31f){int edge=(int)(Mathf.InverseLerp(.31f,.49f,t)*32);Box(0,0,edge,H,0x24343a);Box(W-edge,0,edge,H,0x24343a);}
                }else if(t<.77f){
                    Box(0,0,W,22,0x1d2c33); Box(0,86,W,22,0x202c33);
                    Box(34,20,4,70,0x293d44);Box(220,20,4,70,0x293d44);
                    Box(119,88,24,3,0xe2be7e);
                }
                if(t>.65f){int x=263-(int)(Mathf.InverseLerp(.65f,.98f,t)*142);Box(x,21,130,50,0x30373a);Box(x+4,62,118,5,0x535553);
                    Box(x+14,22,52,33,0x9a6545);Box(x+18,22,44,31,0xc98e59);Box(x+24,22,31,27,0xf2b56b);
                    Box(x+11,54,60,3,0x8c745e);Box(x+23,59,25,2,0xfae1a1);
                    Box(x+87,39,17,14,0x996c49);Box(x+89,41,13,10,0xe7a861);Box(x+96,41,1,10,0x77604e);
                    Box(x+27,15,27,6,0x928263);Box(x+22,16,37,2,0xa99974);}
                float open=t<.30f?Mathf.Lerp(.04f,.46f,t/.30f):t<.46f?Mathf.Lerp(.46f,.11f,(t-.30f)/.16f):Mathf.Lerp(.11f,.86f,(t-.46f)/.54f);
                int crop=(int)((1-open)*H*.5f);Box(0,0,W,crop,0x151b26);Box(0,H-crop,W,crop,0x151b26);
                for(int x=0;x<W;x+=4){
                    int curve=(int)(8*Mathf.Pow(Mathf.Abs(x-W*.5f)/(W*.5f),2));
                    Box(x,crop,4,curve,0x151b26);Box(x,H-crop-curve,4,curve,0x151b26);
                }
            }
            texture.SetPixels32(px);texture.Apply(false,false);return texture;
        }
        internal void Dispose(){departure.Dispose();if(texture!=null)Object.Destroy(texture);}
    }
}
