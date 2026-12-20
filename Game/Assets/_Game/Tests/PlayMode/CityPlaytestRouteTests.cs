using System.Collections;
using System.Linq;
using Game.Actors;
using Game.Combat;
using Game.Core;
using Game.StreetMap;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    public sealed partial class FixedStreetMapPlayTests
    {
        [UnityTest] public IEnumerator Playtest01_ShelterStreetKnifeAndEvacuation()
        {
            var run=boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            HomeScreen Home()=>Object.FindFirstObjectByType<HomeScreen>();
            Button Button(string label)=>Home().GetComponentsInChildren<Button>().Last(b=>b.GetComponentInChildren<Text>()?.text==label);
            Button("Убежище и выезд").onClick.Invoke();
            yield return null;
            var enter=Button("Через дверь в CITY");
            Assert.AreEqual(Image.Type.Sliced,enter.image.type);
            enter.onClick.Invoke();
            yield return Until(()=>run.Phase==RunPhase.InArena,run.Error);
            var screen=Object.FindFirstObjectByType<StreetMapScreen>();
            Assert.IsTrue(run.CurrentRequest.UseCityLayoutVariants);
            var hero=screen.Player;
            var drum=screen.GetComponentsInChildren<CityStreetDrum>().First();
            Assert.IsFalse(drum.GetComponent<SpriteRenderer>().enabled);
            Assert.IsTrue(drum.GetComponentInChildren<CityProp>().GetComponent<SpriteRenderer>().enabled);
            var car=screen.GetComponentsInChildren<CityProp>().First(p=>p.transform.parent!=null&&p.transform.parent.name=="Сгоревшая машина");
            Assert.IsFalse(car.transform.parent.GetComponent<SpriteRenderer>().enabled);
            CaptureCity(drum.transform.position,"playtest-street-drum",4,960);
            CaptureCity(car.transform.position,"playtest-street-car",4,960);
            var ctl=hero.GetComponent<WeaponController>();var rig=hero.GetComponent<CityCombatFigure>();
            var input=SetSewerTestInput(hero);
            ctl.SetBlade(CityBlade.Knife);ctl.State.RestoreForEncounter(1,6,100,true);
            foreach(var dir in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.one.normalized}){
                foreach(bool walking in new[]{false,true}){
                    ctl.DiagnosticAim=dir;input.Move=walking?dir:Vector2.zero;
                    yield return null;rig.ApplyPoseNow();Assert.IsTrue(rig.Hands.MainHand.enabled);
                    int n=rig.Hands.MainHand.transform.parent.GetComponentsInChildren<SpriteRenderer>().Count(r=>r.name=="Forearm"&&r.enabled);
                    Assert.AreEqual(dir.y==0?1:2,n,dir+" "+walking);
                }
                CaptureCity((Vector2)hero.transform.position+Vector2.up*.2f,"playtest-knife-"+dir.x+"-"+dir.y,1.8f,640);
            }
            ctl.SetBlade(CityBlade.Katana);ctl.State.RestoreForEncounter(1,6,100,true);ctl.DiagnosticAim=Vector2.right;
            yield return null;rig.ApplyPoseNow();Assert.True(rig.Hands.HasSupport);
            var heroHealth=hero.GetComponent<DamageReceiver>();
            heroHealth.ApplyDamage(new DamagePacket(-1,10000));yield return Until(()=>run.Phase==RunPhase.Home);
            Assert.True(Home().IsShowingResult);var view=Home().GetComponentInChildren<CityDepartureView>(true);
            Assert.False(view.IsRescuing);int balance=run.Stage5.Session.Snapshot.Profile.ConfirmedCrystals;
            Button("В убежище").onClick.Invoke();Assert.True(view.IsRescuing);
            Button("Пропустить заставку").onClick.Invoke();yield return null;
            Assert.False(view.IsRescuing);Assert.False(Home().IsShowingResult);
            Assert.AreEqual(balance,run.Stage5.Session.Snapshot.Profile.ConfirmedCrystals);
        }
    }
}
