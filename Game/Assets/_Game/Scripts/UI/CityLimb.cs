using UnityEngine;
using System.Collections.Generic;

namespace Game.UI
{
    // All joint coordinates live in the actor's local space. No physics transforms.
    internal sealed class CityLimb
    {
        private static readonly Dictionary<int,Sprite> Cloth=new();
        private readonly SpriteRenderer sleeve, cuff;
        internal Vector2 Elbow { get; private set; }

        internal CityLimb(SpriteRenderer parent,int coat,int glove)
        {
            sleeve=Part(parent,"Shoulder",coat);
            cuff=Part(parent,"Forearm",glove);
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
            Elbow=shoulder+delta*.46f+bend*Mathf.Clamp01(1.25f-delta.magnitude/(width*4));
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
            r.transform.localScale=new Vector3(d.magnitude+width*.56f,width,1);
        }
    }
}
