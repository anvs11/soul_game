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
