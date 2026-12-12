using UnityEngine;

namespace Game.UI
{
    internal static class ShelterArt
    {
        private const int Ink=0x181923, Edge=0x28232b, Lamp=0xffdb88, Brass=0xcd8950, Aqua=0x84e4d7;
        internal static Texture2D Floor(int room,int width,int height)
        {
            int w=width*32,h=height*32;
            var p=new CityPixels(w+32,h+80);
            int x=16,y=16;
            p.Frame(3,4,w+26,h+74,0x353039,Ink,0x64504a);
            p.Frame(10,9,w+12,h+61,0x29232a,Ink);
            var rng=new System.Random(room+37);
            int tile=room==0 ? 16 : 32;
            for(int j=0;j<h;j+=tile)
            for(int i=0;i<w;i+=32)
            {
                int col=(room==0?0x704338:room==1?0x414044:0x353e47)+rng.Next(0,8)*0x10101;
                p.Box(x+i,y+j,31,tile-1,col);
                p.Box(x+i,y+j+tile-2,31,1,col+0x090909);
                for(int n=0;n<6;n++) p.Box(x+i+rng.Next(22),y+j+rng.Next(tile-1),rng.Next(2,10),1,col-0x050506);
                if(room==2) p.Box(x+i+2,y+j+2,2,2,0x252b34);
            }
            // Bonded brick wall, copper pipes, bolted lintel, sagging cables.
            int top=y+h;
            for(int j=0;j<5;j++)
            for(int i=0;i<w;i+=24)
                p.Box(x+i+(j%2)*12,top+j*10,Mathf.Min(22,w-i-(j%2)*12),9,
                    (room==0?0x713e35:0x45323a)+rng.Next(11)*0x10101);
            p.Frame(x,top-5,w,8,0x332935,Ink,0x73554a);
            p.Frame(x,top+36,w,10,0x723e31,Ink,0xbd7951);
            for(int i=0;i<w;i+=64)
            {
                p.Frame(x+i,top+34,8,14,0x49545b,Ink,0x899397);
                for(int n=0;n<64;n++) p.Box(x+i+n,top+31-(int)(9*Mathf.Sin(n*Mathf.PI/64)),1,2,Ink);
            }
            for(int i=0;i<2;i++)
            {
                int a=i==0?3:x+w;
                p.Frame(a,15,13,h+54,0x42404a,Ink,0x9a7454);
                for(int j=0;j<h;j+=32) p.Box(a+2,16+j,9,3,Ink);
                if(room==1 || i!=room/2) p.Box(a,top-h/2-32,13,64,0x4f4542);
            }
            if(room==0 || room==1)
            {
                int rw=room==0?183:225,rh=room==0?76:94;
                int a=x+w/2-rw/2,b=y+h/2-rh/2;
                for(int j=0;j<5;j++) p.Frame(a+j*4,b+j*4,rw-8*j,rh-8*j,room==0?0x974737:0x285257,
                    j%2==0?0x482e32:0xc38b58);
                for(int i=0;i<rw-50;i+=17)
                    for(int j=0;j<rh-44;j+=16) p.Line(a+24+i,b+20+j,5,5,room==0?0xbb6142:0x396669,2);
            }
            for(int i=0;i<2;i++)
            {
                int a=x+48+i*(w-96);
                p.Frame(a-19,top+12,38,10,0x544040,Ink,0x897575);
                p.Box(a-15,top+14,30,4,room==2?Aqua:Lamp);
                p.Glow(a,top+10,100,room==2?0x71bde0:0xffac51,.31f);
            }
            if(room==0) p.Glow(157,h-42,214,0xff9638,.39f);
            if(room==2) p.Glow(240,h-82,219,0xff6a18,.52f);
            if(room==1) p.Glow(336,h,180,0x78ded6,.25f);
            return p.Finish("Подвал "+room);
        }

