using System.Collections;
using Game.Actors;
using Game.Combat;
using Game.Encounters;
using Game.StreetMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed partial class FixedStreetMapPlayTests
    {
        [UnityTest]
        public IEnumerator CityArt_Silhouettes()
        {
            yield return StartMap();
            var hero=Object.FindFirstObjectByType<StreetMapScreen>().Player;
            hero.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1,protectionSecondsOverride:100));
            MovePlayer(hero,new Vector2(0,-2));
            string[] types={EnemyTypes.CartPusher,EnemyTypes.MarketButcher,EnemyTypes.Cleaner,
                EnemyTypes.Clerk,EnemyTypes.ManholeThrower,EnemyTypes.RatThrower};
            var actors=new Game.AI.CityDistrictEnemy[types.Length];
            for(int i=0;i<types.Length;i++)actors[i]=District(types[i],new Vector2((i-2.5f)*2.1f,2));
            yield return null;
            yield return null;
            var camera=Camera.main;
            var mask=camera.cullingMask;
            var clear=camera.clearFlags;
            var background=camera.backgroundColor;
            var originals=new System.Collections.Generic.List<(SpriteRenderer r,Color color,int layer)>();
            try
            {
                foreach(var actor in actors)
                foreach(var r in actor.GetComponentsInChildren<SpriteRenderer>())
                {
                    if(r.name is not ("CITY District" or "Held item" or "Shoulder" or "Forearm" or "District fingers"))continue;
                    originals.Add((r,r.color,r.gameObject.layer));
                    r.color=Color.black;
                    r.gameObject.layer=30;
                }
                camera.cullingMask=1<<30;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=Color.white;
                CaptureCity(Vector2.up*2,"silhouettes",3.9f);
            }
            finally
            {
                foreach(var part in originals){part.r.color=part.color;part.r.gameObject.layer=part.layer;}
                camera.cullingMask=mask;
                camera.clearFlags=clear;
                camera.backgroundColor=background;
            }
            float old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.05f;
                for(int i=0;i<48;i++)
                {
                    yield return null;
                    CaptureCity(Vector2.zero,"crowd-"+i.ToString("D2"),6.5f,960);
                }
            }
            finally {Time.captureDeltaTime=old;}
            foreach(var actor in actors)Kill(actor);
        }

        [UnityTest]
        public IEnumerator CityArt_Districts()
        {
            yield return StartMap();
            var hero=Object.FindFirstObjectByType<StreetMapScreen>().Player;
            hero.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1,protectionSecondsOverride:100));
            float old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.05f;
                int id=0;
                foreach(string type in new[]{EnemyTypes.CartPusher,EnemyTypes.MarketButcher,EnemyTypes.Cleaner,
                    EnemyTypes.Clerk,EnemyTypes.ManholeThrower,EnemyTypes.RatThrower})
                {
                    MovePlayer(hero,Vector2.zero);
                    var actor=District(type,Vector2.right*3);
                    for(int i=0;i<60;i++)
                    {
                        yield return null;
                        CaptureCity(Vector2.right*1.5f,"zone-"+id+"-"+i.ToString("D2"),2.4f,640);
                    }
                    Assert.That(actor.transform.Find("CITY District").GetComponent<SpriteRenderer>().sprite,Is.Not.Null);
                    Kill(actor);
                    id++;
                }
            }
            finally {Time.captureDeltaTime=old;}
        }

    }
}
