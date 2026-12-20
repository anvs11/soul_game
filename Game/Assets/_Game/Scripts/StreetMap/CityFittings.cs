using System.Collections.Generic;
using Game.UI;
using UnityEngine;

namespace Game.StreetMap
{
    internal static class CityFittings
    {
        private static readonly Dictionary<string,Sprite> Cache=new();
        internal static Sprite Art(string key)
        {
            if(Cache.TryGetValue(key,out var result) && result!=null) return result;
            var p=new CityPixels(36,36);
            const int dark=0x192331, steel=0x657d88, cold=0xa7e3e3, wood=0xb17a4c, gold=0xffbc49;
            int[] packs={0xca5242,0xf5c354,0x6bb891,0x81b3d4,0xe68c47};
            switch(key)
            {
                case "Monitor":
                    p.Frame(12,2,16,5,steel);
                    p.Frame(16,6,6,9,steel);
                    p.Frame(1,10,34,24,0x444959,dark,steel);
                    p.Frame(4,13,28,18,0x142436);
                    p.Line(20,21,6,8,cold);
                    p.Line(20,21,-12,4,steel);
                    p.Line(20,21,-4,-7,cold);
                    p.Line(15,23,-2,5,steel);
                    p.Line(20,21,8,-3,steel);
                    p.Box(27,11,3,1,gold);
                    break;
                case "Overturned":
                    p.Frame(3,10,16,20,0x465876,dark,steel);
                    p.Frame(10,6,14,9,0x3e4357,dark,steel);
                    p.Line(18,9,9,9,steel,4);
                    for(int i=-1;i<=1;i+=2)
                    {
                        p.Line(26,18,i*7,8,steel,2);
                        p.Line(26,18,i*7,-8,steel,2);
                        p.Oval(26+i*7,26,2,2,dark);
                        p.Oval(26+i*7,10,2,2,dark);
                    }
                    break;
                case "Seep":
                    p.Oval(17,18,15,10,0x183635,175);
                    p.Oval(12,11,9,6,0x36625d,175);
                    p.Oval(20,19,14,8,0x376960,174);
                    p.Box(6,15,8,1,0x6daaa1);
                    p.Box(19,22,10,1,0x63968a);
                    p.Box(29,12,4,2,0x53958a);
                    break;
                case "Drop":
                    p.Oval(18,14,6,7,0x6dbdbf);
                    p.Line(18,15,0,13,cold,2);
                    break;
                case "Steam":
                    p.Oval(13,15,10,7,0xbde2dc,56);
                    p.Oval(23,19,10,8,0xa6c8c4,74);
                    p.Oval(15,25,9,7,0xe6eeda,64);
                    break;
                case "Coupling":
                    p.Frame(2,8,29,15,steel,dark,cold);
                    p.Frame(4,5,8,22,wood,dark,gold);
                    p.Frame(24,5,8,22,wood,dark,gold);
                    p.Oval(29,17,5,7,dark);
                    break;
                case "LampPool":
                    p.Oval(18,18,17,17,0x242020);
                    p.Glow(18,18,18,0xfffadc,1);
                    break;
                case "Glass":
                    p.Frame(0,0,36,36,0x375867,dark,cold);
                    for(int i=1;i<34;i+=17)
                    {
                        p.Frame(i,4,17,31,0x52828a,steel,cold);
                        p.Line(i+2,20,11,11,cold,2);
                        p.Line(i+2,15,12,12,0x8dbabb);
                        p.Box(i+1,5,15,5,0x365364);
                    }
                    break;
                case "Cabinet":
                    p.Frame(1,1,34,34,0x4c505a,dark,steel);
                    for(int row=0;row<3;row++)
                    for(int x=4;x<31;x+=5)
                    {
                        p.Frame(x,3+row*10,5,10,packs[(x+row)%4]);
                        p.Box(x+1,6+row*10,3,2,0xffedc4);
                    }
                    break;
                case "Sacks":
                    for(int i=0;i<2;i++)
                    {
                        int x=i==0?12:24,y=i==0?17:11;
                        p.Oval(x,y,11,11,dark); p.Oval(x,y,9,10,0x354347);
                        p.Frame(x-3,y+8,7,6,0x354347);
                        p.Box(x-4,y+9,9,2,wood);
                        p.Line(x-2,y+7,-5,-7,0x637370,2);
                    }
                    break;
                case "Refuse":
                    p.Frame(3,6,30,23,0x366254,dark,0x82aa81);
                    p.Frame(1,26,34,6,0x315045,dark,0x83a687);
                    for(int i=6;i<30;i+=6)p.Box(i,9,2,14,0x23413a);
                    p.Frame(6,2,6,6,steel);p.Frame(25,2,6,6,steel);
                    p.Frame(13,16,10,7,gold);
                    break;
                case "Pipe":
                case "PipeRun":
                    p.Frame(0,9,36,19,steel,dark,cold);
                    p.Box(0,11,36,5,0x364451);
                    p.Frame(4,6,6,25,0x826042,dark,gold);
                    if(key=="Pipe") { p.Box(12,21,24,2,0x849da4); break; }
                    p.Oval(22,18,11,11,dark); p.Oval(22,18,9,9,0xc05433);
                    p.Oval(22,18,6,6,dark); p.Box(14,17,17,3,0xdd6842);p.Box(21,10,3,17,0xdd6842);
                    p.Frame(20,16,5,5,steel);
                    p.Box(19,1,2,7,0x78b5ae);p.Box(21,3,1,5,0x3c9398);
                    p.Oval(19,1,6,1,0x559694);
                    break;
                case "Ladder":
                    for(int i=3;i<34;i+=6)p.Frame(6,i,24,4,steel,dark,cold);
                    p.Frame(4,0,5,36,0xbc804a);p.Frame(27,0,5,36,0xbc804a);
                    break;
                case "Produce":
                    p.Frame(1,2,34,32,wood,dark,gold);
                    for(int i=0;i<4;i++)for(int j=0;j<4;j++)
                    {
                        int x=6+i*8,y=6+j*7;
                        p.Oval(x,y,4,4,dark);p.Oval(x,y,3,3,i<2?0x83ac45:0xe37b30);
                        p.Box(x-1,y+1,2,1,0xffedab);
                    }
                    break;
                case "Shutter":
                case "Side":
                    for(int i=0;i<36;i+=6)
                    {
                        if(key=="Side") p.Frame(i,0,6,36,steel,dark,cold);
                        else p.Frame(0,i,36,6,steel,dark,cold);
                    }
                    for(int i=0;i<36;i+=6)
                        if(key=="Side") p.Line(11,i,13,3,gold,2);
                        else p.Line(i,11,3,13,gold,2);
                    break;
                case "Bridge":
                case "Across":
                    bool vertical=key=="Across";
                    void Slat(int x,int y,int w,int h,int color)
                    {
                        if(vertical) p.Box(y,x,h,w,color); else p.Box(x,y,w,h,color);
                    }
                    p.Box(0,0,36,36,dark);
                    for(int i=2;i<34;i+=5)
                    {
                        Slat(i,1,4,34,0x839b9b);
                        Slat(i,1,1,34,0xc0cdb7);
                    }
                    foreach(int edge in new[]{0,32})
                    {
                        Slat(edge,0,4,36,dark);
                        for(int i=0;i<36;i+=6) Slat(edge+1,i,2,3,gold);
                        foreach(int j in new[]{1,31}) Slat(edge,j,4,4,0xffef99);
                    }
                    break;
                case "Entry":
                    p.Frame(0,0,36,36,steel,dark,cold);
                    p.Box(4,0,28,32,0x101622);
                    for(int i=0;i<3;i++) p.Box(5,i*6,26,4,0x45535d+i*0x101011);
                    p.Line(11,26,6,-5,cold,2); p.Line(17,21,6,5,cold,2);
                    break;
                case "Rack":
                case "Fridge":
                    p.Frame(0,0,36,36,0x243341,dark,cold);
                    for(int r=0;r<4;r++)
                    {
                        for(int i=0;i<6;i++)
                        {
                            int x=3+i*5,y=3+r*8;
                            int color=key=="Rack"?packs[(i/2+r*2)%5]:i%2==0?0x7facbf:0xc2ded9;
                            p.Box(x,y,4,5,color); p.Box(x,y+3,4,1,0xfce6b5);
                            p.Box(x+1,y+5,2,1,color);
                        }
                        p.Box(1,2+r*8,34,1,steel);
                        p.Box(7+r*5,2+r*8,5,1,gold);
                    }
                    if(key=="Fridge")
                    {
                        p.Box(16,0,3,36,dark);
                        for(int i=0;i<2;i++) p.Line(4+i*17,13,7,10,cold,2);
                    }
                    break;
                case "FuelDrum":
                case "SupplyDrum":
                    bool fuel=key=="FuelDrum";
                    int paint=fuel?0xb74a35:0x52796b, shade=fuel?0x79382e:0x345347;
                    p.Oval(18,6,14,4,dark); p.Box(4,6,28,21,dark);
                    p.Box(6,7,24,21,shade); p.Box(9,8,17,20,paint);
                    p.Box(10,9,3,17,fuel?0xe5814d:0x8cad8a);
                    p.Oval(18,27,14,6,dark); p.Oval(18,27,12,4,steel);
                    p.Oval(18,28,10,2,fuel?0xce7e56:0x89a890); p.Oval(24,28,2,1,dark);
                    foreach(int h in new[]{9,21}) { p.Box(5,h,26,2,dark); p.Box(8,h+1,19,1,steel); }
                    if(fuel){p.Box(16,12,5,6,gold);p.Box(18,17,2,3,gold);p.Box(18,13,1,3,dark);}
                    else {p.Box(17,12,3,7,0xdedbc3);p.Box(15,14,7,2,0xdedbc3);}
                    break;
                case "Sedan":
                    p.Oval(18,16,17,15,dark);
                    for(int i=0;i<2;i++) for(int j=0;j<2;j++) p.Frame(1+27*i,4+20*j,7,8,0x33303c);
                    p.Frame(3,1,30,34,0x34615f,dark,0x92b79a);
                    p.Frame(5,3,26,30,0x5b8580,dark,0x98b598);
                    p.Frame(5,9,26,19,0x253544);
                    p.Line(8,24,5,-4,cold); p.Line(13,20,4,6,cold);
                    p.Frame(8,12,20,10,0x477370,dark,0x8db09c);
                    p.Box(6,30,6,3,0xffdb88); p.Box(24,30,6,3,0xffdb88);
                    p.Box(6,2,5,2,0xb63839); p.Box(25,2,5,2,0xb63839);
                    p.Line(21,33,-8,-4,0x6d412c,2); p.Box(1,22,4,3,dark);
                    break;
                case "Desk":
                case "Till":
                    p.Frame(0,4,36,32,key=="Till"?0x42777a:wood,dark,cold);
                    p.Box(2,7,32,23,key=="Till"?0x344354:0xd9b482);
                    p.Frame(5,18,16,11,0x64b0b0,dark,cold);
                    p.Box(11,16,4,3,dark); p.Frame(6,10,14,5,0x51566a);
                    for(int i=0;i<4;i++) p.Box(8+i*3,11,1,2,cold);
                    p.Box(24,14,8,10,0xffefcf); p.Box(25,21,5,1,steel);
                    p.Frame(26,9,5,5,0xae4940);
                    p.Frame(8,0,12,7,0x334457,dark,steel);
                    break;
                case "Partition":
                    p.Frame(0,0,36,36,0x365568,dark,0xc2dcdf);
                    p.Frame(2,6,15,24,0x628e98); p.Frame(19,6,15,24,0x628e98);
                    p.Box(6,13,5,12,0xffdba0); p.Box(24,10,6,11,0xe8ecdb);
                    break;
                case "Sofa":
                    p.Frame(0,1,36,34,0x753e3a,dark,0xe68e5c);
                    for(int i=0;i<3;i++) p.Frame(4+i*9,6,10,17,0xb25843,0x573331,0xee9565);
                    p.Box(2,12,3,15,0xd58455);p.Box(31,12,3,15,0xd58455);
                    break;
                case "Weights":
                    for(int j=0;j<2;j++)
                    {
                        p.Box(0,8+j*18,36,3,cold);
                        foreach(int x in new[]{4,25}) p.Frame(x,2+j*18,7,15,steel,dark,cold);
                    }
                    break;
                case "Wheel":
                case "Fan":
                    p.Oval(18,18,17,17,dark); p.Oval(18,18,12,12,steel);
                    p.Oval(18,18,10,10,dark);
                    for(int i=0;i<4;i++) p.Line(17,17,(i%2==0?1:-1)*6,(i<2?1:-1)*6,steel,3);
                    p.Oval(18,18,3,3,cold);
                    break;
                case "Bag":
                    p.Line(11,35,7,-7,steel);p.Line(25,35,-7,-7,steel);
                    p.Frame(7,1,22,28,0xae4034,dark,0xf19461);
                    p.Box(10,4,3,20,0xce6541);p.Box(8,19,20,3,dark);
                    break;
                case "Blocks":
                    for(int i=0;i<2;i++)
                    {
                        p.Frame(i*17,2,18,31,steel,dark,0xb8b8ac);
                        p.Box(i*17+2,14,14,10,0xa8aca1);
                        p.Line(i*17+3,9,6,13,gold,3);
                    }
                    break;
                default:
                    p.Frame(0,1,36,34,steel,dark,cold);
                    p.Frame(3,10,20,20,0x263344);
                    p.Box(5,13,15,3,0x537989);
                    p.Box(26,18,6,6,gold); p.Box(26,26,6,3,dark);
                    for(int i=0;i<4;i++) p.Box(5+7*i,4,5,2,dark);
                    break;
            }
            return Cache[key]=p.Unit(key);
        }

        internal static SpriteRenderer Place(Transform parent,string key,Vector2 position,float w,float h,int order=1)
        {
            var obj=new GameObject(key);
            obj.transform.SetParent(parent,false);
            obj.transform.position=position;
            obj.transform.localScale=new Vector3(w,h,1);
            var view=obj.AddComponent<SpriteRenderer>();
            view.sprite=Art(key);
            view.sortingOrder=order;
            return view;
        }
    }
}
