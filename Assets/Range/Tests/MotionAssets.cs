using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Field.Tests
{
    public sealed class MotionAssets
    {
        [TestCase("Adventure/idle")]
        [TestCase("Adventure/idle (4)")]
        [TestCase("Adventure/walking")]
        [TestCase("Adventure/running")]
        [TestCase("Adventure/crouched sneaking left")]
        [TestCase("Adventure/crouched sneaking right")]
        [TestCase("Adventure/left cover sneak")]
        [TestCase("Adventure/right cover sneak")]
        [TestCase("Adventure/Cover Idle")]
        [TestCase("Adventure/Gunplay")]
        [TestCase("walking")]
        [TestCase("rifle run")]
        [TestCase("walking backwards")]
        [TestCase("strafe")]
        [TestCase("strafe (2)")]
        [TestCase("rifle aiming idle")]
        [TestCase("firing rifle")]
        [TestCase("walking to dying")]
        public void InPlaceHumanoid(string name)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Range/Data/"+name+".anim");
            Assert.IsNotNull(clip);
            Assert.True(clip.humanMotion);
            Assert.AreEqual(name!="walking to dying" && name!="Adventure/Gunplay",clip.isLooping);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            Assert.False(settings.loopBlendPositionXZ);
            Assert.True(settings.loopBlendPositionY);
            var bindings=AnimationUtility.GetCurveBindings(clip);
            if (name.Contains("sneak") || name.EndsWith("idle (4)"))
            {
                var yaw=bindings.Single(b=>b.propertyName=="RootQ.y");
                Assert.Less(UnityEngine.Mathf.Abs(AnimationUtility.GetEditorCurve(clip,yaw).Evaluate(0)),.5f);
            }
            foreach (string axis in new[]{"RootT.x","RootT.z"})
            {
                var binding=bindings.Single(b=>b.propertyName==axis);
                var curve=AnimationUtility.GetEditorCurve(clip,binding);
                for(int i=0;i<=20;i++)
                    Assert.That(curve.Evaluate(clip.length*i/20),Is.EqualTo(0).Within(.001f),axis);
            }
        }
    }
}
