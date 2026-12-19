using Game.Combat;
using UnityEngine;

namespace Game.Actors
{
    internal sealed class CityBurn : MonoBehaviour
    {
        private DamageReceiver receiver;
        private SpriteRenderer glow;
        private int sourceId, ticks;
        private float untilTick;

        private bool poisoned;
        private static readonly Sprite[] Frames=new Sprite[8];
        internal void Ignite(int source, bool toxic=false)
        {
            poisoned=toxic;
            sourceId = source;
            if (ticks == 0) untilTick = .56f;
            ticks = toxic ? 5 : 3;
            if (receiver == null) receiver = GetComponent<DamageReceiver>();
            if (glow == null)
            {
                glow = new GameObject("CITY Status").AddComponent<SpriteRenderer>();
                glow.transform.SetParent(transform, false);
                glow.sortingOrder = 12;
            }
            Animate();
            glow.enabled = true;
        }

        private void Animate()
        {
            float sx = Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.x));
            float sy = Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.y));
            if (glow != null) glow.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);
            int frame=(int)(Time.time*12)%4, key=frame+(poisoned?4:0);
            if(Frames[key]==null)
            {
                var p=new Game.UI.CityPixels(32,40);
                for(int j=0;j<6;j++)
                {
                    int x=j%2==0?3+j:29-j, y=4+(j*9+frame*4)%30;
                    if(poisoned)
                    {
                        p.Oval(x,y,2,2,0x68bb31);
                        p.Box(x-1,y,2,2,0xeaff72);
                    }
                    else
                    {
                        p.Oval(x,y,2,3,0xf05221);
                        p.Line(x,y,(frame+j)%3-1,4,0xff9632,2);
                        p.Box(x,y-1,2,3,0xffef87);
                    }
                }
                Frames[key]=p.Unit("CITY status "+key);
            }
            glow.sprite=Frames[key];
        }

        private void LateUpdate()
        {
            if (ticks > 0 && glow != null && glow.enabled) Animate();
        }

        private void FixedUpdate()
        {
            if (ticks == 0) return;
            if (receiver.IsDead) { OnDisable(); return; }
            untilTick -= Time.fixedDeltaTime;
            if (untilTick > 0) return;
            --ticks;
            untilTick += .56f;
            receiver.StatusTick(sourceId);
            if (ticks == 0 || receiver.IsDead) OnDisable();
        }

        private void OnDisable()
        {
            ticks = 0;
            if (glow != null) glow.enabled = false;
        }
    }
}
