using Game.UI;
using UnityEngine;

namespace Game.StreetMap
{
    // Baked once at 16 pixels per tile, shared by practice and the lift route.
    // The drains, inspection hatches and landing lights are flush with the roof.
    internal static class CityRoofArt
    {
        private static Sprite deck,wreck;
        private const int Ink=0x192331, Rust=0x995647, Paint=0xc99154;

        internal static Sprite Deck()
        {
            if(deck!=null)return deck;
            var p=new CityPixels(448,384);
            var rng=new System.Random(135);
            p.Box(0,0,448,384,0x26323e);
            for(int y=0;y<384;y+=48)
            for(int x=0;x<448;x+=56)
            {
                p.Box(x+1,y+1,55,47,rng.Next(3) switch {0=>0x414d56,1=>0x3f4a54,_=>0x3c4752});
                p.Box(x+1,y+46,55,1,0x56606a);
                for(int n=0;n<12;n++)
                    p.Box(x+2+rng.Next(48),y+2+rng.Next(42),rng.Next(1,6),1,0x36434f);
                if(rng.Next(7)==1)
                {
                    p.Line(x+25,y,6,9,0x283741);
                    p.Line(x+31,y+9,-2,6,0x283741);
                    p.Line(x+29,y+15,7,5,0x283741);
                }
            }
            p.Oval(224,192,103,103,Ink);
            p.Oval(224,192,101,101,0x647079);
            p.Oval(224,192,99,99,0x303d48);
            p.Oval(224,192,94,94,0x46525b);
            p.Oval(224,192,90,90,0x364350);
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI/16;
                int x=224+Mathf.RoundToInt(97*Mathf.Cos(a)),y=192+Mathf.RoundToInt(97*Mathf.Sin(a));
                p.Frame(x-2,y-2,5,5,i%4==0?Paint:0x5a6771,Ink);
                if(i%4==0){p.Glow(x,y,14,0xff963a,.45f);p.Box(x-1,y,3,2,0xffeda4);}
            }
            for(int i=-1;i<=1;i+=2)
            {
                int y=192+i*164;
                p.Box(5,y,438,2,0x988561);
                p.Box(5,y+i*7,438,3,Ink);
                for(int x=14;x<432;x+=16)
                {
                    p.Line(x,y,5,i*6,0xb5854c,2);
                    p.Box(x,y+i*7,2,2,0x74828a);
                }
                for(int n=0;n<6;n++)
                {
                    int x=224+i*(123+n*13);
                    p.Box(x-4,190,9,3,0x9c9278);
                    p.Box(x-4,187,9,1,0x222f3a);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    int x=224+j*164;
                    int h=192+i*114;
                    p.Frame(x-27,h-21,55,43,0x313d48,Ink,0x778389);
                    p.Oval(x,h,18,18,Ink);
                    p.Oval(x,h,16,16,0x47515c);
                    for(int n=-12;n<=12;n+=4)p.Box(x-14,h+n,29,2,0x232e39);
                    p.Box(x-1,h-16,3,33,0x57616a);
                    p.Line(x+24,h+14,-5,0,Paint,2);
                    for(int k=0;k<8;k++)p.Box(x-24+k*7,h-19,2,2,0x839294);
                    for(int k=0;k<4;k++)
                    {
                        p.Frame(224+j*211-5,192+i*(20+k*34),10,24,Ink,0x55616f);
                        for(int z=2;z<22;z+=3)p.Box(224+j*211-4,192+i*(20+k*34)+z,8,1,0x4c5961);
                    }
                }
            }
            return deck=p.Unit("CITY helipad decking");
        }

        internal static Sprite Wreck()
        {
            if(wreck!=null)return wreck;
            var p=new CityPixels(144,112);
            const int metal=0x556863,rim=0x97a68e,shade=0x34434a;
            p.Oval(67,49,59,17,0x111722,140);
            p.Oval(51,46,38,19,0x1d2630);
            for(int i=0;i<15;i++)
                p.Line(23+i*7,27+i*41%54,i%4+1,i%3, i%4==0?Rust:Ink,2);
            // Skids and torn tail boom.
            p.Line(25,36,49,0,Ink,4);
            p.Line(21,40,5,-4,Ink,4);
            p.Line(28,38,42,0,metal);
            p.Line(32,38,4,10,Ink,4);p.Line(59,38,-3,10,Ink,4);
            p.Line(70,52,55,10,Ink,11);p.Line(71,54,55,10,metal,7);
            p.Line(72,59,52,10,rim);
            p.Line(108,60,-2,9,Paint,3);
            p.Line(118,62,7,15,Ink,6);p.Line(120,63,7,15,Rust,3);
            p.Line(120,57,14,15,Ink,3);p.Line(121,71,13,-13,Ink,3);
            p.Oval(128,65,3,3,Paint);
            p.Oval(50,58,34,17,Ink);p.Oval(49,60,31,14,metal);
            p.Frame(37,44,37,29,shade,Ink,rim);
            p.Frame(40,47,19,24,metal,Ink,rim);
            p.Frame(42,57,15,12,0x253442,Ink,0x7d99a2);
            p.Box(51,52,6,2,Ink);
            for(int i=0;i<4;i++)p.Line(62+i*3,59,1,8,Ink,2);
            p.Box(61,50,12,3,Paint);
            p.Oval(27,59,12,11,Ink);p.Oval(27,60,10,9,0x30485b);
            p.Line(19,63,6,4,0x90b4b1,2);p.Line(29,51,3,17,Ink,2);
            p.Line(25,55,2,5,0x779290);p.Line(27,60,-3,3,0x779290);
            p.Frame(41,73,28,6,shade,Ink,rim);
            p.Line(51,77,-3,6,Ink,5);
            p.Line(49,83,-38,12,Ink,4);p.Line(49,85,-38,12,metal,2);
            p.Line(49,83,27,-10,Ink,4);p.Line(50,85,27,-10,rim);
            p.Oval(50,85,5,4,Ink);p.Oval(49,86,3,2,rim);
            p.Line(15,96,1,-2,Paint,2);
            p.Line(73,24,38,10,Ink,5);p.Line(74,26,38,10,metal,2);
            p.Line(78,26,-1,3,Paint,2);
            p.Glow(18,50,10,0xed612f,.7f);p.Box(17,49,3,2,0xffbc68);
            return wreck=p.Unit("CITY downed helicopter");
        }
    }
}
