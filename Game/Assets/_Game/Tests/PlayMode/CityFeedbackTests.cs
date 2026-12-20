using System;
using System.IO;
using Game.Diagnostics;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class CityFeedbackTests
    {
        [Test]
        public void CityArt_CombatLibrary()
        {
            string root=Path.Combine(CityVisualDiagnostics.ResultsRoot(),"sound",CityVisualDiagnostics.RunId);
            Directory.CreateDirectory(root);
            foreach(CityCue cue in Enum.GetValues(typeof(CityCue)))
            {
                var clip=CityFeedback.CreateCue(cue);
                try
                {
                    var data=new float[clip.samples];
                    Assert.IsTrue(clip.GetData(data,0));
                    float peak=0;
                    using var writer=new BinaryWriter(File.Create(Path.Combine(root,cue+".wav")));
                    writer.Write(0x46464952);writer.Write(36+data.Length*2);writer.Write(0x45564157);
                    writer.Write(0x20746d66);writer.Write(16);writer.Write((short)1);writer.Write((short)1);
                    writer.Write(clip.frequency);writer.Write(clip.frequency*2);writer.Write((short)2);
                    writer.Write((short)16);writer.Write(0x61746164);writer.Write(data.Length*2);
                    foreach(float sample in data)
                    {
                        peak=Mathf.Max(peak,Mathf.Abs(sample));
                        writer.Write((short)(sample*32767));
                    }
                    Assert.That(peak,Is.InRange(.025f,.98f),cue.ToString());
                }
                finally{UnityEngine.Object.DestroyImmediate(clip);}
            }
            foreach(CityMark mark in Enum.GetValues(typeof(CityMark)))
            for(int i=0;i<4;i++)
            {
                var frame=CityCombatInk.Frame(mark,i);
                Assert.AreSame(frame,CityCombatInk.Frame(mark,i+4));
                Assert.AreEqual(Vector3.one.x,frame.bounds.size.x,.001f);
            }
            var watch=new System.Diagnostics.Stopwatch();
            long memory=GC.GetAllocatedBytesForCurrentThread();
            watch.Start();
            for(int i=0;i<100000;i++)CityCombatInk.Frame((CityMark)(i%10),i);
            watch.Stop();
            long bytes=GC.GetAllocatedBytesForCurrentThread()-memory;
            File.WriteAllText(Path.Combine(root,"cache.txt"),$"100000 warm frame lookups, {watch.Elapsed.TotalMilliseconds:F3} ms, {bytes} B managed");
            Assert.Less(bytes,1024L);
        }
    }
}
