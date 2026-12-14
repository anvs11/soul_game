using System.Collections;
using Game.Combat;
using Game.StreetMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed partial class FixedStreetMapPlayTests
    {
        [UnityTest]
        public IEnumerator CityArt_Hands()
        {
            yield return StartVisualPreview("Арсенал и прыгун");
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var hero=map.Player;
            var input=SetSewerTestInput(hero);
            var controller=hero.GetComponent<WeaponController>();
            float old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.05f;
                for(int id=0;id<9;id++)
                {
                    bool blade=id<3;
                    if(blade)controller.SetBlade((CityBlade)id);
                    else controller.EquipCityFirearm((CityFirearm)(id-3),false,1,6);
                    controller.State.RestoreForEncounter(1,6,100,blade);
                    input.Move=Vector2.right;
                    yield return null;
                    input.Move=Vector2.zero;
                    for(int i=0;i<50;i++)
                    {
                        input.Attack=i>=3 && i<(id==8?23:id==1?15:5);
                        yield return null;
                        CaptureCity(hero.transform.position+Vector3.up*.2f,"item-"+id+"-"+i.ToString("D2"),1.85f,640);
                    }
                    Assert.That(controller.State.IsMelee,Is.EqualTo(blade));
                    if(!blade) Assert.That(controller.State.Magazine+controller.State.ReserveAmmo,Is.EqualTo(6));
                }
            }
            finally {input.Attack=false;Time.captureDeltaTime=old;}
        }
    }
}
