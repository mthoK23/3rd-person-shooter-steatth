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
                var range=Object.FindFirstObjectByType<RangeSession>();
                Assert.AreEqual(counts[lane],range.Team.guards.Count);
                Assert.AreEqual(100,range.Team.health.HP);
                Assert.Zero(range.Team.evidence.Count);
                Assert.AreEqual(12,range.Player.Gun.Loaded);
                Assert.AreEqual(counts[lane]+1,Object.FindObjectsByType<Rig>(FindObjectsSortMode.None).Length);
                foreach(var g in range.Team.guards)
                    Assert.True(g.life.GetComponent<NavMeshAgent>().isOnNavMesh);
                yield return new WaitForSeconds(.3f);
                Assert.LessOrEqual(range.Team.field.Paths,range.balance.pathsPerFrame);
                if (lane==5 && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Capture(range.view);
            }
            RangeSession.Lane=5;
        }

        static void Capture(Camera view)
        {
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(960,540,24);
            var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            view.targetTexture=rt;
            view.Render();
            RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,960,540),0,0);
            image.Apply();
            System.IO.File.WriteAllBytes("Library/RangePreview.png",image.EncodeToPNG());
            view.targetTexture=null;
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(image);
        }
    }
}
