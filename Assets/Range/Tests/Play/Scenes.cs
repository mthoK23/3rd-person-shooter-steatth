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
                Assert.False(range.Team.health.Invulnerable);
                Assert.Zero(range.Team.evidence.Count);
                Assert.AreEqual(12,range.Player.Gun.Loaded);
                Assert.AreEqual(counts[lane]+1,Object.FindObjectsByType<Rig>().Length);
                foreach(var g in range.Team.guards)
                    Assert.True(g.life.GetComponent<NavMeshAgent>().isOnNavMesh);
                yield return new WaitForSeconds(.3f);
                Assert.LessOrEqual(range.Team.field.Paths,range.balance.pathsPerFrame);
                if (lane==5 && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Capture(range.view);
                if (lane==1 || lane==5)
                {
                    Assert.IsNull(range.Overlay);
                    range.ToggleOverlay();
                    Assert.Greater(range.Overlay.Triangles,0);
                    var overlay=range.Overlay;
                    if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                        Capture(range.view,"Wires"+lane);
                    range.ToggleOverlay();
                    Assert.False(overlay.enabled);
                    range.ToggleOverlay();
                    Assert.AreSame(overlay,range.Overlay);
                    Assert.True(overlay.enabled);
                }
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

        [UnityTest] public IEnumerator ContactAndEscape()
        {
            RangeSession.Lane=1;
            yield return SceneManager.LoadSceneAsync("Scene01");
            yield return null;
            var range=Object.FindAnyObjectByType<RangeSession>();
            range.ReadInput=()=>default;
            var team=range.Team;
            team.health.Invulnerable=true;
            var guard=team.guards[0];
            var player=team.target;
            player.enabled=false;
            player.transform.position=guard.Position+Vector3.back*5;
            player.enabled=true;
            float until=Time.time+2.5f;
            while(!guard.eye.Confirmed && Time.time<until) yield return null;
            Assert.True(guard.eye.Confirmed,"Near sight must confirm");
            Assert.True(guard.eye.Alert);
            Assert.AreSame(guard,range.Focus.Subject);
            Assert.AreEqual(.75f,Time.timeScale);
            Assert.IsNotNull(range.alertSound);
            range.Focus.Pause(true);
            Assert.Zero(Time.timeScale);
            range.Focus.Pause(false);
            Assert.AreEqual(.75f,Time.timeScale);
            yield return new WaitForSecondsRealtime(.46f);
            Assert.Less(range.view.fieldOfView,40);
            Assert.Greater(range.view.GetComponent<Lens>().alert,.9f);
            if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                Capture(range.view,"Focus");
            while(Time.time<guard.eye.ReadyAt-.05f)
            {
                Assert.AreEqual(12,guard.weapon.Loaded);
                yield return null;
            }
            until=Time.time+1;
            while(guard.weapon.Loaded==12 && Time.time<until) yield return null;
            Assert.IsNull(range.Focus.Subject);
            Assert.AreEqual(1,Time.timeScale);
            Assert.Zero(range.view.GetComponent<Lens>().alert);
            Assert.Less(guard.weapon.Loaded,12);
            Assert.AreEqual(100,team.health.HP);
            var last=guard.Memory;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position=last+Vector3.up*2+Vector3.forward*2;
            wall.transform.localScale=new Vector3(20,5,.3f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.3f);
            Assert.False(guard.eye.Visible);
            int ammo=guard.weapon.Loaded;
            player.enabled=false;
            player.transform.position=last+Vector3.right*6+Vector3.back*12;
            player.enabled=true;
            yield return new WaitForSeconds(2);
            Assert.Less(Vector3.Distance(last,guard.Memory),.1f);
            Assert.AreEqual(ammo,guard.weapon.Loaded);
            Assert.True(guard.eye.Alert);
            Assert.Greater(team.messages,0);
            RangeSession.Lane=5;
        }

        [UnityTest] public IEnumerator Recovery()
        {
            RangeSession.Lane=1;
            yield return SceneManager.LoadSceneAsync("Scene01");
            yield return null;
            var range=Object.FindAnyObjectByType<RangeSession>();
            range.ReadInput=()=>default;
            var team=range.Team;
            var g=team.guards[0];
            var player=team.target;
            player.enabled=false;
            player.transform.position=new Vector3(0,0,34);
            player.enabled=true;
            yield return new WaitForSeconds(.5f);
            Assert.False(g.eye.Visible);
            team.Noise(g.Position,3);
            Assert.True(g.Busy);
            float until=Time.time+12;
            while (g.Busy && Time.time<until) yield return null;
            Assert.AreEqual(2,team.cleared);
            Assert.False(g.Busy);
            Assert.False(g.eye.Alert);
            Assert.Zero(g.eye.Strikes);
            RangeSession.Lane=5;
        }

        [UnityTest] public IEnumerator InPlaceMotion()
        {
            RangeSession.Lane=0;
            yield return SceneManager.LoadSceneAsync("Scene01");
            yield return null;
            var range=Object.FindAnyObjectByType<RangeSession>();
            range.ReadInput=()=>default;
            var actor=new GameObject("Motion test",typeof(Vital),typeof(Rig));
            var rig=actor.GetComponent<Rig>();
            var life=actor.GetComponent<Vital>();
            rig.Bind(range.model,range.clips,range.upper,range.guardSuit,range.gun);
            var animator=actor.GetComponentInChildren<Animator>();
            var hip=animator.GetBoneTransform(HumanBodyBones.Hips);
            var knee=animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            var velocities=new[]{Vector3.forward*2,Vector3.forward*5,Vector3.back*2,
                                 Vector3.right*2,Vector3.left*2};
            foreach(var velocity in velocities)
            {
                float start=Time.time, travel=0, flex=0;
                Quaternion initial=knee.localRotation;
                while(Time.time-start<1.65f)
                {
                    rig.Pose(velocity,0,0,false,range.Player.Gun,life);
                    yield return null;
                    Vector3 offset=actor.transform.InverseTransformPoint(hip.position);
                    travel=Mathf.Max(travel,new Vector2(offset.x,offset.z).magnitude);
                    if (Time.time-start<.25f) initial=knee.localRotation;
                    else flex=Mathf.Max(flex,Quaternion.Angle(initial,knee.localRotation));
                }
                Debug.Log($"Motion {velocity} peak offset {travel:F3} m, knee swing {flex:F1} degrees");
                Assert.Less(travel,.25f,"Root escaped controller "+velocity);
                Assert.Greater(flex,5f,"Legs froze "+velocity);
            }
            life.Damage(100);
            float end=Time.time+range.clips[7].length+.4f;
            while(Time.time<end)
            {
                rig.Pose(default,0,0,false,range.Player.Gun,life);
                yield return null;
            }
            Debug.Log($"Final hip {hip.position}");
            Assert.That(hip.position.y,Is.InRange(.01f,.45f));
            Assert.Less(new Vector2(hip.position.x,hip.position.z).magnitude,.4f);
            Object.Destroy(actor);
            RangeSession.Lane=5;
        }

        [UnityTest] public IEnumerator HolsterAndCover()
        {
            RangeSession.Lane=0;
            yield return SceneManager.LoadSceneAsync("Scene01");
            yield return null;
            var range=Object.FindAnyObjectByType<RangeSession>();
            var motor=range.Team.target;
            var rig=motor.GetComponent<Rig>();
            var player=range.Player;
            Commands input=new() { holster=true };
            range.ReadInput=()=>input;
            yield return null;
            input=new() { aim=true,press=true,held=true };
            yield return new WaitForSeconds(.4f);
            Assert.True(player.Holstered);
            Assert.False(player.Aiming);
            Assert.False(rig.WeaponVisible);
            Assert.AreEqual(12,player.Gun.Loaded);
            if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                Capture(range.view,"Holstered");

            motor.enabled=false;
            motor.transform.position=new(-44,.04f,-12.25f);
            motor.enabled=true;
            input=new() { pistol=true,crouch=true };
            yield return null;
            input=default;
            yield return new WaitForSeconds(.4f);
            Assert.True(rig.WeaponVisible);
            var avatar=motor.GetComponentInChildren<Animator>();
            float FootSpacing() => Vector3.Dot(
                avatar.GetBoneTransform(HumanBodyBones.RightFoot).position-
                avatar.GetBoneTransform(HumanBodyBones.LeftFoot).position,motor.transform.right);
            Assert.Greater(FootSpacing(),.27f);
            Assert.True(player.InCover);
            Assert.Greater(Vector3.Dot(motor.transform.forward,player.WallNormal),.95f);
            Assert.Less(motor.transform.forward.z,-.95f);
            Assert.False(player.Peeking);
            if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                Capture(range.view,"Cover");
            input=new() { press=true };
            yield return null;
            input=default;
            Assert.True(player.Peeking);
            Assert.True(rig.Transitioning);
            yield return new WaitForSeconds(.17f);
            Assert.AreEqual(11,player.Gun.Loaded);
            Assert.Greater(FootSpacing(),.22f);
            Assert.Greater(motor.transform.forward.z,.75f);
            if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                Capture(range.view,"Raise");
            yield return new WaitForSeconds(.7f);
            Assert.False(player.Peeking);
            Assert.False(rig.Transitioning);
            Assert.AreEqual(1,player.PoseStance);
            Assert.Less(motor.transform.forward.z,-.95f);
            input=new() { holster=true };
            yield return null;
            input=default;
            yield return new WaitForSeconds(.2f);
            Assert.True(player.Holstered);
            input=new() { holster=true };
            yield return null;
            input=default;
            yield return new WaitForSeconds(.2f);
            Assert.False(player.Holstered);
            Assert.AreEqual(11,player.Gun.Loaded);
            RangeSession.Lane=5;
        }

        [UnityTest] public IEnumerator BothCorners()
        {
            RangeSession.Lane=0;
            yield return SceneManager.LoadSceneAsync("Scene01");
            yield return null;
            var range=Object.FindAnyObjectByType<RangeSession>();
            var motor=range.Team.target;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position=motor.transform.position+new Vector3(0,1.5f,1);
            wall.transform.localScale=new Vector3(4,3,.5f);
            Commands input=new() { aim=true };
            range.ReadInput=()=>input;
            var start=motor.transform.position;
            yield return new WaitForSeconds(.2f);
            Assert.Zero(range.Player.Edge);
            foreach (int sign in new[]{-1,1})
            {
                motor.enabled=false;
                motor.transform.position=start+Vector3.right*sign*1.72f;
                motor.enabled=true;
                yield return new WaitForSeconds(.45f);
                Assert.AreEqual(sign,range.Player.Edge);
                Assert.Greater(sign*range.Player.Shoulder,.9f);
                Assert.Greater(sign*range.Player.Lean,.9f);
                if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Capture(range.view,"Corner"+sign);
                int rounds=range.Player.Gun.Loaded;
                input.press=true;
                input.move=Vector3.right*sign;
                yield return null;
                input.press=false;
                yield return new WaitForSeconds(.19f);
                Assert.AreEqual(rounds-1,range.Player.Gun.Loaded);
                Assert.Greater((motor.transform.position.x-start.x)*sign,1.85f);
                input.move=default;
                yield return new WaitForSeconds(.3f);
            }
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
