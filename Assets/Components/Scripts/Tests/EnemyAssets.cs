using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Field.Tests
{
    public class EnemyAssets
    {
        [TestCase("Patrol",false)]
        [TestCase("Sentry",true)]
        public void EnemyIsReadyForSquad(string name,bool stationary)
        {
            var root=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Components/Prefabs/Enemy/"+name+".prefab");
            var actor=root.GetComponent<GuardActor>();
            Assert.AreEqual(stationary,actor.holdPost);
            Assert.AreEqual(stationary,PrefabUtility.GetPrefabAssetType(root)==PrefabAssetType.Variant);
            Assert.AreEqual(9,root.layer);
            Assert.True(root.GetComponent<Vital>());
            Assert.True(root.GetComponent<Rig>());
            Assert.False(root.GetComponent<NavMeshAgent>().enabled);
            Assert.AreEqual(1,root.GetComponentsInChildren<Collider>().Length);
            Assert.True(actor.body.avatar.isHuman);
            Assert.False(actor.body.applyRootMotion);
            Assert.True(actor.weapon.IsChildOf(actor.body.transform));
            Assert.AreEqual(2,actor.weapon.GetComponentsInChildren<Renderer>().Length);
        }
    }
}
