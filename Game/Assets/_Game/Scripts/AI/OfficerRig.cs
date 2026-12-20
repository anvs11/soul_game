using UnityEngine;
using UnityEngine.Rendering;

namespace Game.AI
{
    // One mirrored drawing plane in portrait pixels. Compensate for the non-square
    // torso scale so a turned barrel still points along the actual aim vector.
    internal sealed class OfficerRig
    {
        internal const float PortraitScale=1.2f;
        internal static Vector3 BodyScale=>new Vector3(.9f,1.14f,1);
        internal static int Face(Vector2 look)=>look.y>.59f?2:look.y>-.82f?1:0;

        private readonly SpriteRenderer body;
        private readonly Transform plane;
        internal readonly Arm[] Hands;

        internal OfficerRig(SpriteRenderer portrait)
        {
            body=portrait;
            plane=new GameObject("Officer pose").transform;
            plane.SetParent(body.transform,false);
            var group=plane.gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID=body.sortingLayerID;
            group.sortingOrder=body.sortingOrder+1;
            Hands=new[]{new Arm(plane,10),new Arm(plane,0)};
        }

        internal void Hide() => plane.gameObject.SetActive(false);

        // Wrist targets relative to the shoulder. South, SE, east, NE, north.
        // Mirroring swaps the leading shoulder, not the grip within the hand.
        private static readonly Vector2[] Near={
            new(-11,-22),new(20,-26),new(28,-20),new(5,34),new(-10,33)};
        private static readonly Vector2[] Far={
            new(11,-22),new(24,-21),new(34,-8),new(27,19),new(10,33)};

        internal struct Shot
        {
            internal float At;
            internal Vector2 Direction;
            internal bool Fired;
        }