        internal static Texture2D Item(string id,int w,int h,int level=0)
        {
            var p=new CityPixels(w,h);
            int mid=w/2;
            void Steel(int x,int y,int a,int b)=>p.Frame(x,y,a,b,0x424854,Ink,0x838388);
            void Wood(int x,int y,int a,int b)=>p.Frame(x,y,a,b,0x854732,0x2d1f25,0xe29b59);
            void Book(int x,int y,int c) {p.Frame(x,y,7,17,c);p.Box(x+1,y+11,5,2,Lamp);}
            void Person(int x,int y,int coat,int hair)
            {
                p.Oval(x,y+3,13,3,Ink);
                for(int k=-1;k<=1;k+=2)
                {
                    p.Frame(x+k*5-4,y+2,9,11,0x322c34,Ink,0x60606a);
                    p.Frame(x+k*10-3,y+11,7,12,coat,Ink,0xbf8656);
                    p.Box(x+k*10-2,y+11,4,4,0xd38754);
                }
                p.Frame(x-9,y+9,19,17,coat,Ink,0x96a499);
                p.Box(x-6,y+11,3,12,0x42343b);
                p.Box(x+4,y+11,3,12,0x42343b);
                p.Frame(x-8,y+18,18,6,0x985139);
                p.Frame(x-10,y+23,21,17,0xf2bc76,Ink,0xffdf9a);
                p.Box(x-9,y+24,18,3,0xba6746);
                p.Box(x-6,y+28,3,5,Ink);p.Box(x+4,y+28,3,5,Ink);
                p.Frame(x-11,y+34,23,9,hair,Ink,0x9c9885);
                p.Frame(x-8,y+41,17,5,hair,Ink,0xafa585);
                p.Box(x-9,y+31,3,6,hair);
                p.Box(x+6,y+34,3,3,Lamp);
            }
            if(id=="pad" || id=="handle")
            {
                p.Oval(mid,mid,mid-1,mid-1,0x86cabb);
                p.Oval(mid,mid,mid-4,mid-4,id=="pad"?0x223b44:0x549884);
                if(id=="pad") for(int i=-1;i<=1;i+=2)
                {
                    p.Box(mid-2,mid+50*i,5,5,Aqua);
                    p.Box(mid+50*i,mid-2,5,5,Aqua);
                }
            }
            else if(id=="passage")
            {
                p.Box(0,0,w,h,Edge);
                for(int i=0;i<8;i++) p.Box(0,i*8,w,7,0x665145+i%2*0x090806);
                for(int i=0;i<2;i++)
                {
                    p.Frame(3+i*(w-8),0,5,h,0x3c393d,Ink,Brass);
                    p.Box(4+i*(w-8),3,3,6,Lamp);
                    p.Box(4+i*(w-8),h-9,3,6,Lamp);
                }
            }
            else if(id=="player"||id=="guest") Person(mid,0,id=="player"?0x329d87:0x77566a,0x35434d);
            else if(id=="fire")
            {
                for(int i=0;i<7;i++)
                {
                    int z=(i*17+level*13)%22;
                    p.Oval(5+i*6,7+z/2,4,7+z/2,0xff7222);
                    p.Oval(5+i*6,5+z/4,3,4+z/4,0xffdb52);
                    p.Box(5+i*6,22+z,2,3,Lamp);
                }
            }
            else
            {
                p.Oval(mid,4,mid-1,4,0x211c26);
                switch(id)
                {
                    case "exit":
                        Steel(1,4,w-2,h-5);
                        for(int i=0;i<2;i++)
                        {
                            int x=14+i*51;
                            p.Frame(x,6,50,h-15,0x28414a,Ink,0x749298);
                            for(int j=0;j<3;j++) p.Frame(x+4,10+j*19,42,16,0x25353d,0x1c2933,0x365764);
                            p.Frame(i==0?4:w-11,24,7,35,Aqua);
                            p.Frame(x+19,h-9,15,6,Lamp);
                        }
                        for(int i=0;i<2;i++)
                        {
                            int d=i==0?1:-1;
                            p.Line(mid-d*20,18,d*40,40,Ink,6);
                            p.Line(mid-d*15,23,d*35,35,0xffe6aa,4);
                            p.Line(mid-d*20,31,d*13,-13,Brass,3);
                        }
                        p.Glow(mid,39,65,Aqua,.18f);
                        break;
                    case "map":
                        Wood(1,4,w-2,h-5);
                        for(int i=0;i<7;i++) p.Box(3,8+i*8,w-6,1,0x653231);
                        p.Frame(11,13,w-22,h-20,0xd5b87a,0x583625,0xffebad);
                        for(int i=0;i<5;i++) p.Oval(23+20*i,34+(i%2)*8,9,12-i,0x95a574);
                        for(int i=0;i<81;i+=3)
                        {
                            int y=36+(int)(9*Mathf.Sin(i*.13f));
                            p.Box(23+i,y,2,2,0x664234);

                        }
                        for(int i=0;i<5;i++) p.Oval(23+i*20,36+(int)(9*Mathf.Sin(i*2.6f)),3,3,Ink);
                        for(int i=0;i<40;i++) p.Box(23+(int)(9*Mathf.Cos(i*.16f)),36+(int)(9*Mathf.Sin(i*.16f)),2,2,0xc53324);
                        p.Frame(w-14,4,10,14,0x366257,Ink,Aqua);
                        break;
                    case "sofa":
                    case "seat":
                        bool sofa=id=="sofa";
                        int c=sofa?0x38625c:0x703849;
                        p.Frame(3,5,w-6,h-9,c,Ink,sofa?0x719489:Brass);
                        for(int i=0;i<(sofa?3:1);i++)
                        {
                            int part=(w-14)/(sofa?3:1);
                            p.Frame(7+i*part,11,part,21,c,Edge,0xc88d65);
                            p.Frame(7+i*part,32,part,18,c,Edge,0x92755b);
                        }
                        for(int i=0;i<2;i++) p.Frame(1+i*(w-10),9,9,28,c,Ink,Brass);
                        if(sofa) {Person(41,6,0xa65236,0x493640);Person(151,6,0x476483,0x9d5a40);}
                        else {Person(mid,7,0x3c3547,0x28273a);p.Frame(mid-4,9,10,9,Brass);p.Box(mid-1,11,3,4,Ink);}
                        break;
                    case "bed":
                        Wood(1,3,w-20,h-6);
                        p.Frame(6,11,w-30,h-20,0xc09968,Ink,0xffdf96);
                        for(int i=0;i<2;i++) p.Frame(9,17+33*i,25,27,0xe3c8a4,0x8c5c45,0xffe8c1);
                        p.Frame(36,9,65,77,0x9b4436,Edge,0xffaf63);
                        p.Box(39,10,7,74,0xf2b56c);
                        for(int i=0;i<6;i++) p.Box(50+i*9,13,2,70,0xb15238);
                        Wood(107,48,21,31);
                        p.Box(116,56,3,15,Ink);p.Oval(117,72,10,7,Lamp);
                        p.Glow(116,70,56,0xffbd56,.56f);
                        break;
                    case "plant":
                        p.Frame(6,3,20,19,0xc4693e,Ink,Lamp);
                        p.Frame(3,17,26,6,0xbc5037,Ink,Brass);
                        for(int i=0;i<3+level*2;i++)
                        {
                            int a=5+(i*11)%23,b=27+i*3;
                            p.Line(15,21,a-15,b-21,0x4c8149,2);
                            p.Oval(a,b,5,4,i%2==0?0x94bb56:0x3b914e);
                        }
                        if(level>1) p.Oval(17,45,5,4,0xff8254);
                        break;
                    case "forge":
                        Steel(18,4,92,90);Steel(46,84,38,44);
                        for(int i=0;i<7;i++) Steel(8+i*3,59+i*6,112-i*6,7);
                        p.Frame(24,7,80,54,0x84392b,Ink,Brass);
                        p.Oval(mid,33,30,21,0x351e24);p.Box(34,11,60,22,0x351e24);
                        for(int i=0;i<8;i++) Steel(i*16,3,16,12);
                        p.Glow(mid,29,60,0xff6a0a,.63f);
                        break;
                    case "terminal":
                    case "vending":
                    case "capsule":
                        Steel(4,4,w-8,h-7);
                        p.Frame(9,15,w-18,h-25,0x122637,Ink,Aqua);
                        if(id=="capsule")
                        {
                            p.Oval(mid,43,17,23,0x357682);
                            p.Oval(mid,40,10,13,0x245262);
                            p.Box(mid-12,36,3,19,Aqua);
                        }
                        else if(id=="vending")
                        {
                            for(int j=0;j<3;j++) for(int i=0;i<4;i++) Book(13+i*9,25+j*19,i%2==0?0xa64c33:0x396e78);
                        }
                        else
                        {
                            p.Oval(mid,39,6,6,Aqua);p.Oval(mid,28,12,5,Aqua);
                        }
                        p.Box(15,9,14,3,Lamp);p.Glow(mid,h/2,43,Aqua,.15f);
                        break;
                    default:
                        Wood(0,5,w,h-8);
                        p.Frame(3,13,w-6,h-19,0x603e33,Ink,0xcf9259);
                        if(id=="album")
                        {
                            for(int i=0;i<2;i++)
                            {
                                int x=18+31*i;
                                p.Frame(x,20,31,32,0xffdc98,Ink);
                                p.Box(x+4,28,22,19,level>i?0x56898e:0xb39973);
                                if(level>i) p.Oval(x+16,40,4,4,Lamp);
                            }
                        }
                        else if(id=="shelf")
                        {
                            for(int i=0;i<7;i++) Book(4+i*8,14,i%2==0?0x638976:0x984838);
                            Steel(89,15,34,21);p.Box(92,27,27,3,Aqua);
                            for(int i=0;i<level;i++) p.Oval(66+13*i,24,6,8,Lamp);
                        }
                        else
                        {
                            Steel(5,14,w-10,h-24);
                            for(int i=0;i<3;i++)
                            {
                                int x=13+i*17;
                                p.Box(x,24,4,23,0xbe7546);
                                if(i==0) p.Frame(x-6,41,16,7,0xb5c4ba);
                                if(i==1) {p.Box(x-3,35,3,11,0xacb9bb);p.Box(x+4,35,3,11,0xacb9bb);p.Box(x,35,5,5,0xacb9bb);}
                                if(i==2) p.Line(x,33,8,12,0xbdc9bf,4);
                            }
                            if(id=="rack")
                            {
                                p.Frame(63,19,23,30,0x547971,Ink,Aqua);
                                p.Box(69,43,11,6,0x242936);
                                p.Box(65,26,19,3,0x263e40);
                                p.Frame(95,21,50,24,0x283744);
                            }
                            if(id=="bench")
                            {
                                p.Frame(62,14,49,22,0x32748e,Ink,Aqua);
                                p.Line(67,21,29,8,Aqua,2);
                                p.Frame(7,50,w-14,7,Aqua);
                            }
                            if(id=="rack" && level>0)
                            {
                                p.Frame(104,32,31,9,0x738a8d,Ink,Lamp);
                                p.Frame(106,24,8,11,0x9d613a);
                            }
                        }
                        break;
                }
            }
            return p.Finish(id);
        }
    }
}
