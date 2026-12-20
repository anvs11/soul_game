using System;
using System.Collections.Generic;
using Game.Actors;
using Game.Combat;
using Game.UI;
using UnityEngine;

namespace Game.StreetMap
{
    // This is the interactive street prop. Supply barrels and the boss-room barrel are distinct.
    [DisallowMultipleComponent, RequireComponent(typeof(DamageReceiver))]
    internal sealed class CityStreetDrum : MonoBehaviour
    {
        internal const float Delay=.9f, Range=2.05f;
        [SerializeField, Range(0,1)] private float enemyFactor=.25f;
        [SerializeField, Min(0)] private float playerAmount=20;
        internal bool Armed {get; private set;}
        internal int Blasts {get; private set;}
        private bool spent;
        private Func<bool> canAct;
        private SpriteRenderer shell, ring;
        private static Sprite circle;
        private float time;
        private DamageReceiver contact;
        internal void Bind(Func<bool> active, SpriteRenderer skin)
        {
            canAct=active; shell=skin; contact=GetComponent<DamageReceiver>();
            contact.DamageApplied+=OnHit;
        }
        private void OnDestroy(){if(contact!=null)contact.DamageApplied-=OnHit;}
        private void OnHit(DamageResult result){if(result.Applied) Arm();}
        internal void Arm()
        {
            if(spent||Armed||canAct==null||!canAct())return;
            Armed=true; time=0;
            if(circle==null)
            {
                var p=new CityPixels(64,64);
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {
                    float d=new Vector2(x-31.5f,y-31.5f).magnitude;
                    if(d>=29&&d<31.6f)p.Dot(x,y,0xffac55,242);
                    else if(d<29)p.Dot(x,y,0xff702e,34);
                }
                circle=p.Unit("CITY drum warning radius");
            }
            ring=new GameObject("Drum warning").AddComponent<SpriteRenderer>();
            ring.transform.position=transform.position; ring.transform.localScale=Vector3.one*Range*2;
            ring.transform.SetParent(transform,true); ring.sprite=circle; ring.sortingOrder=5;
        }
        // Projectiles come through DamageReceiver; the scripted jump has its own landing callback.
        // Ordinary walking or sliding a player into the shell must not count as an attack.
        private void OnCollisionEnter2D(Collision2D hit)
        {
            var actor=hit.collider.GetComponentInParent<ActorIdentity>();
            if(actor!=null && actor.Faction==CombatFaction.Enemy && hit.relativeVelocity.sqrMagnitude>=64f)Arm();
        }
        internal static void Landing(Vector2 point,float radius)
        {
            foreach(var c in Physics2D.OverlapCircleAll(point,radius,LayerMask.GetMask("World")))
                if(c.TryGetComponent<CityStreetDrum>(out var drum))drum.Arm();
        }
        private void Update() => Step(Time.deltaTime);
        internal void Step(float dt)
        {
            if(!Armed)return;
            if(!canAct()){Armed=false;spent=true;if(ring!=null)ring.enabled=false;return;}
            time+=dt;
            if(Blasts==0 && time<Delay)
            {
                float pulse=.55f+.45f*Mathf.Abs(Mathf.Cos(time*13));
                ring.color=new Color(1,pulse,.7f,1);
                return;
            }
            if(Blasts==0)
            {
                Blasts=1;
                ring.color=new Color(1,.32f,.11f); if(shell!=null)shell.enabled=false;
                foreach(var c in GetComponents<Collider2D>()) c.enabled=false;
                var unique=new HashSet<DamageReceiver>();
                foreach(var c in Physics2D.OverlapCircleAll(transform.position,Range))
                {
                    if(!canAct())break;
                    var actor=c.GetComponentInParent<ActorIdentity>();
                    if(actor==null||actor.Faction==CombatFaction.Neutral)continue;
                    var hp=actor.GetComponent<DamageReceiver>();
                    if(hp==null||hp.IsDead||!unique.Add(hp))continue;
                    var delta=(Vector2)(actor.transform.position-transform.position);
                    if(delta.sqrMagnitude>Range*Range)continue;
                    bool wall=false;
                    foreach(var hit in Physics2D.RaycastAll(transform.position,delta.normalized,delta.magnitude,LayerMask.GetMask("World")))
                        if(!hit.collider.isTrigger && hit.collider.gameObject!=gameObject && hit.collider.GetComponentInParent<ActorIdentity>()==null){wall=true;break;}
                    if(!wall)hp.ApplyDamage(new DamagePacket(-1,playerAmount*(actor.Faction==CombatFaction.Enemy?enemyFactor:1)));
                }
            }
            if(time<Delay+.20f)return;
            Armed=false;spent=true;ring.enabled=false;
        }
    }
}
