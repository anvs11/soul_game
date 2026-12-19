using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.UI
{
    internal static class CityIcons
    {
        private static readonly Dictionary<(string,CityTier),Sprite> Variants=new();
        internal static Sprite Get(string id,CityTier tier=CityTier.I)
        {
            if(Variants.TryGetValue((id,tier),out var icon) && icon!=null) return icon;
            var p=new CityPixels(24,24);
            const int ink=0x141721,white=0xfff6d7,steel=0x748fa2,gold=0xf6b948;
            switch(id)
            {
                case "Shadow":
                    p.Oval(12,12,11,10,0x12141b,45);
                    p.Oval(12,12,9,8,0x12141b,82);
                    p.Oval(12,12,7,6,0x12141b,115);
                    break;
                case "Spark":
                    for(int i=-1;i<=1;i+=2)
                    for(int j=-1;j<=1;j+=2)
                        p.Line(11+i*4,11+j*3,i*5,j*6,white,2);
                    p.Oval(12,12,3,3,gold);
                    break;
                case "Coins":
                    for(int i=0;i<3;i++)
                    {
                        int x=i==0?11:i==1?6:16,y=i==0?10:4;
                        for(int h=0;h<=(i==0?6:3);h+=3)
                        {
                            p.Oval(x,y+h,6,4,ink); p.Oval(x,y+h,5,3,0xb56121);
                            p.Oval(x,y+h+1,5,2,gold);p.Box(x-3,y+h+1,3,1,white);
                        }
                    }
                    break;
                case "Crystal":
                    for(int y=1;y<23;y++)
                    {
                        int r=Mathf.Min(10,Mathf.Min(y*2/3+1,24-y));
                        p.Box(11-r,y,r*2+1,1,ink);
                        p.Box(12-r,y,r*2-1,1,0x7040b1);
                        p.Box(12-r,y,r,1,0xbf81f4);
                        p.Box(11,y,r/2,1,0x965aed);
                    }
                    p.Line(5,14,5,6,white,2);
                    break;
                case "Health":
                    p.Oval(11,9,9,9,ink); p.Oval(11,9,8,8,0xc0e0df);
                    p.Frame(8,15,7,6,0xc0e0df);p.Frame(7,19,9,5,0xb96831,ink,gold);
                    p.Oval(11,8,7,6,0x971c39);p.Oval(11,9,7,5,0xed4140);
                    p.Box(10,5,3,9,white);p.Box(7,8,9,3,white);p.Line(5,12,2,2,white,2);
                    break;
                case "Armor":
                    for(int i=0;i<21;i++)
                    {
                        int w=i<9?2+i:i<18?10:28-i;
                        p.Box(11-w,i+1,w*2+1,1,ink);
                        if(i==0||i==20)continue;
                        p.Box(12-w,i+1,w*2-1,1,steel);
                        if(i<3||i>17)continue;
                        p.Box(14-w,i+1,w*2-5,1,0x2362a6);
                        p.Box(14-w,i+1,w-2,1,0x25badd);
                    }
                    p.Line(6,13,4,4,white);p.Box(3,18,2,2,white);p.Box(18,18,2,2,white);
                    break;
                case "Ammo":
                    for(int x=3;x<20;x+=6)
                    {
                        p.Frame(x,8,6,12,0xc4722c,ink,gold);
                        p.Frame(x+1,18,4,5,0xff8840); p.Box(x+1,12,2,6,white);
                    }
                    p.Frame(1,2,22,12,0x253754,ink,steel);p.Box(3,4,18,5,0x34537a);
                    p.Box(8,5,8,3,gold);p.Box(4,8,2,2,white);
                    break;
                case "Knife":
                    p.Frame(0,9,11,5,0xa35e34);p.Frame(8,7,4,9,gold);
                    for(int i=0;i<12;i++)
                    {
                        int h=i<7?6:13-i;
                        p.Box(12+i,14-h,1,h+1,ink);p.Box(12+i,15-h,1,h-1,steel);
                        p.Box(12+i,15-h,1,1,white);
                    }
                    break;
                case "Katana":
                    p.Frame(0,9,8,5,0x51379a);
                    p.Frame(6,7,3,9,gold);
                    for(int i=9;i<24;i++)
                    {
                        int rise=i<19?0:(i-17)/2;
                        p.Box(i,9+rise,1,i==23?2:5,ink);
                        p.Box(i,10+rise,1,i==23?1:3,0x785ddb);
                        p.Box(i,10+rise,1,1,white);
                    }
                    break;
                case "Hammer":
                    p.Frame(0,9,23,5,0xad643e,ink,0xf6c48b);
                    p.Frame(13,2,9,19,0x364052,ink,steel);
                    p.Box(14,4,2,14,0x596171);p.Box(14,18,6,2,0xc0caca);
                    p.Box(1,10,5,3,0x5d3632);
                    break;
                case "Bow":
                    p.Line(7,1,0,21,0xcdbb95);
                    for(int k=-1;k<=1;k+=2)
                    {
                        p.Line(6,11+10*k,9,-7*k,ink,3);
                        p.Line(7,12+10*k,9,-7*k,0xd99051);
                    }
                    p.Frame(14,8,5,9,0x77412e,ink,gold);
                    goto case "Arrow";
                case "Arrow":
                    p.Box(2,11,20,2,0xc99054);
                    p.Line(2,9,3,2,white,2); p.Line(2,13,3,-2,white,2);
                    for(int j=0;j<5;j++)p.Box(18+j,8+j,1,9-2*j,steel);
                    p.Box(18,12,5,1,white);
                    break;
                case "SubmachineGun":
                case "Carbine":
                case "Rifle":
                case "Shotgun":
                    bool shortGun=id=="SubmachineGun", pump=id=="Shotgun";
                    int wood=shortGun?steel:0xb86538;
                    p.Frame(0,8,7,7,wood,ink,0xe39c61);
                    p.Frame(5,10,shortGun?15:19,5,0x35384a,ink,steel);
                    p.Frame(6,9,9,7,0x495065,ink,0x909ca4);
                    p.Line(7,9,-2,-5,ink,3);
                    if(pump) p.Frame(12,8,8,4,wood);
                    else p.Line(11,8,id=="Rifle"?3:1,shortGun?-6:-4,ink,4);
                    if(id=="Carbine") p.Frame(7,15,7,4,steel);
                    if(id=="Rifle") p.Box(15,10,5,4,wood);
                    break;
                case "Gun":
                    p.Frame(5,3,7,13,0x674433,ink,gold);p.Frame(10,8,7,6,0x29303c);
                    p.Frame(3,11,21,8,0x41586b,ink,0xc6d8cf);p.Box(5,13,5,2,steel);
                    p.Box(20,12,3,4,ink);p.Box(18,18,2,2,gold);
                    break;
                case "Anvil":
                    p.Frame(5,2,15,5,steel);p.Frame(9,5,7,11,steel);
                    for(int j=0;j<7;j++)p.Box(7-j,10+j,12+j,1,steel);
                    p.Box(1,16,21,2,white);p.Box(10,9,6,2,0x35485d);
                    break;
                default: throw new System.ArgumentException(id);
            }
            if(tier!=CityTier.I)
            {
                bool a=tier==CityTier.A,b=tier==CityTier.B;
                int trim=a?0x74e7d2:b?0xff9461:gold;
                switch(id)
                {
                    case "Knife":
                    case "Katana":
                        bool longEdge=id=="Katana";
                        for(int x=1;x<7;x+=2)p.Line(x,10,1,2,trim);
                        p.Frame(6,5,4,13,0xa76536,ink,gold);
                        if(a)
                        {
                            // Fast recovery / longer combo window: swept knuckle guard.
                            p.Line(1,8,6,-3,ink,3);p.Line(1,9,6,-3,trim);
                            p.Line(10,14,9,longEdge?2:0,trim);
                        }
                        if(b)
                        {
                            for(int x=10;x<22;x++)
                            {
                                int h=longEdge?(x-10)/3:(22-x)/3;
                                p.Box(x,13,1,3+h,ink);p.Box(x,13,1,2+h,steel);
                                p.Box(x,14+h,1,1,white);
                            }
                            p.Line(10,12,10,longEdge?2:0,trim);
                        }
                        break;
                    case "Hammer":
                        p.Frame(10,6,6,11,0x775044,ink,gold);
                        for(int x=1;x<=8;x+=3)p.Box(x,9,1,5,0x432637);
                        if(a)for(int x=12;x<22;x+=4)p.Frame(x,0,4,6,steel,ink,trim);
                        if(b){p.Frame(9,14,15,9,steel,ink,trim);p.Frame(11,1,13,6,0x474459,ink,white);}
                        break;
                    case "Bow":
                        p.Frame(13,6,6,12,0x77412e,ink,trim);
                        for(int i=-1;i<=1;i+=2)
                            if(a)p.Frame(4,9+i*9,6,6,trim);
                            else if(b)p.Line(10,11+i*7,5,-4*i,trim,4);
                        break;
                    default:
                        bool pistol=id=="Gun",scope=id=="Carbine",pump=id=="Shotgun";
                        int top=pistol?18:15;
                        p.Frame(3,top-1,8,4,0x555c71,ink,steel);
                        p.Frame(14,top-6,9,5,0x394251,ink,white);
                        for(int i=14;i<22;i+=3)p.Box(i,top-5,1,3,trim);
                        if(a && (scope||pistol))
                        {
                            p.Frame(5,top,12,5,0x414459,ink,trim);
                            p.Frame(15,top-1,4,7,0x568b92,ink,white);
                            p.Frame(19,top-7,5,8,steel,ink,white);
                        }
                        else if(a && pump)p.Frame(8,5,16,5,0x78443a,ink,trim);
                        else if(a){p.Oval(13,5,6,5,ink);p.Oval(13,5,4,3,steel);p.Box(12,4,2,3,trim);}
                        if(b)
                        {
                            p.Frame(0,6,6,10,0x835035,ink,trim);
                            p.Frame(9,top,6,5,0x35384a,ink,trim);
                            p.Frame(20,top-6,4,7,0x545365,ink,steel);
                        }
                        break;
                }
            }
            return Variants[(id,tier)]=p.Unit(tier==CityTier.I?id:id+" "+tier);
        }

        internal static void Mark(GameObject obj,string id,CityTier tier=CityTier.I)
        {
            if(obj.TryGetComponent<SpriteRenderer>(out var source))
            {
                source.forceRenderingOff=true;
                var art=new GameObject("CITY "+id).AddComponent<SpriteRenderer>();
                art.transform.SetParent(obj.transform,false);
                art.sortingOrder=source.sortingOrder+1;
                art.sortingLayerID=source.sortingLayerID;
                art.sprite=Get(id,tier);
                art.gameObject.AddComponent<CityBob>();
            }
        }
    }

    internal sealed class CityBob:MonoBehaviour
    {
        private Vector3 origin;
        private void Start() => origin=transform.localPosition;
        private void Update() => transform.localPosition=origin+Vector3.up*(.035f*Mathf.Sin(Time.time*3));
    }
}
