using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Field.Tests
{
    public sealed class Scenes
    {
        [UnityTest] public IEnumerator Stations()
        {
            int[] counts={0,1,2,3,5,7,16};
            for(int lane=0;lane<counts.Length;lane++)
            {
                RangeSession.Lane=lane;
                yield return SceneManager.LoadSceneAsync("Scene01");
                yield return null;
                yield return null;
                var range=Object.FindAnyObjectByType<RangeSession>();
                Assert.AreEqual(counts[lane],range.Team.guards.Count);
                Assert.AreEqual(100,range.Team.health.HP);
                Assert.Zero(range.Team.evidence.Count);
                Assert.AreEqual(12,range.Player.Gun.Loaded);
                Assert.AreEqual(counts[lane]+1,Object.FindObjectsByType<Rig>().Length);
                foreach(var g in range.Team.guards)
                    Assert.True(g.life.GetComponent<NavMeshAgent>().isOnNavMesh);
                yield return new WaitForSeconds(.3f);
                Assert.LessOrEqual(range.Team.field.Paths,range.balance.pathsPerFrame);
                if (lane==5 && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Capture(range.view);
            }
            RangeSession.Lane=5;
        }

        [UnityTest] public IEnumerator Inputs()
        {
            RangeSession.Lane=0;
            yield return SceneManager.LoadSceneAsync("Scene01");
            yield return null;
            var range=Object.FindAnyObjectByType<RangeSession>();
            Commands input=default;
            range.ReadInput=()=>input;
            for (int i=0;i<4;i++)
            {
                input=new Commands { crouch=i==0, prone=i==1, rifle=i==2, move=i==3 ? Vector3.forward : Vector3.zero };
                yield return null;
                input.crouch=input.prone=input.rifle=false;
                yield return new WaitForSeconds(.5f);
                if (i==0) Assert.AreEqual(1,range.Player.Stance);
                if (i==1) Assert.AreEqual(2,range.Player.Stance);
                if (i==2) Assert.AreEqual(30,range.Player.Gun.Loaded);
                if (i==3) Assert.Greater(range.Player.Position.z,-17.95f);
                if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Capture(range.view,"Pose"+i);
            }
            input=new Commands { aim=true, held=true };
            yield return new WaitForSeconds(.35f);
            Assert.True(range.Player.Aiming);
            Assert.Less(range.Player.Gun.Loaded,30);
            RangeSession.Lane=5;
        }

        static void Capture(Camera view,string name="RangePreview")
        {
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(960,540,24);
            var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            view.targetTexture=rt;
            view.Render();
            RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,960,540),0,0);
            image.Apply();
            System.IO.File.WriteAllBytes("Library/"+name+".png",image.EncodeToPNG());
            view.targetTexture=null;
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(image);
        }
    }
}
