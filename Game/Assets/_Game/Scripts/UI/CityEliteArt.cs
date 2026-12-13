using UnityEngine;

namespace Game.UI
{
    // Shared pixel grid for the game and the review gallery.
    internal sealed class CityEliteArt
    {
        internal enum Pose { Idle, Step, Stride, Ready, Cast, Special, Follow, Hurt, Down, Melt, Aim, Return }
        const int Ink=0x171724, Moss=0x829563, Dark=0x415447, Eye=0xffd64b,
            Acid=0xb3ed21, Steel=0x555975, Rim=0x9796a3, Pink=0xdc3675, Wine=0x742342,
            Cloth=0xead8bd, Rust=0x875645, Leather=0x503642;
        readonly CityPixels p=new(112,88);
        readonly Pose pose;
        bool live;
        int vertical;
        readonly int x,y,step;
        bool Ready=>pose==Pose.Ready;
        bool Cast=>pose==Pose.Cast;
        bool Special=>pose==Pose.Special;
        bool Follow=>pose==Pose.Follow;

        internal static Sprite Draw(int role,Pose pose,int vertical=0,bool live=false)
        {
            var a=new CityEliteArt(pose) { live=live, vertical=vertical };
            if(pose==Pose.Down) a.Fallen(role);
            else
            {
                if(role!=3 && pose!=Pose.Melt) a.Legs(role);
                if(role==3) a.Slime(false);
                else if(role==2 && pose==Pose.Melt) a.Slime(true);
                else if(role==0)a.Grenadier();
                else if(role==1)a.Guard();
                else a.Nurse();
                if(vertical>0 && role!=3 && pose!=Pose.Melt) a.Back(role);
                if(pose==Pose.Hurt)
                    for(int i=0;i<3;i++) a.p.Line(21,46+i*3,-7,i*4-4,0xe85242,2);
            }
            var texture=a.p.Finish($"Study {role} {pose}");
            return Sprite.Create(texture,new Rect(0,0,112,88),new Vector2(44f/112,5f/88),32,0,SpriteMeshType.FullRect);
        }
        CityEliteArt(Pose pose)
        {
            this.pose=pose;
            step=pose==Pose.Step?1:pose==Pose.Stride?-1:0;
            x=44+(pose==Pose.Hurt?-6:Ready?-3:Cast?4:Follow?6:step);
            y=step!=0?2:Ready?-3:Follow?-5:0;
            p.Oval(44,5,24,3,Ink,140);
        }
        void Ball(int a,int b,int w,int h,int fill,int light)
        {
            p.Oval(a,b,w,h,Ink);
            p.Oval(a,b,w-1,h-1,fill);
            p.Oval(a-1,b+1,w-2,h-2,light);
            p.Line(a-w/2,b+h-3,w/2,-1,0xb99478);
        }
        void Limb(int a,int b,int c,int d,int r,int fill,int light)
        {
            for(int i=0;i<3;i++)
            {
                int s=r-i;
                int col=i==0?Ink:i==1?fill:light;
                p.Line(a-r,b-r+i,c-a,d-b,col,s*2+1);
            }
        }
        void Legs(int role)
        {
            bool slim=role==2;
            foreach(int i in new[]{1,-1})
            {
                int foot=44+i*((slim?8:11)+step*4+(Follow?6:0)), h=step*i>0?4:0;
                Limb(x+i*6,24+y,foot,11+h,slim?3:6,slim?Dark:0x302737,slim?Moss:0x494352);
                p.Frame(foot-4,5+h,slim?10:14,8,0x42343b,Ink,0x8e6956);
                p.Box(foot-3,6+h,slim?8:12,2,0x272433);
                if(slim)p.Box(foot-2,14+h,5,3,Cloth);
                else p.Box(foot-4,14+h,7,3,role==0?Dark:Steel);
            }
        }
        void Eyes(int a,int b)
        {
            foreach(int i in new[]{-1,1})
            {
                p.Frame(a+4*i-2,b,5,6,0xc26c17);
                p.Box(a+4*i-1,b+2,2,3,Eye);
                p.Box(a+4*i-1,b+3,1,2,0xfffee2);
            }
        }
        void Tank(int a,int b,int h)
        {
            p.Frame(a-5,b,11,h,0x66931f,Ink,0xe1ff67);
            p.Box(a-3,b+3,5,h-6,Acid);
            p.Box(a-3,b+h-8,2,4,0xf5ffbe);
            foreach(int v in new[]{b,b+h-3}) p.Frame(a-6,v,13,4,Steel,Ink,Rim);
            p.Frame(a-3,b+h,7,4,Steel);
        }
        void Grenadier()
        {
            int b=35+y;
            p.Oval(x-19,b+4,15,12,Ink);
            p.Oval(x-19,b+4,13,10,0x829444);
            p.Oval(x-19,b+4,11,8,Ink);
            p.Oval(x-17,b+9,13,16,Ink);
            p.Oval(x-17,b+9,11,14,0x637443);
            Tank(x-18,b+4,25);
            Tank(x-7,b+9,21);
            Ball(x,b,21,21,Leather,0x735046);
            Ball(x+6,b+1,13,14,Dark,Moss);
            p.Line(x-7,b+14,0,-28,Leather,4);
            p.Frame(x-18,b-14,36,7,Leather,Ink,Rust);
            p.Frame(x+2,b-14,8,7,Ink,0xc39859);
            Ball(x+6,b+15,15,14,Leather,Rust);
            p.Oval(x+9,b+13,12,11,Ink);
            p.Line(x-6,b+17,10,9,Leather,2);
            p.Line(x-3,b+13,4,8,0x392937,2);
            p.Oval(x+10,b+10,8,6,Dark);
            Eyes(x+10,b+13);
            p.Box(x+6,b+8,9,3,Ink);
            for(int i=0;i<3;i++)p.Box(x+6+3*i,b+9,2,2,0xb6b588);
            Limb(x+17,b+2,x+23,b-7,5,Dark,Moss);
            Ball(x+23,b-7,6,6,Dark,Moss);
            p.Frame(x+3,b-3,9,3,Leather);
            p.Box(x+8,b-6,2,4,0xa54134);
            for(int i=0;i<2;i++)Tank(x-11+i*11,b-18,11);
            int a=Ready?x-27:Cast?x+30:Special?x+20:x-22;
            int k=Ready?b+24:Cast?b+7:Special?b:x==44?b-10:b-8;
            Limb(x-14,b+5,a,k,6,Dark,Moss);
            Ball(x-15,b+6,10,10,Leather,0x714842);
            p.Line(x-19,b+5,4,6,0xe89628);
            p.Box(x-15,b+6,1,2,Eye);
            p.Box(x-22,b+8,2,2,0xa47756);
            p.Line(x+1,b+24,5,2,0xa57557);
            p.Line(x+9,b+26,6,-5,0x624244,2);
            p.Line(x-15,b+11,4,-6,0xe89628);
            p.Box(x-19,b+5,9,1,0xe89628);
            Ball(a,k,7,7,Dark,Moss);
            for(int i=0;i<3;i++)p.Box(a-3+i*3,k-5,1,3,Dark);
            if(Ready)Tank(a,k+2,12);
            p.Box(x-21,b+14+(pose==Pose.Step?4:0),2,3,0xf5ffbe);
            if(Cast&&!live){p.Line(81,50,12,5,0x66931f,2);Tank(99,50,12);}
            if(!live && (Special||Follow))
                for(int i=0;i<2;i++)
                {
                    int u=72+i*23,v=Special?9+i*3:7;
                    p.Oval(u,6,11,2,0x77ab19);
                    Ball(u,v+2,9,6,0x65941b,Acid);
                    p.Box(u-3,v,2,4,Ink); p.Box(u+3,v,2,4,Ink);
                    p.Box(u-5,v+4,3,2,0xf9ffae);
                    p.Oval(u+7,v+11,2,2,Acid);
                }
        }
        void Guard()
        {
            int b=39+y,a=x+(Follow?9:2);
            Ball(x,b,21,22,0x252535,0x39394d);
            for(int i=-1;i<=1;i++)p.Frame(x+i*10-5,b-13,10,10,Leather,Ink,0x977150);
            Ball(a,b+15,14,14,Dark,Moss);
            Eyes(a+3,b+13);
            p.Frame(a-6,b+7,15,6,0x333139,Ink,Steel);
            Ball(a-2,b+23,15,10,0x313442,Steel);
            p.Frame(a-9,b+18,26,6,0x383949,Ink,Rim);
            p.Box(a-7,b+12,15,6,Ink);
            Eyes(a,b+12);
            p.Box(a-10,b+27,8,2,Rim);
            p.Box(a+2,b+26,3,2,0x767892);
            p.Box(a+7,b+24,2,2,0x997256);
            p.Box(a-4,b+20,10,1,0x727692);
            p.Frame(a-16,b+11,8,11,Steel,Ink,Rim);
            Ball(x-15,b+6,11,11,0x303047,Steel);
            p.Oval(x-16,b+7,5,5,Cloth); p.Oval(x-16,b+7,3,3,Steel);
            int u=x+(Ready?17:Follow?24:21);
            if(!live) for(int j=0;j<49;j++)
            {
                int left=u-12+(Ready?j/6:Follow?j/9:0), top=b-30+j;
                int inset=j<2||j>46?2:0;
                p.Box(left+inset,top,27-2*inset,1,Ink);
                if(j==0||j==48) continue;
                p.Box(left+inset+1,top,25-2*inset,1,j==47?Rim:0x48434f);
                p.Box(left+2,top,2,1,Rim);
                if(j<16)for(int z=4;z<25;z++)if((z-j+20)%10<5)p.Box(left+z,top,1,1,0xd78c27);
                if(j>=34&&j<=40)p.Box(left+5,top,18,1,Ink);
                if(j==38)p.Box(left+7,top,11,1,Steel);
                if(j>15 && j<32)p.Box(left+5+j%3,top,2,1,0x703d42);
                if(j==26||j==18)p.Box(left+10,top,2,2,0x925847);
                if(j==32)p.Box(left+6,top,16,1,Rim);
                if(j==3||j==44)p.Box(left+22,top,2,2,Cloth);
            }
            int h=Cast||Special||pose==Pose.Aim?b+1:b-11;
            Limb(x-17,b-1,x-10,h,6,Dark,Moss);
            Limb(x-10,h,x+4,h,4,Leather,Rust);
            int end=Cast||Special||pose==Pose.Aim?x+42:x+10;
            Limb(x+2,h,end,Cast||Special||pose==Pose.Aim?h:h-8,4,0x363241,Rim);
            p.Line(x+1,h,end-x-1,Cast||Special||pose==Pose.Aim?0:-8,Ink,2);
            p.Frame(end-1,(Cast||Special||pose==Pose.Aim?h:h-8)-4,5,8,Ink,Steel);
            p.Frame(x-12,h-5,11,10,Steel);
            if(Cast)
            {
                p.Line(end+5,h,12,0,0xff8024,4);
                p.Line(end+5,h,8,6,Eye,2);
                p.Line(end+5,h,7,-5,Eye,2);
                p.Box(end+5,h,7,3,0xfffcd3);
            }
            if(Follow)for(int i=0;i<4;i++)p.Oval(10+i*5,7+i%2*4,5,3,0xaf9079);
        }
        void Nurse()
        {
            int b=31+y,a=x+(Special?10:4);
            for(int i=0;i<5;i++)
            {
                int t=x-7-i*3;
                Limb(x,b+12,t,b+i*3,3,Wine,0xb42b60);
            }
            for(int i=0;i<21;i++)
            {
                int r=8+Mathf.Abs(i-12)/2;
                p.Box(x-r,b-13+i,2*r+1,1,Ink);
                if(i==0)continue;
                p.Box(x-r+1,b-13+i,2*r-1,1,0xb38a89);
                p.Box(x-r+3,b-13+i,r,1,Cloth);
            }
            p.Frame(x-9,b-4,19,4,Leather);
            p.Line(x-6,b-11,4,4,Wine,2);
            p.Box(x+6,b-9,3,2,Wine);
            Ball(a,b+13,12,12,Wine,Pink);
            Ball(a+2,b+11,9,10,Dark,Moss);
            Eyes(a+3,b+10);
            p.Frame(a-2,b+5,10,5,Cloth,Leather);
            p.Line(a-6,b+20,-3,-18,Wine,3);
            p.Line(a+10,b+17,3,-12,Wine,2);
            p.Frame(a-12,b+20,22,10,Cloth,Ink,0xfff6db);
            p.Box(a-2,b+21,3,8,Wine); p.Box(a-5,b+24,9,3,Wine);
            int k=Cast?b+4:Ready?b+13:b-6;
            int hand=Cast?x+23:x+15;
            if(!Special)
            {
                Limb(x+7,b+2,hand,k,4,0xa3797b,Cloth);
                Ball(hand,k,4,4,Dark,Moss);
            }
            if(!live && (Cast||Ready))
            {
                for(int i=0;i<27;i++)
                    p.Box(hand+i,k+Mathf.RoundToInt(4*Mathf.Sin(i*.28f)),1,3,i%9<3?Wine:Cloth);
                Ball(hand+28,k+3,6,6,Wine,Cloth);
                p.Oval(hand+28,k+3,3,3,Wine);p.Oval(hand+28,k+3,1,1,Cloth);
            }
            int h=Special?b:b-8,grip=Special?x+26:x-17;
            Limb(x-8,b+3,Special?x-15:grip,Special?b-4:h,4,0xa67977,Cloth);
            if(Special)
            {
                Ball(x-15,b-4,4,4,Dark,Moss);
                Limb(x+7,b+2,grip,h,3,0xa67977,Cloth);
                p.Frame(x+16,h-3,4,7,Wine);
            }
            p.Line(a-5,b+17,-3,-5,0xff7992,2);
            p.Line(a-3,b+20,5,-2,Wine);
            p.Box(a-9,b+23,2,4,0xc79588);
            p.Box(x-5,b-3,3,3,0xe7a863);
            p.Box(x+2,b-10,2,5,Wine);
            p.Box(x-10,b-9,2,3,0xb03652);
            Ball(grip,h,5,5,Dark,Moss);
            if(!Follow)
            {
                int dir=Special?1:-1;
                Limb(grip+5*dir,h,grip+16*dir,h-(Special?0:7),3,Wine,Pink);
                p.Frame(grip-2+(Special?6:-7),h-5,3,11,Rim);
                if(Special)
                {
                    p.Frame(grip+7,h-4,12,9,0xefa3b7,Ink,Cloth);
                    p.Box(grip+9,h-2,9,4,Pink);
                    for(int i=0;i<3;i++)p.Box(grip+10+i*3,h+1,1,2,Wine);
                }
                p.Line(grip+19*dir,h-(Special?0:7),6*dir,Special?0:-4,Cloth);
            }
            else for(int i=0;i<3;i++)
                for(int j=0;j<16;j++) p.Box(x+22+j-j*j/24,b+10-i*5-j,2,2,Pink);
            if(Ready||Special)
            {
                p.Oval(x,6,24,3,Pink,110);
                for(int i=-1;i<=1;i+=2)p.Line(x+23*i,6,0,13,Pink);
            }
        }
        void Slime(bool rose)
        {
            int w=rose?19:10, h=rose?12:6;
            int color=rose?Pink:Acid;
            p.Oval(44,6,w+4,3,color);
            Ball(44,6+h,w,h,rose?Wine:0x66931f,color);
            Eyes(44,6+h);
            if(rose)
            {
                p.Frame(35,26,18,8,Cloth);
                p.Box(42,27,3,6,Wine); p.Box(40,29,7,2,Wine);
            }
        }
        void Back(int role)
        {
            int b=y+(role==2?44:role==1?54:50);
            Ball(x+5,b,role==2?12:15,12,Ink,role==2?Wine:role==1?Steel:Leather);
            if(role==0){Tank(x-6,b-21,23);Tank(x+6,b-21,23);}
            if(role==1)p.Frame(x-8,b-21,21,17,Steel,Ink,Rim);
            if(role==2)p.Frame(x-8,b+7,23,9,Cloth);
        }
        internal static Sprite Shield()
        {
            var a=new CityEliteArt(Pose.Idle);
            for(int j=0;j<49;j++)
            {
                a.p.Box(31,j+5,27,1,Ink);
                if(j==0 || j==48) continue;
                a.p.Box(32,j+5,25,1,j==47?Rim:0x48434f);
                a.p.Box(33,j+5,2,1,Rim);
                if(j<16)for(int z=4;z<25;z++)if((z-j+20)%10<5)a.p.Box(31+z,j+5,1,1,0xd78c27);
                if(j>=34&&j<=40)a.p.Box(36,j+5,18,1,Ink);
                if(j==38)a.p.Box(38,j+5,11,1,Steel);
                if(j>15 && j<32)a.p.Box(36+j%3,j+5,2,1,0x703d42);
                if(j==3||j==44)a.p.Box(53,j+5,2,2,Cloth);
            }
            return Sprite.Create(a.p.Finish("CITY Shield"),new Rect(31,5,27,49),Vector2.one*.5f,32);
        }
        void Fallen(int role)
        {
            int accent=role==0?Acid:role==1?Steel:Pink;
            p.Oval(47,6,33,4,accent);
            Ball(41,15,23,11,Ink,role==0?Leather:role==1?Steel:Wine);
            Ball(63,12,12,8,Dark,Moss);
            Limb(44,14,30,7,4,Dark,Moss);
            if(role==0){Tank(34,18,14);Tank(47,17,13);}
            else if(role==1)p.Frame(48,6,35,6,Steel,Ink,Rim);
            else {p.Frame(65,13,16,8,Cloth);p.Box(71,14,3,6,Wine);p.Box(69,16,7,2,Wine);}
        }
    }
}