        internal void Draw(Vector2 aim,bool firing,int step,float elapsed,float reload,float salute, Shot[] shots=null,float clock=0)
        {
            plane.gameObject.SetActive(true);
            float sign=body.flipX?-1:1;
            var scale=body.transform.localScale;
            float aspect=scale.y/scale.x;
            plane.localScale=new Vector3(sign,1/aspect,1)/body.sprite.pixelsPerUnit;
            plane.localPosition=(body.sprite.rect.size*.5f-body.sprite.pivot)/body.sprite.pixelsPerUnit;
            float angle=Mathf.Atan2(aim.y,Mathf.Abs(aim.x))*Mathf.Rad2Deg;
            float rear=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.92f,aim.y));
            float t=Mathf.Clamp((angle+90)/45,0,4);
            int k=Mathf.Min(3,(int)t);
            float vertical=Mathf.SmoothStep(0,1,1-Mathf.Abs(aim.x)/.6f);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                int physical=sign>0?i:1-i;
                Shot shot=shots==null?default:shots[physical];
                float age=shots==null?elapsed:shot.Fired?clock-shot.At:10;
                float kick=Mathf.Clamp01(1-age/(.105f+physical*.022f));
                float call=physical==1 && !firing?Mathf.Sin(Mathf.PI*salute):0;
                var shoulder=new Vector2(side*(25+4*Mathf.Abs(aim.y)),3*aspect);
                var keys=i==0?Near:Far;
                Vector2 reach=Vector2.Lerp(keys[k],keys[k+1],t-k);
                // The leading hand travels in an arc between low and high
                // ready. A straight blend here would fold it into the shoulder.
                if(i==0 && k==2)
                {
                    float lift=Mathf.SmoothStep(0,1,t-k);
                    float sweep=Vector2.SignedAngle(keys[k],keys[k+1])*lift;
                    reach=(Vector2)(Quaternion.Euler(0,0,sweep)*keys[k].normalized)*
                        Mathf.Lerp(keys[k].magnitude,keys[k+1].magnitude,lift);
                }
                float pitch=angle;
                if(!firing)
                {
                    reach=new Vector2(i==0?14:26,-22+side*6+step*side+aim.y*4);
                    pitch=angle*.15f-4;
                }
                float drop=0;
                if(reload>=0)
                {
                    float lift=Mathf.Sin(Mathf.PI*Mathf.Clamp01(reload*1.35f-.35f*physical));
                    reach=new Vector2(i==0?16:27,-28+lift*8+aim.y*3);
                    pitch=-20+lift*30+angle*.12f;
                    drop=lift*lift;
                }
                if(!firing)
                {
                    reach=Vector2.Lerp(reach,new Vector2(side*13,-20+drop*6),vertical);
                    pitch=Mathf.Lerp(pitch,-90,vertical);
                }
                // North is foreshortened. Both wrists travel out beside the
                // epaulettes, with the near hand trailing on the rear diagonals.
                float turn=Mathf.Abs(aim.x);
                float low=firing?0:8+4*drop;
                Vector2 away=new Vector2(side*17+turn*(side<0?-5:8),-4-low+side*(4*turn+step*1.6f));
                if(firing && i==0 && angle>0)
                    reach=Vector2.Lerp(new Vector2(28,-20),new Vector2(6,-23),rear);
                reach=Vector2.Lerp(reach,away,rear);
                if(!firing)pitch=Mathf.Lerp(pitch,58-24*drop,rear);
                reach+=new Vector2(-4,12)*call;
                reach-=new Vector2(Mathf.Abs(aim.x),aim.y)*kick*4;
                // During the flash retain the direction of the actual projectile.
                if(shot.Fired && age<.055f)
                    pitch=Mathf.Atan2(shot.Direction.y,sign*shot.Direction.x)*Mathf.Rad2Deg;
                else pitch+=kick*13+call*56;
                Hands[physical].Pose(shoulder,reach,side,pitch,drop,vertical,rear);
            }
        }

        internal sealed class Arm
        {
            private const float Upper=17, Lower=19;
            private readonly SpriteRenderer sleeve, forearm, magazine, patch, palm, slide;
            internal readonly SpriteRenderer Grip, Fingers;
            internal Vector3 Shoulder=>sleeve.transform.position;
            internal Vector3 Elbow=>forearm.transform.position;
            internal Vector3 Wrist=>forearm.transform.TransformPoint(Vector3.right*Lower);
            internal Vector3 Muzzle=>slide.transform.TransformPoint(new Vector3(24,8));
            internal Vector2 Barrel=>slide.transform.TransformVector(Vector3.right).normalized;

            internal Arm(Transform root,int order)
            {
                sleeve=Part(root,OfficerInk.Sleeve,order);
                forearm=Part(root,OfficerInk.Forearm,order+1);
                patch=Part(root,OfficerInk.Badge,order+2);
                palm=Part(root,OfficerInk.Palm,order+3);
                magazine=Part(palm.transform,OfficerInk.Magazine,order+4);
                Grip=Part(palm.transform,OfficerInk.Handle,order+5);
                slide=Part(palm.transform,OfficerInk.Slide,order+6);
                Fingers=Part(palm.transform,OfficerInk.Fingers,order+7);
            }

            private static SpriteRenderer Part(Transform parent,Sprite art,int order)
            {
                var r=new GameObject(art.name).AddComponent<SpriteRenderer>();
                r.transform.SetParent(parent,false);
                r.sprite=art;
                r.sortingOrder=order;
                return r;
            }

            internal void Pose(Vector2 shoulder,Vector2 reach,float side,float pitch,float eject,float vertical,float rear)
            {
                // Cosine rule with a fixed pole per arm. Restrict the inside elbow
                // angle to 40..160 degrees, never stretch or invert either link.
                float cos=Mathf.Clamp((Upper*Upper+Lower*Lower-reach.sqrMagnitude)/(2*Upper*Lower),
                    Mathf.Cos(160*Mathf.Deg2Rad),Mathf.Cos(40*Mathf.Deg2Rad));
                float length=Mathf.Sqrt(Upper*Upper+Lower*Lower-2*Upper*Lower*cos);
                Vector2 axis=reach.sqrMagnitude>.001f?reach.normalized:Vector2.down;
                float along=(length*length+Upper*Upper-Lower*Lower)/(2*length);
                Vector2 elbow=shoulder+axis*along+side*Vector2.Perpendicular(axis)*
                    Mathf.Sqrt(Mathf.Max(0,Upper*Upper-along*along));
                // Pick the outside pole in the rear view. Project the sleeve into
                // depth rather than raising the entire arm above the cap.
                Vector2 wrist=shoulder+Vector2.Lerp(axis*length,reach,rear);
                elbow=Vector2.Lerp(elbow,shoulder+new Vector2(side*11,-14+reach.y*.26f),rear);
                patch.sortingOrder=sleeve.sortingOrder+(rear>.55f?9:2);
                slide.transform.localScale=new Vector3(1-.48f*rear,1,1);
                Place(sleeve.transform,shoulder,elbow);
                patch.transform.localPosition=shoulder;
                Place(forearm.transform,elbow,wrist);
                forearm.transform.localScale=new Vector3(Mathf.Lerp(1,Vector2.Distance(elbow,wrist)/Lower,rear),1,1);
                Transform hand=palm.transform;
                hand.localRotation=Quaternion.Euler(0,0,pitch);
                // The wrist sits four pixels behind the grip, under the palm.
                hand.localPosition=(Vector3)wrist+hand.localRotation*(Vector3.right*4);
                // Foreshorten the side view towards a centred top view through vertical.
                slide.transform.localPosition=Vector3.down*(8*vertical);
                magazine.transform.localPosition=new Vector2(-3,-14)*eject;
            }

            private static void Place(Transform part,Vector2 from,Vector2 to)
            {
                part.localPosition=from;
                part.localRotation=Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,to-from));
            }
        }
    }
}
