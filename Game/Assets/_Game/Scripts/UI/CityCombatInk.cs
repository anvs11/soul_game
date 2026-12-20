using UnityEngine;

namespace Game.UI
{
    internal enum CityMark { Incoming, Fire, Acid, Fish, Ice, Shock, Lane, Impact, Arc, Disc }

    // Only the interior animates. The outer contour stays on the collision radius.
    internal static class CityCombatInk
    {
        private static readonly Sprite[,] Frames=new Sprite[(int)CityMark.Disc+1,4];
        internal static Sprite Frame(CityMark kind,int frame)
        {
            frame&=3;
            ref var sprite=ref Frames[(int)kind,frame];
            if(sprite!=null)return sprite;
            const int n=96;
            var p=new CityPixels(n,n);
            if(kind==CityMark.Lane)
            {
                p.Oval(48,48,140,140,0xffffff,64);
                p.Box(0,0,n,5,0xffbb87);
                p.Box(0,n-5,n,5,0xffbb87);
                for(int x=frame*6-12;x<n;x+=24)
                {
                    p.Line(x,25,6,22,0xffecd4,3);
                    p.Line(x,69,6,-22,0xffecd4,3);
                }
            }
            else if(kind==CityMark.Impact)
            {
                for(int i=0;i<9;i++)
                {
                    float a=2.4f*i;
                    int r=frame*9,l=(4-frame)*(i%2==0?6:3);
                    p.Line(48+(int)(r*Mathf.Cos(a)),48+(int)(r*Mathf.Sin(a)),
                        (int)(l*Mathf.Cos(a)),(int)(l*Mathf.Sin(a)),i%2==0?0xffbe57:0xfffbc3,5-frame);
                }
                if(frame<2)p.Oval(48,48,12-frame*7,12-frame*7,0xffffff);
            }
            else
            {
                bool warning=kind is CityMark.Incoming or CityMark.Arc or CityMark.Disc;
                for(int y=0;y<n;y++)
                for(int x=0;x<n;x++)
                {
                    float dx=x-47.5f,dy=y-47.5f;
                    if(kind==CityMark.Arc && dx<0)continue;
                    float r=Mathf.Sqrt(dx*dx+dy*dy);
                    if(r>48)continue;
                    if(kind==CityMark.Shock)
                    {
                        if(r>=46)p.Box(x,y,1,1,0xffffff);
                        continue;
                    }
                    if(r>=45 || kind==CityMark.Arc && dx<2)
                    {
                        int tick=(int)((Mathf.Atan2(dy,dx)+Mathf.PI)*24/Mathf.PI);
                        if(!warning || frame==3 || tick%3!=0)p.Box(x,y,1,1,0xffffff);
                        continue;
                    }
                    if(warning && Mathf.Abs(r-(12+frame*10))<1.6f)p.Box(x,y,1,1,0xffc7a5);
                    else p.Dot(x,y,0xffffff,(byte)(warning?45+frame*9:92));
                }
                if(!warning && kind!=CityMark.Shock)
                for(int j=0;j<13;j++)
                {
                    float a=j*2.4f;
                    int r=kind==CityMark.Ice?40:12+j*7%22;
                    int x=48+(int)(Mathf.Cos(a)*r),y=48+(int)(Mathf.Sin(a)*r);
                    int t=(j+frame)%4;
                    if(kind==CityMark.Ice)
                    {
                        p.Line(x,y,(48-x)/4,(48-y)/4,0xffffff,2);
                        p.Line(x-2,y-2,4,4,0xffffff);
                        p.Line(x+2,y-2,-4,4,0xffffff);
                    }
                    else if(kind==CityMark.Fire)
                    {
                        p.Line(x,y,t-1,4+t*2,0xff8844,4);
                        p.Line(x+1,y,1,3+t,0xffef94,2);
                    }
                    else if(kind==CityMark.Fish)
                    {
                        p.Line(x,y,5,2,0xffffff,2);
                        p.Line(x+2,y-1,0,5,0xffffff);
                        p.Box(x+5,y+2,2,2,0xffffff);
                    }
                    else
                    {
                        p.Oval(x,y+t,t+2,t+1,0xf1ffab);
                        p.Oval(x,y+t,t+1,Mathf.Max(1,t),0x6bad47,155);
                    }
                }
            }
            return sprite=p.Unit("CITY "+kind+" "+frame);
        }
    }
}
