using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Field.Tests
{
    public sealed class Cooperation
    {
        Squad s;
        GameObject root;
        NavMeshData mesh;
        NavMeshDataInstance handle;

        [SetUp] public void Init()
        {
            root = new("Fixture");
            mesh=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),new()
            {
                new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Box,
                    transform=Matrix4x4.Translate(Vector3.down*.5f),size=new(60,1,60) }
            },new Bounds(Vector3.zero,new(64,10,64)),Vector3.zero,Quaternion.identity);
            handle=NavMesh.AddNavMeshData(mesh);
            root.AddComponent<Vital>();
            s=new(ScriptableObject.CreateInstance<Balance>(),root.AddComponent<CharacterController>(),3);
            root.layer=8;
            for(int i=0;i<3;i++)
            {
                GameObject actor=new("Guard");
                actor.layer=9;
                actor.transform.SetParent(root.transform);
                actor.transform.position=new(i*4,0,-6);
                actor.AddComponent<NavMeshAgent>();
                actor.AddComponent<CapsuleCollider>();
                s.guards.Add(new(s,actor.AddComponent<Vital>(),Vector3.back*9,i));
            }
        }

        [TearDown] public void End()
        {
            Object.DestroyImmediate(s.tuning);
            Object.DestroyImmediate(root);
            handle.Remove();
            Object.DestroyImmediate(mesh);
        }

        [TestCase(Signal.Body,true), TestCase(Signal.Inquiry,false), TestCase(Signal.Contact,true)]
        public void Scope(Signal type,bool broad)
        {
            var report=new Report(type,Vector3.right,5,Time.time);
            s.Broadcast(s.guards[0],report);
            Assert.True(s.guards[1].Busy);
            Assert.AreEqual(broad,s.guards[2].Busy);
            Assert.AreEqual(broad,s.guards[1].eye.Alert);
            s.guards[1].Receive(new(type,Vector3.left,5,Time.time));
            Assert.AreEqual(Vector3.right,s.guards[1].Memory);
            s.guards[0].life.Damage(100);
            Assert.True(s.guards[1].Busy);
        }

        [TestCase(0,1), TestCase(1,0)]
        public void FirstSpotterOwnsFocus(int first,int second)
        {
            var camera=root.AddComponent<Camera>();
            camera.enabled=false;
            root.AddComponent<Lens>();
            var focus=new Spotlight(camera,null,s);
            try
            {
                s.Spotted(s.guards[second]);
                Assert.IsNull(focus.Subject);
                void Spot(Guard g)
                {
                    for(int i=0;i<14;i++) g.eye.Observe(s.tuning,0,1,i*.1f,.1f);
                    s.Spotted(g);
                }
                Spot(s.guards[first]);
                Spot(s.guards[second]);
                Assert.AreSame(s.guards[first],focus.Subject);
                focus.Frame(1.5f);
                s.Spotted(s.guards[second]);
                Assert.IsNull(focus.Subject);
                Assert.AreEqual(1,Time.timeScale);
                foreach (var g in s.guards)
                {
                    g.eye.Observe(s.tuning,-1,0,2,.1f);
                    g.eye.Observe(s.tuning,-1,0,5,3);
                }
                focus.Frame(.1f);
                Spot(s.guards[first]);
                Assert.IsNull(focus.Subject);
                s.guards[first].life.Damage(100);
                focus.Frame(.1f);
                Spot(s.guards[2]);
                Assert.AreSame(s.guards[2],focus.Subject);
            }
            finally { focus.Stop(); }
        }

        [TestCase(false), TestCase(true)]
        public void ValidateApproach(bool obstacle)
        {
            var g=s.guards[0];
            var actor=g.life.transform;
            Assert.True(g.life.GetComponent<NavMeshAgent>().Warp(Vector3.forward*1.4f));
            actor.rotation=Quaternion.Euler(0,180,0);
            Assert.False(s.close.Start(g,true));
            actor.rotation=Quaternion.identity;
            if (obstacle)
            {
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(root.transform);
                wall.transform.position=Vector3.forward*.7f+Vector3.up;
                wall.transform.localScale=new(2,2,.1f);
                Physics.SyncTransforms();
                Assert.IsNull(s.close.Candidate());
                Assert.False(s.close.Start(g,true));
                Object.DestroyImmediate(wall);
            }
            else
            {
                g.life.Damage(100);
                Assert.IsNull(s.close.Candidate());
                Assert.False(s.close.Start(g,true));
                return;
            }
            Assert.True(s.close.Start(g,true));
            Assert.False(s.close.Start(g,true));
            s.health.Damage(1);
            s.close.Tick();
            Assert.False(s.close.Locked);
            Assert.True(g.life.Ready && s.health.Ready);
            Assert.Zero(s.evidence.Count);
        }

        [TestCase(10), TestCase(100)]
        public void Interrupt(int damage)
        {
            var g=s.guards[0];
            s.Noise(g.Position,2);
            Assert.True(g.Reporting);
            Assert.False(s.guards[1].Busy);
            g.life.Damage(damage);
            Assert.False(g.Reporting);
            Assert.AreEqual(damage==100 ? 1 : 0,s.evidence.Count);
            g.life.Damage(150);
            s.Broadcast(g,new(Signal.Contact,Vector3.zero,6,Time.time));
            Assert.AreEqual(1,s.evidence.Count);
            Assert.False(s.guards[1].Busy);
        }

        [TestCase(0,Role.Engage),TestCase(1,Role.Flank),TestCase(2,Role.Block)]
        public void Rotate(int index,Role expected)
        {
            s.Noise(Vector3.zero,20);
            Assert.AreEqual(expected,s.Assignment(s.guards[index],0));
            Assert.AreNotEqual(expected,s.Assignment(s.guards[index],7));
            s.guards[0].life.Damage(100);
            Assert.AreEqual(Role.Engage,s.Assignment(s.guards[1],0));
        }

        [TestCase(Signal.Body),TestCase(Signal.Sabotage)]
        public void Discovery(Signal kind)
        {
            root.GetComponent<CharacterController>().enabled=false;
            root.transform.position=Vector3.forward*90;
            foreach (var g in s.guards) g.life.transform.SetParent(null);
            try
            {
                foreach (var g in s.guards) g.life.GetComponent<NavMeshAgent>().Warp(new Vector3(g.id*4,0,-6));
                var witness=s.guards[0];
                s.evidence.Add(new(kind,Vector3.zero,42,Time.time));
                s.field.Begin(Vector3.forward*90,2);
                witness.Tick(Time.time+.2f,.1f);
                Assert.True(witness.eye.Alert);
                Assert.False(witness.eye.Confirmed);
                Assert.AreEqual(Vector3.zero,witness.Memory);
                Assert.True(witness.Reporting);
                Assert.False(s.guards[1].eye.Alert);
                witness.Tick(Time.time+2,.1f);
                Assert.True(s.guards[1].eye.Alert);
                Assert.False(s.guards[1].eye.Confirmed);
                witness.Tick(Time.time+4,.1f);
                Assert.AreEqual(1,s.messages);
            }
            finally
            {
                foreach(var g in s.guards) g.life.transform.SetParent(root.transform);
            }
        }

        [TestCase(1),TestCase(2)]
        public void Reservations(int limit)
        {
            var field=s.field;
            field.Begin(Vector3.zero,limit);
            foreach(var g in s.guards)
                field.Move(g.id,g.life.GetComponent<NavMeshAgent>(),Role.Search,Vector3.zero,Vector3.forward,0);
            Assert.AreEqual(limit,field.Paths);
            Assert.True(field.Slot(0).HasValue);
            var first=field.Slot(0).Value;
            Assert.False(field.Free(1,first));
            Assert.True(field.Free(0,first));
            field.Begin(Vector3.left*100,2);
            Assert.AreEqual(first,field.Slot(0));
            s.guards[0].life.Damage(150);
            Assert.True(field.Free(1,first));
        }
    }
}
