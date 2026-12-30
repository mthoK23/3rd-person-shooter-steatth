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
