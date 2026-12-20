using Game.UI;
using UnityEngine;

namespace Game.AI
{
    // All pieces share a one-pixel grid. Pivots are the start of the bone or
    // the centre of the grip. The fingers deliberately leave the heel exposed.
    internal static class OfficerInk
    {
        private const int Ink=0x100f1c, Navy=0x21233a, Blue=0x384766, Denim=0x526989,
            Sky=0x92a6b9, Gold=0xe39645, Brass=0xffdc89, Skin=0x888956,
            Olive=0x5c6643, Moss=0x393e32, Light=0xb6b576, Leather=0x593838;
        internal static readonly Sprite Sleeve, Badge, Forearm, Palm, Fingers, Handle, Slide, Magazine;

        static OfficerInk()
        {
            var p=new CityPixels(40,28);
            p.Oval(13,14,12,12,Ink);
            p.Oval(20,14,15,10,Ink);
            p.Oval(21,14,12,8,Navy);
            p.Oval(18,16,12,6,Blue);
            p.Oval(20,18,8,4,Denim);
            p.Line(24,7,3,14,Ink,2);
            p.Line(22,8,3,13,Navy,2);
            p.Line(21,15,2,6,Sky);
            p.Line(17,9,6,5,Navy,2);
            Sleeve=SpriteAt(p,"Police sleeve",12,14);

            p=new CityPixels(26,26);
            p.Oval(13,13,12,12,Ink);
            p.Oval(13,13,10,10,Navy);
            p.Oval(12,15,9,8,Blue);
            p.Oval(11,17,8,5,Denim);
            p.Line(5,18,5,3,Sky,2);
            p.Box(10,21,6,1,0xc3c4ca);
            p.Line(5,8,4,-2,Blue);
            p.Line(15,7,5,4,Blue);
            p.Frame(8,11,10,7,Gold,Ink,Brass);
            p.Oval(13,11,4,4,Ink);
            p.Oval(13,12,3,3,Gold);
            p.Box(10,13,6,3,Gold);
            p.Box(12,11,2,4,Blue);
            p.Box(11,12,4,2,Blue);
            Badge=SpriteAt(p,"Shoulder patch",13,13);

            p=new CityPixels(36,24);
            p.Oval(10,12,10,10,Ink);
            p.Oval(18,12,13,8,Ink);
            p.Oval(11,12,9,8,Moss);
            p.Oval(18,12,11,6,Olive);
            p.Oval(11,14,8,6,Olive);
            p.Oval(11,15,7,4,Skin);
            p.Oval(16,14,6,3,Skin);
            p.Line(6,16,4,2,Light);
            p.Box(6,10,3,2,Leather);
            p.Box(9,12,1,1,0xc05744);
            p.Line(12,7,5,3,Moss);
            p.Line(18,5,2,13,Ink,3);
            p.Line(21,6,2,12,Leather,2);
            p.Line(21,13,1,4,0xab6950);
            p.Box(21,10,3,3,Gold);
            Forearm=SpriteAt(p,"Forearm and cuff",9,12);

            p=new CityPixels(24,24);
            p.Oval(10,12,9,8,Ink);
            p.Oval(10,12,7,6,Moss);
            p.Oval(9,13,6,5,Olive);
            p.Oval(8,15,4,3,Skin);
            Palm=SpriteAt(p,"Palm",12,12);

            p=new CityPixels(24,24);
            p.Line(6,2,3,12,Ink,9);
            p.Line(8,4,3,10,Leather,5);
            p.Line(9,4,3,10,0xa05d40,2);
            p.Box(6,2,10,2,Navy);
            p.Box(9,4,2,1,Gold);
            Handle=SpriteAt(p,"Pistol grip",12,12);

            p=new CityPixels(24,26);
            p.Frame(6,3,9,10,Blue,Ink,Sky);
            p.Box(8,5,1,6,Sky);
            p.Box(10,11,3,1,Brass);
            p.Frame(5,1,11,4,Blue,Ink,Sky);
            Magazine=SpriteAt(p,"Magazine",12,13);

            p=new CityPixels(40,28);
            p.Frame(14,11,10,9,Ink,Ink);
            p.Box(17,13,5,4,Blue);
            p.Box(18,14,3,3,Ink);
            p.Box(5,16,25,7,Ink);
            p.Box(8,17,20,3,Navy);
            p.Box(6,23,5,4,Ink);
            p.Box(31,23,3,3,Ink);
            p.Box(32,24,1,1,Gold);
            p.Frame(5,18,31,7,Blue,Ink,Sky);
            p.Box(7,21,26,2,0xd3d9d4);
            p.Box(14,19,18,2,0x697d92);
            p.Box(17,21,7,2,Denim);
            p.Box(18,22,6,1,Sky);
            for(int j=0;j<3;j++)p.Line(7+j*2,19,1,3,Navy);
            p.Box(33,19,2,3,Navy);
            Slide=SpriteAt(p,"Slide",12,12);

            p=new CityPixels(26,26);
            p.Oval(11,13,7,6,Ink);
            p.Oval(10,13,5,5,Olive);
            p.Oval(8,13,3,4,Skin);
            p.Box(6,14,2,2,Light);
            for(int j=0;j<3;j++)
            {
                int x=11+j,y=8+3*j;
                p.Frame(x-1,y-1,8,4,j==0?Olive:Skin,Ink,j==0?Skin:Light);
                p.Box(x-1,y,2,2,Olive);
            }
            p.Line(7,14,6,3,Ink,4);
            p.Line(8,15,5,2,Skin,2);
            p.Line(9,16,3,1,Light);
            Fingers=SpriteAt(p,"Finger wrap",12,12);
        }

        private static Sprite SpriteAt(CityPixels pixels,string name,int x,int y)
        {
            var texture=pixels.Finish(name);
            var rect=new Rect(0,0,texture.width,texture.height);
            var sprite=Sprite.Create(texture,rect,new Vector2(x/rect.width,y/rect.height),1,0,SpriteMeshType.FullRect);
            sprite.name=name;
            return sprite;
        }
    }
}
