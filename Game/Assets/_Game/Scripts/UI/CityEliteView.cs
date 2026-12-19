using System.Collections.Generic;
using Game.Actors;
using Game.AI;
using Game.Combat;
using UnityEngine;
using Pose = Game.UI.CityEliteArt.Pose;

namespace Game.UI
{
    // Presentation only. Gameplay owns all clocks, hits, projectile markers and summons.
    internal sealed class CityEliteView : MonoBehaviour
    {
        static readonly Dictionary<(int, Pose, int), Sprite> cache = new();
        static Sprite shieldArt;
        EliteEnemy actor;
        DamageReceiver health;
        SpriteRenderer body, shield, mist;
        int role, order;
        float hit, death, age, stride, recovery;
        Vector2 previous;
        Pose last;
        internal Pose Current { get; private set; }

        void Awake()
        {
            actor=GetComponent<EliteEnemy>();
            health=GetComponent<DamageReceiver>();
            role=actor switch { SlimeGrenadier=>0, ShieldShotgun=>1, TeleportNurse=>2, _=>3 };
            var source=GetComponent<SpriteRenderer>();
            order=Mathf.Max(source.sortingOrder,3);
            source.forceRenderingOff=true;
            body=Layer("CITY Elite",order);
            if(role==1)
            {
                shield=Layer("CITY Shield",order+1);
                if(shieldArt==null) shieldArt=CityEliteArt.Shield();
                shield.sprite=shieldArt;
            }
            if(role==2)
            {
                mist=Layer("CITY Warp",order-1);
                mist.sprite=CityFigure.Ring(.8f);
            }
        }
        SpriteRenderer Layer(string label,int z)
        {
            var r=new GameObject(label).AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform,false);
            r.sortingOrder=z;
            return r;
        }
        void OnEnable()
        {
            health.DamageApplied+=Hurt;
            previous=transform.position;
            age=stride=hit=death=recovery=0;
            last=Pose.Idle;
        }
        void OnDisable(){health.DamageApplied-=Hurt;}
        void Hurt(DamageResult result){hit=.13f;}
        Pose Resolve(ref Vector2 look)
        {
            switch(actor)
            {
                case SlimeGrenadier g:
                    if(g.ThrowCooldown>2.12f)
                    {
                        look=g.ThrowDirection;
                        return g.ThrowCooldown>2.33f?Pose.Cast:Pose.Return;
                    }
                    if(g.ThrowCooldown<.4f)return Pose.Ready;
                    break;
                case ShieldShotgun guard:
                    look=guard.Facing;
                    if(guard.Ramming)return Pose.Follow;
                    if(guard.PreparingRam)return Pose.Ready;
                    if(guard.Firing)return Pose.Cast;
                    if(guard.Aiming)return Pose.Aim;
                    break;
                case TeleportNurse nurse:
                    if(nurse.IsSlime)return Pose.Melt;
                    if(nurse.AimingBandage || nurse.Casting)
                    {
                        look=nurse.Aim;
                        return nurse.Casting?Pose.Cast:Pose.Ready;
                    }
                    if(Time.time-nurse.InjectedAt<.15f)return Pose.Special;
                    if(nurse.Scratching)return Pose.Follow;
                    if(nurse.Recovering)return Pose.Return;
                    break;
            }
            if(last is Pose.Cast or Pose.Follow)recovery=.13f;
            if(recovery>0)return Pose.Return;
            return Pose.Idle;
        }
        void LateUpdate()
        {
            float dt=Time.deltaTime;
            if(Time.timeScale==0 || dt<=0)return;
            age+=dt;
            hit-=dt;
            recovery-=dt;
            Vector2 pos=transform.position, look=actor.Look;
            float distance=Vector2.Distance(previous,pos);
            previous=pos;
            if(distance<.5f)stride+=distance;
            bool dead=actor.IsDead;
            if(dead)death+=dt;
            var pose=dead?Pose.Down:Resolve(ref look);
            last=pose;
            if(pose==Pose.Idle)
            {
                if(distance>.0001f)pose=((int)(stride*4)%4) switch {1=>Pose.Step,3=>Pose.Stride,_=>Pose.Idle};
                if(hit>0)pose=Pose.Hurt;
            }
            Current=pose;
            int vertical=Mathf.Abs(look.y)>.707f?(look.y>0?1:-1):0;
            var key=(role,pose,vertical);
            if(!cache.TryGetValue(key,out var sprite)||sprite==null)
                cache[key]=sprite=CityEliteArt.Draw(role,pose,vertical,true);
            body.sprite=sprite;
            body.flipX=look.x<0;
            float pulse=Mathf.Sin(age*5);
            float scale=1/transform.lossyScale.x;
            float height=1+pulse*.014f;
            float lift=0;
            if(actor is MiniSlime slime)
            {
                height=Mathf.Clamp01(age*5)*(.92f+pulse*.08f);
                lift=Mathf.Sin(slime.HopProgress*Mathf.PI)*.24f;
            }
            if(dead)height=Mathf.Lerp(1.45f,1,Mathf.Clamp01(death*5));
            body.transform.localScale=new Vector3(scale,height*scale,1);
            body.transform.localPosition=Vector3.up*((role==3?-.23f:-.57f)+lift)*scale;
            body.transform.localRotation=Quaternion.Euler(0,0,dead?0:
                (look.x<0?-1:1)*(pose==Pose.Ready?9:pose==Pose.Cast?-10:pose==Pose.Return?-4:0));
            body.color=dead?new Color(1,1,1,Mathf.Clamp01(1.5f-death*2)):
                hit>0?new Color(1,.6f,.63f):Color.white;
            if(shield!=null)
            {
                shield.enabled=!dead;
                shield.transform.localScale=new Vector3(scale,scale*(1-.45f*Mathf.Abs(look.y)),1);
                shield.transform.position=pos+look*(pose==Pose.Follow?.87f:.71f)+Vector2.up*.2f;
                shield.transform.localRotation=Quaternion.Euler(0,0,-look.x*(pose==Pose.Ready?16:pose==Pose.Follow?9:0));
                shield.sortingOrder=order+(look.y>.45f?-1:1);
            }
            if(actor is TeleportNurse n)
            {
                float f=(Time.time-n.TeleportedAt)*4;
                mist.enabled=!dead && f<1;
                if(mist.enabled)
                {
                    mist.transform.position=n.TeleportOrigin;
                    mist.transform.localScale=Vector3.one*((1+f)*scale);
                    mist.color=new Color(1,.15f,.55f,1-f);
                    body.color=new Color(1,.55f+.45f*f,1,.35f+.65f*f);
                }
            }
        }
    }
}
