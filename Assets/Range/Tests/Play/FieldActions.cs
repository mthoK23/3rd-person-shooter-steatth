using NUnit.Framework;
using UnityEngine;

namespace Field.Tests
{
    public class FieldActions
    {
        GameObject prop, root;
        Squad squad;
        Magazine mag;
        [SetUp] public void Setup()
        {
            prop=GameObject.CreatePrimitive(PrimitiveType.Cube);
            root=new("Operator");
            root.layer=8;
            root.AddComponent<Vital>();
            squad=new(ScriptableObject.CreateInstance<Balance>(),root.AddComponent<CharacterController>(),0);
            mag=new(squad.tuning.pistol);
        }

        [TearDown] public void Cleanup()
        {
            Object.DestroyImmediate(squad.tuning);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(prop);
        }

        [TestCase(10)]
        [TestCase(1000)]
        public void GodModePreservesHealthAndSuppressesHits(int damage)
        {
            var player=squad.health;
            player.Damage(20);
            var lastHit=player.HitAt;
            int impacts=0;
            player.Impact+=()=>impacts++;
            player.Invulnerable=true;
            player.Damage(damage);
            Assert.AreEqual(80,player.HP);
            Assert.AreEqual(lastHit,player.HitAt);
            Assert.Zero(impacts);
            var enemy=prop.AddComponent<Vital>();
            enemy.Damage(damage);
            Assert.Less(enemy.HP,100);
            player.Invulnerable=false;
            player.Damage(damage);
            Assert.AreEqual(Mathf.Max(0,80-damage),player.HP);
            Assert.AreEqual(1,impacts);
        }

        [TestCase(.4f,true),TestCase(4,true),TestCase(12,false)]
        public void Obstruction(float z,bool blocked)
        {
            prop.transform.position=new(0,0,z);
            prop.transform.localScale=new(1,1,.1f);
            Physics.SyncTransforms();
            Assert.AreEqual(blocked,Operator.Shot(Vector3.zero,Vector3.forward,Vector3.forward*10,out var hit));
            if (blocked) Assert.AreEqual(prop,hit.collider.gameObject);
        }

        [TestCase(Use.Disable,1),TestCase(Use.Rattle,0),TestCase(Use.Supply,0)]
        public void Interaction(Use action,int evidence)
        {
            var item=prop.AddComponent<Station>();
            item.action=action;
            Assert.True(item.Available(mag));
            item.Activate(squad,mag);
            item.Activate(squad,mag);
            Assert.False(item.Available(mag));
            Assert.AreEqual(evidence,squad.evidence.Count);
            Assert.AreEqual(action==Use.Supply ? 18 : action==Use.Rattle ? 48 : 0,item.remaining);
        }

        [TestCase(1),TestCase(80)]
        public void Pool(int count)
        {
            var traces=new Traces(root.transform,null);
            for (int i=0;i<count;i++) traces.Show(Vector3.zero,Vector3.forward,i%2==0);
            traces.Tick();
            Assert.AreEqual(32,root.transform.childCount);
            int active=0;
            foreach(var line in root.GetComponentsInChildren<LineRenderer>()) if(line.enabled) active++;
            Assert.AreEqual(Mathf.Min(count,32),active);
        }
    }
}
