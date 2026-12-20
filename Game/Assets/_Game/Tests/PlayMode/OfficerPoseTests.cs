using System.Collections;
using System.IO;
using Game.AI;
using Game.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class OfficerPoseTests
    {
        private const int Size=192;
        private const int MaskLayer=30;
        private Camera camera;
        private Texture2D pixels;
        private Scene studio;

        [UnityTest]
        public IEnumerator CityArt_OfficerPortraitStudio()
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Pixel contact needs a graphics device.");
            studio=SceneManager.CreateScene("CITY Officer portrait studio");
            var body=InStudio<SpriteRenderer>("Officer");
            body.sortingOrder=3;
            body.transform.position=new Vector3(256,256,0);
            camera=InStudio<Camera>("Isolated camera");
            camera.enabled=false;
            camera.orthographic=true;
            camera.orthographicSize=3;
            camera.allowHDR=camera.allowMSAA=false;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.targetTexture=RenderTexture.GetTemporary(Size,Size,24,RenderTextureFormat.ARGB32);
            pixels=new Texture2D(Size,Size,TextureFormat.RGBA32,false);
            var rig=new OfficerRig(body);
            CheckRotation(body,rig);
            string folder=Path.Combine(CityVisualDiagnostics.ResultsRoot(),"officer",CityVisualDiagnostics.RunId);
            Directory.CreateDirectory(folder);
            using var log=new StreamWriter(Path.Combine(folder,"contact.csv"));
            log.WriteLine("frame,arm,overlap,visible,shoulderX,shoulderY,elbowX,elbowY,wristX,wristY,gripX,gripY");
            string[] states={"aim","idle","shot","reload"};
            foreach(string state in states)
            for(int i=0;i<8;i++)
            {
                Vector2 dir=Quaternion.Euler(0,0,i*45)*Vector2.right;
                bool reload=state=="reload";
                body.flipX=dir.x<0;
                body.sprite=HeavyFrames.Body(0,1,OfficerRig.Face(dir),0,reload,false);
                body.transform.localScale=OfficerRig.BodyScale;
                body.transform.position=new Vector3(256,256,0);
                CityBossScaleStudy.ApplyScale(body,OfficerRig.PortraitScale);
                camera.transform.position=body.transform.position+Vector3.back*10;
                rig.Draw(dir,state=="aim" || state=="shot",0,state=="shot"?.012f:2,reload?.45f:-1,0);
                string label=state+"-"+i;
                var clean=Render();
                File.WriteAllBytes(Path.Combine(folder,label+".png"),pixels.EncodeToPNG());
                SaveViews(folder,label,clean,rig);
                int index=0;
                foreach(var arm in rig.Hands)
                {
                    Assert.That(arm.Fingers.sortingOrder,Is.GreaterThan(arm.Grip.sortingOrder));
                    var handle=Render(arm.Grip);
                    var fingers=Render(arm.Fingers);
                    int overlap=0, visible=0;
                    for(int n=0;n<handle.Length;n++)
                    {
                        if(handle[n].a<250 || handle[n].r<30 || fingers[n].a<250 || fingers[n].g<55)continue;
                        overlap++;
                        if(clean[n].Equals(fingers[n])) visible++;
                    }
                    log.WriteLine($"{label},{index++},{overlap},{visible},{Point(arm.Shoulder)},{Point(arm.Elbow)},{Point(arm.Wrist)},{Point(arm.Grip.transform.position)}");
                    Assert.That(overlap,Is.GreaterThan(12),label+" finger contact");
                    Assert.That(visible,Is.GreaterThan(8),label+" visible fingers");
                }
                yield return null;
            }
        }

        private static void CheckRotation(SpriteRenderer body,OfficerRig rig)
        {
            body.transform.localScale=OfficerRig.BodyScale*OfficerRig.PortraitScale;
            var last=new Vector3[2];
            for(int degrees=0;degrees<=360;degrees++)
            {
                Vector2 dir=Quaternion.Euler(0,0,degrees)*Vector2.right;
                body.flipX=dir.x<0;
                body.sprite=HeavyFrames.Body(0,1,OfficerRig.Face(dir),0,false,false);
                rig.Draw(dir,true,0,1,-1,0);
                for(int i=0;i<2;i++)
                {
                    var arm=rig.Hands[i];
                    if(degrees>=60 && degrees<=120)
                    {
                        Assert.AreEqual(2,OfficerRig.Face(dir));
                        Assert.Less(arm.Elbow.y,arm.Shoulder.y);
                        Assert.Less(arm.Muzzle.y,arm.Shoulder.y+.78f,"Rear aim above cap");
                        Assert.Greater(Mathf.Abs(arm.Elbow.x-body.transform.position.x),.91f);
                    }
                    Assert.That(Vector2.Dot(dir,arm.Barrel),Is.GreaterThan(.999f));
                    if(degrees>0)
                        Assert.That(Vector3.Distance(last[i],arm.Muzzle),Is.LessThan(.18f),$"arm {i} at {degrees}");
                    last[i]=arm.Muzzle;
                }
            }
            body.flipX=false;
            rig.Draw(Vector2.right,true,0,1,-1,0);
            var fixedHand=rig.Hands[1].Wrist;
            var fireHand=rig.Hands[0].Wrist;
            var shots=new OfficerRig.Shot[2];
            shots[0]=new OfficerRig.Shot {Fired=true,Direction=new Vector2(1,.3f).normalized};
            rig.Draw(Vector2.right,true,0,1,-1,0,shots,.01f);
            Assert.That(Vector2.Dot(rig.Hands[0].Barrel,shots[0].Direction),Is.GreaterThan(.999f));
            Assert.That(Vector3.Distance(fixedHand,rig.Hands[1].Wrist),Is.LessThan(.001f));
            Assert.That(Vector3.Distance(fireHand,rig.Hands[0].Wrist),Is.GreaterThan(.05f));
        }

        // Enlarge the exact same camera pixels, without rerendering a different pose.
        private void SaveViews(string folder,string label,Color32[] clean,OfficerRig rig)
        {
            Color32[] palette={new(255,191,87,255),new(87,229,252,255),new(255,121,155,255),new(194,240,133,255)};
            foreach(int scale in new[]{1,4})
            {
                int width=Size*scale;
                var view=new Texture2D(width,width,TextureFormat.RGBA32,false);
                try
                {
                    var raster=new Color32[width*width];
                    for(int y=0;y<width;y++)
                    for(int x=0;x<width;x++)
                        raster[y*width+x]=clean[y/scale*Size+x/scale];
                    if(scale==4)
                    {
                        view.SetPixels32(raster);
                        File.WriteAllBytes(Path.Combine(folder,label+"-4x.png"),view.EncodeToPNG());
                    }
                    foreach(var hand in rig.Hands)
                    {
                        int index=0;
                        foreach(var world in new[]{hand.Shoulder,hand.Elbow,hand.Wrist,hand.Grip.transform.position})
                        {
                            Vector2 point=camera.WorldToScreenPoint(world)*scale;
                            int px=Mathf.RoundToInt(point.x),py=Mathf.RoundToInt(point.y);
                            int r=scale==1?1:5;
                            for(int y=py-r-1;y<=py+r+1;y++)
                            for(int x=px-r-1;x<=px+r+1;x++)
                            {
                                int d=(px-x)*(px-x)+(py-y)*(py-y);
                                if(d>(r+1)*(r+1))continue;
                                raster[y*width+x]=d<=r*r?palette[index]:new Color32(12,15,20,255);
                            }
                            index++;
                        }
                    }
                    view.SetPixels32(raster);
                    File.WriteAllBytes(Path.Combine(folder,$"{label}-points-{scale}x.png"),view.EncodeToPNG());
                }
                finally { Object.Destroy(view); }
            }
        }

        private T InStudio<T>(string label) where T:Component
        {
            var obj=new GameObject(label);
            SceneManager.MoveGameObjectToScene(obj,studio);
            return obj.AddComponent<T>();
        }

        private string Point(Vector3 point)
        {
            var p=camera.WorldToScreenPoint(point);
            return $"{Mathf.RoundToInt(p.x)},{Size-Mathf.RoundToInt(p.y)}";
        }

        private Color32[] Render(SpriteRenderer only=null)
        {
            int original=only==null?0:only.gameObject.layer;
            var old=RenderTexture.active;
            try
            {
                if(only!=null)only.gameObject.layer=MaskLayer;
                camera.cullingMask=only==null?1:1<<MaskLayer;
                camera.backgroundColor=only==null?new Color32(47,60,74,255):Color.clear;
                camera.Render();
                RenderTexture.active=camera.targetTexture;
                pixels.ReadPixels(new Rect(0,0,Size,Size),0,0);
                return pixels.GetPixels32();
            }
            finally
            {
                RenderTexture.active=old;
                if(only!=null)only.gameObject.layer=original;
            }
        }

        [UnityTearDown]
        public IEnumerator CloseStudio()
        {
            if(camera!=null)
            {
                var target=camera.targetTexture;
                camera.targetTexture=null;
                if(target!=null)RenderTexture.ReleaseTemporary(target);
            }
            if(pixels!=null)Object.Destroy(pixels);
            if(studio.IsValid())yield return SceneManager.UnloadSceneAsync(studio);
        }
    }
}
