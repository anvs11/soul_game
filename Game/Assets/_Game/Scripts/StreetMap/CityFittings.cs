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
