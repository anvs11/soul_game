using UnityEngine;

namespace Game.UI
{
    // Two tracked pixel shots. The camera pushes in at the drop-off; props remain composited, not baked into a video.
    internal sealed class CityDeparturePanorama
    {
        internal const int Width=402, Height=162;
        private const int Ink=0x141d2a, Deep=0x1e2936;
        private readonly Color32[] pixels=new Color32[Width*Height];
        private Texture2D texture; private int last=-1;

        private static Color32 C(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        private void Box(int x,int y,int w,int h,int rgb)
        {
            int a=Mathf.Clamp(x,0,Width),b=Mathf.Clamp(x+w,0,Width);
            int top=Mathf.Clamp(y+h,0,Height);
            var col=C(rgb);
            for(int j=Mathf.Max(0,y);j<top;j++)
            for(int i=a;i<b;i++)pixels[j*Width+i]=col;
        }
        private void Oval(int x,int y,int a,int b,int rgb)
        {
            if(a<=0||b<=0)return;
            for(int k=-b;k<=b;k++)
            {
                int radius=Mathf.RoundToInt(a*Mathf.Sqrt(1-k*k/(float)(b*b)));
                Box(x-radius,y+k,radius*2+1,1,rgb);
            }
        }
        private void Line(int ax,int ay,int bx,int by,int c,int width=1)
        {
            int steps=Mathf.Max(Mathf.Abs(bx-ax),Mathf.Abs(by-ay));
            for(int i=0;i<=steps;i++){
                float s=steps==0?0:i/(float)steps;
                Box(Mathf.RoundToInt(Mathf.Lerp(ax,bx,s))-width/2,Mathf.RoundToInt(Mathf.Lerp(ay,by,s))-width/2,width,width,c);
            }
        }
        private void Rect(int x,int y,int w,int h,int fill,int rim)
        {
            Box(x,y,w,h,rim);Box(x+1,y+1,w-2,h-2,fill);
        }
        private static int Hash(int i,int seed)
        {
            uint a=unchecked((uint)(i*124711+seed*15287));
            a^=a>>16;a=unchecked(a*0x7feb352d);a^=a>>15;
            return (int)(a&0x7fffffff);
        }
        private static int Mix(int a,int b,float f)
        {
            int ch(int shift)=>Mathf.RoundToInt(Mathf.Lerp((a>>shift)&255,(b>>shift)&255,f));
            return ch(16)<<16|ch(8)<<8|ch(0);
        }
        private void Sky(int scroll)
        {
            for(int y=78;y<Height;y++)Box(0,y,Width,1,Mix(0x937776,0x263855,(y-78f)/84));
            int moon=309-scroll/140;
            Oval(moon,136,18,18,0x61556a);Oval(moon,136,13,13,0x957579);Oval(moon,136,9,10,0xcfab8e);
            for(int i=0;i<13;i++){
                int x=Hash(i,4)%Width,y=103+Hash(i,131)%54;
                Box(x-scroll/91,y,19+Hash(i,38)%47,2+Hash(i,12)%4,Mix(0x39435b,0x8c7378,.47f-(y-109)*.007f));
                Box(x-scroll/91+7,y-1,33,1,0x615969);
            }
        }
        private void Towers(int travel,int layer)
        {
            int cell=layer==0?24:29, baseY=layer==0?77:75;
            int slide=travel/(layer==0?12:5);
            for(int i=-2;i<Width/cell+slide/cell+4;i++)
            {
                int q=Hash(i,layer+100), x=i*cell-slide, w=19+q%16;
                if(x+w<0||x>=Width)continue;
                int h=(layer==0?18:22)+Hash(i,93-layer)%27;
                if(q%8==0)h+=25;
                int body=layer==0?Mix(0x384459,0x685d6b,(q%5)*.11f):Mix(0x29384e,0x4a4b60,(q%4)*.12f);
                Box(x,baseY,w,h,body);Box(x+2,baseY+h-2,w-5,4,body);Box(x+w-4,baseY,4,h-1,Mix(body,Deep,.29f));
                if(q%3==0){Box(x+w/3,baseY+h,3,7+q%8,body);Box(x+w/3+1,baseY+h+8+q%8,1,1,0xd18d81);}
                if(q%5==1){Box(x+w/2-5,baseY+h,10,5,body);Box(x+w/2+2,baseY+h+3,1,3,0x766875);}
                for(int y=baseY+8;y<baseY+h-2;y+=5)
                for(int j=3;j<w-4;j+=4){
                    int r=Hash(i+j,y+layer)%16;
                    if(r<12)Box(x+j,y,layer+1,2,r==3?0x9e8180:Mix(body,Ink,.29f));
                }
            }
        }
        private void River(int scroll)
        {
            Box(0,49,Width,29,0x354656);
            for(int y=50;y<78;y+=4)Box(0,y,Width,1,Mix(0x344452,0x706475,(y-50)/33f));
            for(int i=0;i<70;i++){
                int q=Hash(i,321);int x=((q%Width-scroll/4)%Width+Width)%Width;
                int y=53+Hash(i,107)%24;
                Box(x,y,3+q%12,1,q%7==0?0x8c7775:q%2==0?0x414f62:0x566373);
            }
            int v=221-scroll/28; Box(v,69,106,2,0x313947); Box(v+10,73,3,9,0x33394c); Box(v+79,73,3,9,0x33394c);
            Line(v+10,78,v+45,71,0x444656);Line(v+45,71,v+80,78,0x444656);
            for(int j=2;j<10;j++)Box(v+j*10,66,2,4,0x3a4659);
        }
        private void Ruins(int travel)
        {
            int slide=travel/2;
            for(int i=-1;i<12;i++)
            {
                int q=Hash(i,81),x=i*112-slide-66,w=55+q%26;
                if(x+w<0||x>Width)continue;
                const int y=52;int h=39+q%42;
                int body=Mix(0x34414b,0x5d5960,(q%5)*.12f), dark=Mix(body,0x212d39,.55f);
                Box(x,y,w,h-12,Ink);Box(x+2,y,w-6,h-13,body);Box(x+w-12,y,9,h-17,dark);
                for(int j=0;j<8;j++){
                    int chip=Hash(j,q%300)%14;
                    int wall=x+j*(w-2)/8, span=2+(w-2)/8;
                    Box(wall,y+h-14,span,4+chip,Ink);
                    Box(wall+1,y+h-15,span-1,4+chip,body);
                    if(chip>7)Box(wall+1,y+h-12+chip,span-2,1,0x6c656a);
                }
                if(q%2==1){
                    Line(x+3,y+7,x+7,y+h-16,0x252f3b,2);Line(x+9,y+8,x+13,y+h-16,0x71646a);
                    Line(x+w-20,y+h-13,x+w+14,y+h-24,0x242c38);
                }
                for(int yy=y+10;yy<y+h-10;yy+=12)
                for(int dx=8;dx<w-16;dx+=12){
                    int r=Hash(i+dx,yy)%12, xx=x+dx;
                    Rect(xx,yy,7,8,r==2?0x7d7677:0x202c3b,dark);
                    Box(xx-1,yy-2,9,1,0x62636b);
                    if(r<7){Box(xx+4,yy+1,2,5,0x485366);Line(xx+1,yy+5,xx+5,yy+1,0x5c636b);}
                    if(r==8)Line(xx,yy+1,xx+6,yy+5,0x74645c,2);
                }
                for(int j=0;j<11;j++){int a=x+2+Hash(j,i+31)%(w-7), b=y+2+Hash(j,i+600)%(h-8);Box(a,b,3+j%3,1,dark);}
                if(q%3!=0){
                    Rect(x+6,y+5,24,7,0x53463f,Ink);
                    for(int j=1;j<6;j++)if(j!=q%4)Box(x+7+j*3,y+7,2,3,0xaa8163);
                    Line(x+w-10,y+2,x+w-14,y+16,0x212934,2);
                }
                Box(x-10,y,13,7,0x33343b); Box(x-8,y+7,10,1,0x67636a);
            }
        }
        private void Asphalt(int travel,int vanX,int vanGround,int lift,float brake)
        {
            for(int y=0;y<53;y++)Box(0,y,Width,1,Mix(0x252b37,0x4d505d,y/64f));
            Box(0,51,Width,2,0x68636a);Box(0,48,Width,2,0x292f3e);
            for(int i=-1;i<30;i++){
                int q=Hash(i,191),x=i*31-travel%217;
                int y=3+q%42; int a=5+q%20;
                Oval(x,y,a,1+q%3,0x344350);Box(x-a+2,y+1,a,1,0x586371);
                if(q%3==0){Box(x,y+7,4,1,0x837b79);Box(x+3,y+6,6,1,0x33313d);}
                int stripe=i*59-(travel*3/2)%118;
                Box(stripe,34+lift/2,24,2,0x7d746d);Box(stripe+5,34+lift/2,14,1,0xada18d);
            }
            // Different grades of reflected headlamp, shaped into puddle bands instead of a flat beam.
            int nose=vanX+115;
            for(int j=0;j<18;j++){
                int y=vanGround+6+j, start=nose+j/2;
                int w=57-j*2;
                if(j%4<=1)Box(start,y,w,1,Mix(0x444754,0xa29575,.48f-j*.012f));
                if(j%5==0)Box(start+4,y,w/2,1,Mix(0x55565e,0xd6ac78,.55f));
            }
            for(int i=0;i<11;i++)Box(nose-29-(i*7%43),vanGround-3-i/3,10+i%6,1,Mix(0x4e3a42,0x9f4e3d,brake*.55f));
        }
        private void Rails(int travel)
        {
            int s=travel*2, x0=-(s%106)-9;
            for(int i=-1;i<6;i++){
                int x=x0+i*106, n=Hash(i+s/106,4)%4;
                Rect(x,2,5,14,0x5f5c5b,Ink); Box(x+1,3,1,9,0x969088);
                Line(x+3,11,x+(n==1?47:72),n==1?4:11,Ink,5);
                Line(x+3,13,x+(n==1?47:72),n==1?6:13,0x555660,2);
                for(int dx=5;dx<42;dx+=13)Box(x+dx,13-dx*(n==1?1:0)/8,6,1,0x81808a);
                if(n==1){Box(x+47,4,3,3,0xab8063);Line(x+55,4,x+70,7,0x494852,2);}
            }
        }
        private void Tire(int x,int y,int roll)
        {
            Oval(x,y,13,13,0x151925);Oval(x,y,11,11,0x2b313c);Oval(x,y,8,8,0x3e474f);
            Oval(x,y,5,5,0x735f58);Oval(x,y,4,4,0x454954);
            for(int j=0;j<5;j++){
                float a=j*Mathf.PI*2/5+roll*.21f; int dx=Mathf.RoundToInt(7*Mathf.Cos(a)),dy=Mathf.RoundToInt(7*Mathf.Sin(a));
                Line(x+(dx/2),y+(dy/2),x+dx,y+dy,0x8a8882);
                Box(x+Mathf.RoundToInt(11*Mathf.Cos(a)),y+Mathf.RoundToInt(11*Mathf.Sin(a)),2,1,0x514950);
            }
            Box(x-1,y-1,3,3,0xb09e80);
        }
        private void Transport(int x,int road,int step,int bounce,float open,float brake)
        {
            int y=road+bounce;
            Oval(x+58,road+1,69,6,0x202431);Oval(x+56,road,49,3,0x1b222e);
            // Roof rack, steel profile and angular wheel arches. Layers follow the suspension.
            Rect(x+10,y+23,102,18,0x384f54,Ink);Rect(x+8,y+18,108,18,0x3e5759,Ink);
            Rect(x+7,y+16,110,14,0x677570,Ink);Rect(x+1,y+15,122,8,0x4c5f60,Ink);
            Rect(x+11,y+39,79,12,0x4e686b,Ink);Rect(x+16,y+48,63,5,0x647d77,Ink);
            for(int j=0;j<12;j++)Box(x+86+j,y+35-j/2,4,6,0x587478);
            Rect(x+22,y+52,46,3,0x3c4652,Ink);Rect(x+25,y+55,28,5,0x544e49,Ink);
            Box(x+28,y+56,19,1,0x918069);Box(x+32,y+54,3,6,0x302a31);Box(x+45,y+54,2,6,0x302a31);
            Rect(x+14,y+55,10,3,0x82766c,Ink);Box(x+69,y+53,7,3,0x5e625a);
            Line(x+78,y+51,x+83,y+62,0x303341);Box(x+83,y+62,1,2,0xa4846d);
            Rect(x+22,y+39,26,10,0x344c5c,0x283641);Rect(x+53,y+38,23,11,0x283d4f,0x26373e);
            for(int j=0;j<9;j++)Box(x+76+j,y+38,1,10-j/2,0x263846);
            Box(x+24,y+46,21,1,0x9ca8a3);Line(x+25,y+43,x+38,y+46,0x738b8e);
            Line(x+56,y+46,x+69,y+43,0x5d7887);Box(x+80,y+42,2,2,0x9c9b8b);
            Line(x+54,y+33,x+91,y+35,0x9b9790); Rect(x+79,y+31,9,4,0x404c50,0x263340);
            Line(x+7,y+24,x+113,y+27,0x34454b,2);Box(x+45,y+23,33,1,0x95a097);
            Line(x+51,y+21,x+84,y+22,0x8f8c7c);Line(x+92,y+24,x+108,y+25,0x9f9e89);
            // Patch plating, scuffs and rust. Mark repeated on the depot instead of a modern brand.
            Rect(x+12,y+28,28,9,0x577171,Ink);Line(x+15,y+31,x+29,y+31,0xc1aa75);
            Box(x+18,y+28,5,1,0x856453);Box(x+35,y+32,3,1,0x667071);
            for(int j=0;j<26;j++){
                int a=5+Hash(j,178)%108,b=17+Hash(j,313)%17;
                Box(x+a,y+b,2+j%3,1,j%3==0?0x9b7055:0x51615d);
            }
            Rect(x+6,y+25,8,7,Mix(0xb64943,0xff9f64,brake),Ink);Box(x+7,y+29,6,2,0xd66d58);
            Rect(x+109,y+29,11,8,0xaca68d,Ink);Box(x+111,y+31,7,4,0xffd69a);Box(x+112,y+33,5,1,0xffe6bc);
            Rect(x+109,y+21,13,4,0x535f64,Ink);Line(x+114,y+22,x+120,y+22,0x8c8f89);
            Box(x+2,y+16,11,3,0x73706b);Box(x+115,y+17,10,3,0x73706b);
            for(int i=0;i<2;i++){
                int hub=x+25+71*i;Oval(hub,y+13,16,15,0x202a32);
                Tire(hub,road+12,step+i*5);
            }
            if(open>0){
                int aperture=Mathf.Max(1,Mathf.RoundToInt(25*open));
                Box(x+49,y+16,aperture,29,0x243341);
                Box(x+50,y+41,aperture-2,2,0x7d7462);
                Box(x+52,y+18,aperture-1,1,0x635c50);
                Box(x+49,y+13,27,3,0x89887b);
                Rect(x+51+aperture,y+17,Mathf.Max(3,19-aperture/2),28,0x647876,Ink);
                Box(x+53+aperture,y+36,Mathf.Max(1,12-aperture/3),6,0x3c5664);
                Box(x+51+aperture,y+21,Mathf.Max(3,19-aperture/2),1,0xa88d70);
            }
        }
        private void Hero(int x,int ground,int face,int step,int clip)
        {
            var cast=CityFigure.DepartureHero(face,step);
            Oval(x,ground,15,3,0x242a34);
            int scale=1;
            for(int j=0;j<48;j++)
            for(int i=0;i<32;i++)
            {
                var c=cast[j*32+i];int sx=x+i*scale-16*scale,sy=ground+(j-1)*scale;
                if(c.a==0||sx>=clip||(uint)sx>=Width||(uint)sy>=Height)continue;
                pixels[sy*Width+sx]=c;
            }
        }
        private void CitySign(int x,int y)
        {
            Line(x+19,y-27,x+19,y+6,0x3a424c,3);
            Rect(x,y,42,18,0x37484e,Ink);Rect(x+2,y+2,38,14,0x455b5c,0x778686);
            const int letters=0xe0c49f;
            Line(x+7,y+5,x+6,y+12,letters);Box(x+7,y+12,4,1,letters);Box(x+7,y+5,4,1,letters);
            Line(x+15,y+5,x+15,y+12,letters);
            Box(x+19,y+12,7,1,letters);Line(x+22,y+5,x+22,y+12,letters);
            Line(x+28,y+12,x+31,y+8,letters);Line(x+35,y+12,x+31,y+8,letters);Line(x+31,y+8,x+31,y+5,letters);
            Line(x+5,y+2,x+10,y+4,0x82715e);Box(x+35,y+14,3,1,0x9c6856);
        }
        internal Texture2D Draw(int phase,float t)
        {
            int frame=Mathf.RoundToInt(Mathf.Clamp01(t)*(phase==1?42:36));
            int key=phase*100+frame;
            if(texture==null)texture=new Texture2D(Width,Height,TextureFormat.RGBA32,false)
                {name="CITY waterfront and arrival",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            if(key==last)return texture;last=key;t=frame/(phase==1?42f:36f);
            bool moving=phase==1;
            float approach=Mathf.Min(t/.32f,1);
            float ease=1-(1-approach)*(1-approach);
            int travel=moving?Mathf.RoundToInt(235*t):235+Mathf.RoundToInt(29*ease);
            int x=moving?79+Mathf.RoundToInt(24*t):103+Mathf.RoundToInt(21*ease);
            int y=44;
            int roll=travel;
            int bounce=moving?(frame/2)%2:approach<.75f?1-(frame%2):0;
            float brake=moving?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.48f));
            float open=moving?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.50f,t));
            Sky(travel);Towers(travel,0);Towers(travel,1);River(travel);Ruins(travel);
            Asphalt(travel,x,y-6,0,brake);
            // The shot ends near an actual deployment marker. It stays beyond the stopped vehicle.
            int sign=330-(travel-235)*2;
            if(sign<Width+5)CitySign(sign,46);
            Transport(x,y,roll,bounce,open,brake);
            if(!moving&&t>.42f){
                float outOfCab=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.82f,t));
                int position=x+59+Mathf.RoundToInt(64*outOfCab);
                int foot=y+14-Mathf.RoundToInt(22*outOfCab);
                int face=t>.86f?0:1, step=t>.87f?0:frame%4==0?0:frame%2==0?1:-1;
                // The rail/sill occludes the first boot while it is still in the open doorway.
                Hero(position,foot,face,step,t<.54f?x+51+Mathf.RoundToInt(24*open):Width);
                if(t<.56f)Box(x+50,y+13,25,2,0x827f72);
                if(t>.55f&&t<.84f){int dx=(frame*7)%11;Box(position-10-dx,foot-1,5,1,0x697a83);}
            }
            Rails(travel);texture.SetPixels32(pixels);texture.Apply(false,false);
            return texture;
        }
        internal void Dispose(){if(texture!=null)Object.Destroy(texture);}
    }
}
