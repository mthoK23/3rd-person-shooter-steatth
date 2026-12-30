using NUnit.Framework;
using UnityEngine;

namespace Field.Tests
{
    public sealed class SteeringTests
    {
        [TestCase(30),TestCase(60)]
        public void CrouchClosesOnPatrolWithoutReachingWalkSpeed(int fps)
        {
            var tuning=ScriptableObject.CreateInstance<Balance>();
            try
            {
                var steering=new Steering(0);
                float gap=5, dt=1f/fps;
                for(int i=0;i<3*fps;i++)
                    gap+=(1.65f-steering.Travel(Vector3.forward,tuning.crouchSpeed,dt).z)*dt;
                Assert.That(gap,Is.InRange(.9f,tuning.reach));
                Assert.Less(tuning.crouchSpeed,tuning.walk);
                Assert.Greater(tuning.crouchSpeed*.7f,1.65f);
            }
            finally { Object.DestroyImmediate(tuning); }
        }

        [TestCase(30),TestCase(60)]
        public void HeadingIsContinuous(int fps)
        {
            var turn=new Steering(359);
            var previous=Quaternion.Euler(0,359,0);
            float dt=1f/fps;
            foreach(float target in new[]{1f,46f,135f,315f,180f,0f})
            {
                var goal=Quaternion.Euler(0,target,0);
                for(int i=0;i<fps;i++)
                {
                    var q=turn.Face(goal*Vector3.forward,dt,false);
                    Assert.Less(Quaternion.Angle(previous,q),1100*dt);
                    previous=q;
                }
                Assert.Less(Quaternion.Angle(previous,goal),.3f);
            }
        }

        [TestCase(30),TestCase(60)]
        public void TravelRespectsAnalogInput(int fps)
        {
            var steering=new Steering(0);
            float dt=1f/fps;
            var direction=Quaternion.Euler(0,22,0)*Vector3.forward;
            Vector3 velocity=default;
            for(int i=0;i<fps;i++) velocity=steering.Travel(direction*.5f,6,dt);
            Assert.AreEqual(3f,velocity.magnitude,.005f);
            Assert.Less(Vector3.Angle(direction,velocity),.1f);
            var turn=steering.Travel(Vector3.right,6,dt);
            Assert.Greater(turn.z,0);
            Assert.Greater(turn.x,velocity.x);
            for(int i=0;i<fps;i++) velocity=steering.Travel(default,6,dt);
            Assert.AreEqual(Vector3.zero,velocity);
        }

        [TestCase(0f), TestCase(2f), TestCase(4.5f)]
        public void SmoothGaitWeights(float speed)
        {
            var previous=new float[6];
            for(int angle=0;angle<=360;angle++)
            {
                var local=Quaternion.Euler(0,angle,0)*Vector3.forward*speed;
                float sum=0;
                for(int i=0;i<6;i++)
                {
                    float weight=MotionLayers.DirectionWeight(local,i);
                    Assert.That(weight,Is.InRange(0f,1f));
                    if(angle>0) Assert.Less(Mathf.Abs(weight-previous[i]),.055f);
                    previous[i]=weight;
                    sum+=weight;
                }
                Assert.AreEqual(1,sum,.0001f);
            }
        }
    }
}
