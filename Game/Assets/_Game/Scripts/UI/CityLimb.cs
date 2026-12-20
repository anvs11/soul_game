using UnityEngine;
using System.Collections.Generic;

namespace Game.UI
{
    // All joint coordinates live in the actor's local space. No physics transforms.
    internal sealed class CityLimb
    {
        private static readonly Dictionary<int,Sprite> Cloth=new();
        private readonly SpriteRenderer sleeve, cuff;
        private static readonly Dictionary<(int,int),Sprite> Pieces=new();

        // Separate drawings for the upper arm, the tapered forearm and the grip.
        // The middle phalanges straddle (12,12), the centre of the handle.
        internal static Sprite Piece(int kind,int color)
        {
            if(Pieces.TryGetValue((kind,color),out var cached) && cached!=null)return cached;
            const int ink=0x130f20;
            int shade=(color>>1)&0x7f7f7f;
            int rim=shade+0x736e62;
            var p=new CityPixels(24,24);
            if(kind==0)
            {
                p.Oval(9,12,9,11,ink);
                p.Oval(15,12,8,9,ink);
                p.Oval(14,12,7,7,shade);
                p.Oval(9,12,7,9,shade);
                p.Oval(10,14,7,7,color);
                p.Line(5,17,5,2,rim,2);
                p.Line(11,5,4,12,ink,2);
                p.Line(14,9,3,7,rim);
                p.Box(7,11,3,3,shade);
            }
            else if(kind==1)
            {
                p.Oval(9,12,9,10,ink);
                p.Oval(14,12,9,7,ink);
                p.Oval(10,12,8,8,shade);
                p.Oval(15,12,7,5,shade);
                p.Oval(9,14,7,6,color);
                p.Oval(14,13,6,4,color);
                p.Line(5,16,5,2,rim,2);
                p.Line(13,5,3,13,ink,3);
                p.Line(15,6,3,11,0x684343,2);
                p.Box(16,12,3,3,0xf5b05c);
                p.Line(6,10,4,-2,shade);
            }
            else
            {
                p.Oval(10,12,9,9,ink);
                p.Oval(10,12,7,7,shade);
                p.Oval(8,14,5,5,color);
                p.Box(5,15,4,2,rim);
                for(int j=0;j<3;j++)
                {
                    int x=9+j,y=5+4*j;
                    p.Frame(x,y,11-j,5,j==0?shade:color,ink,rim);
                    p.Box(x+1,y+1,3,2,shade);
                }
                p.Line(6,15,7,3,ink,5);
                p.Line(7,15,6,3,color,3);
                p.Line(8,17,5,2,rim);
            }
            return Pieces[(kind,color)]=p.Unit("CITY limb "+kind);
        }
        internal Vector2 Elbow { get; private set; }

        internal CityLimb(SpriteRenderer parent,int coat,int glove)
        {
            sleeve=Part(parent,"Shoulder",coat);
            cuff=Part(parent,"Forearm",glove);
            sleeve.sprite=Piece(0,coat);
            cuff.sprite=Piece(1,glove);
        }

        internal static SpriteRenderer Part(SpriteRenderer relative,string name,int color)
        {
            var r=new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(relative.transform.parent,false);
            r.sortingLayerID=relative.sortingLayerID;
            if(!Cloth.TryGetValue(color,out var sprite)||sprite==null)
            {
                var p=new CityPixels(12,12);
                p.Frame(0,1,12,10,color,0x151422);
                p.Box(1,2,10,2,0x31273a);
                p.Box(2,8,7,1,0xaca18b);
                p.Box(8,3,2,5,0x48363c);
                sprite=Cloth[color]=p.Unit("CITY joint");
            }
            r.sprite=sprite;
            r.enabled=false;
            return r;
        }

        internal void Hide()=>sleeve.enabled=cuff.enabled=false;

        internal void Pose(Vector2 shoulder,Vector2 wrist,Vector2 bend,float width,int order)
        {
            var delta=wrist-shoulder;
            // Project a flexed elbow onto the drawing plane. Foreshorten near the
            // chest and open the joint gradually for thrusts and full extension.
            float half=delta.magnitude*.5f, bone=1.48f*width;
            float arch=Mathf.Sqrt(Mathf.Max(0,bone*bone-half*half));
            Elbow=shoulder+delta*.5f+bend.normalized*(.76f*arch+.16f*width);
            Segment(sleeve,shoulder,Elbow,width,order);
            Segment(cuff,Elbow,wrist,width*.84f,order);
        }

        private static void Segment(SpriteRenderer r,Vector2 a,Vector2 b,float width,int order)
        {
            r.enabled=true;
            r.sortingOrder=order;
            var d=b-a;
            r.transform.localPosition=(a+b)*.5f;
            r.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            r.transform.localScale=new Vector3(d.magnitude+width*.76f,width,1);
        }
    }
}
