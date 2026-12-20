using System.Collections;
using System.IO;
using System.Linq;
using Game.Actors;
using Game.AI;
using Game.Combat;
using Game.Core;
using Game.Encounters;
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
        private static void TakeCard(CityEncounterBanner banner,string id)
        {
            var canvas=banner.ActiveCanvas;var cam=Camera.main;
            var old=canvas.renderMode; var prior=canvas.worldCamera; float dist=canvas.planeDistance;
            var previous=cam.targetTexture;var active=RenderTexture.active;var frame=RenderTexture.GetTemporary(960,540,24);
            var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
            try {
                cam.targetTexture=frame;canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();cam.Render();
                RenderTexture.active=frame;tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();
                var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../TestResults/playtest02-gallery"));
                Directory.CreateDirectory(dir);File.WriteAllBytes(Path.Combine(dir,id+".png"),tex.EncodeToPNG());
            }finally{
                canvas.renderMode=old;canvas.worldCamera=prior;canvas.planeDistance=dist;cam.targetTexture=previous;
                RenderTexture.active=active;RenderTexture.ReleaseTemporary(frame);Object.Destroy(tex);
            }
        }
        [UnityTest] public IEnumerator Playtest02_BossRibbonAndFeet([Values(0,1,2,3)] int d)
        {
            var run=boot.Coordinator;run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            run.StartRun(RunRequest.PracticeCityBoss(d));
            yield return Until(()=>run.Phase==RunPhase.InArena);
            var map=Object.FindFirstObjectByType<StreetMapScreen>();var banner=map.GetComponent<CityEncounterBanner>();
            yield return Until(()=>banner.Showing);
            Assert.AreEqual(0,map.Rooms[0].State.AliveCount);float before=Time.time;
            var hp=map.Player.GetComponent<DamageReceiver>();float health=hp.Health;var cardTime=Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(.18f);
            Assert.AreEqual(health,hp.Health);Assert.AreEqual(before,Time.time,.025f);
            var text=banner.ActiveCanvas.GetComponentsInChildren<Text>().Single(t=>t.name=="Boss name");Assert.IsNotEmpty(text.text);
            Assert.NotNull(banner.ActiveCanvas.GetComponentsInChildren<Image>().Single(i=>i.name=="Portrait").sprite);
            TakeCard(banner,"boss-"+d);
            if(d==0)banner.End(true);
            yield return Until(()=>map.Rooms[0].State.AliveCount==1);
            Assert.AreEqual(1,banner.BossCards);Assert.Greater(Time.timeScale,0);Assert.IsFalse(banner.Showing);
            if(d!=0)Assert.GreaterOrEqual(Time.realtimeSinceStartup-cardTime,.65f);
            var boss=Object.FindFirstObjectByType<CityHeavyBoss>();yield return Until(()=>boss.Portrait!=null);
            var col=boss.GetComponent<CircleCollider2D>();Assert.AreEqual(.83f,col.radius,.001f);
            var rig=map.Player.GetComponent<CityCombatFigure>();var body=map.Player.GetComponent<Rigidbody2D>();
            foreach(float sign in new[]{1f,-1f}){
                Park(body,(Vector2)boss.transform.position+Vector2.up*(1.22f*sign));
                yield return null;rig.ApplyPoseNow();bool under=sign>0;
                Assert.AreEqual(under,rig.Face.sortingOrder<boss.Portrait.sortingOrder);
                Assert.AreEqual(under,rig.Hands.MainHand.sortingOrder<boss.Portrait.sortingOrder);
                CaptureCity(boss.transform.position,"playtest02-depth-"+d+"-"+(under?"rear":"front"),3.2f,720);
            }
            Apply(boss.GetComponent<DamageReceiver>(),200);yield return null;Assert.AreEqual(1,banner.BossCards);
        }
        [UnityTest] public IEnumerator Playtest02_WrapAndHammer()
        {
            yield return StartMap();var hero=Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var rig=hero.GetComponent<CityCombatFigure>()??hero.gameObject.AddComponent<CityCombatFigure>();
            if(rig.Face==null)rig.Bind(-1);
            var w=hero.GetComponent<WeaponController>();w.SetBlade(CityBlade.Hammer);w.State.RestoreForEncounter(1,6,100,true);
            foreach(var aim in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down}){
                w.DiagnosticAim=aim;yield return null;rig.ApplyPoseNow();Assert.True(rig.Hands.HasSupport);
                float gap=Vector2.Distance(rig.Hands.MainWrist,rig.Hands.SupportWrist)/rig.Tool.transform.localScale.x;
                Assert.That(gap,Is.InRange(.17f,.19f));CaptureCity(hero.transform.position,"playtest02-hammer-"+aim.x+"-"+aim.y,1.8f,640);
            }
            var assets=Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            var nurse=(TeleportNurse)assets.CreateElite(EnemyTypes.TeleportNurse,null);
            nurse.transform.position=new Vector2(3,0);nurse.Initialize(Object.FindFirstObjectByType<TargetRegistry>(),hero);nurse.gameObject.SetActive(true);
            var status=hero.GetComponent<ActorStatusController>();var wrap=nurse.transform.Find("Unravelling bandages").GetComponent<SpriteRenderer>();
            yield return Until(()=>status.Contains(nurse.ActorId,"bind_1") && wrap.enabled);
            Assert.Greater(wrap.sortingOrder,rig.Face.sortingOrder);Assert.Greater(wrap.bounds.size.y,rig.Face.bounds.size.y*.80f);
            Assert.Less(Vector2.Distance(wrap.bounds.center,rig.Face.bounds.center),.18f);
            CaptureCity(hero.transform.position,"playtest02-mummy",1.9f,720);
            yield return Until(()=>!status.Contains(nurse.ActorId,"bind_1"));yield return new WaitForSeconds(.30f);
            Assert.False(wrap.enabled);
        }
    }
}
