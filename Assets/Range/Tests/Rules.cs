using NUnit.Framework;
using UnityEngine;

namespace Field.Tests
{
    public class Rules
    {
        Balance b;
        Awareness a;
        Magazine m;

        [SetUp] public void Setup()
        {
            b = ScriptableObject.CreateInstance<Balance>();
            a = new();
            m = new(new Weapon("Test", 2, 6, 1, 1, .1f, 1, 0));
        }
        [TearDown] public void Cleanup() => Object.DestroyImmediate(b);

        [TestCase(7,1,0), TestCase(8,1,1), TestCase(30,1,2), TestCase(37,1,-1), TestCase(4,-1,-1)]
        public void Cones(float distance, float dot, int expected) =>
            Assert.AreEqual(expected, Awareness.Band(b, distance * distance, dot));

        [TestCase(0,66), TestCase(1,33), TestCase(2,0)]
        public void Entry(int band, int floor)
        {
            a.Observe(b, band, 1, 0, .1f);
            Assert.AreEqual(1,a.Zone);
            a.Observe(b, band, 1, .3f, .1f);
            Assert.AreEqual(1,a.Zone);
            a.Observe(b, band, 1, .4f, .1f);
            Assert.That(a.Meter, Is.InRange((float)floor, 99f));
            float peak = a.Meter;
            a.Observe(b, band, 0, .5f, .1f);
            Assert.Less(a.Meter, peak);
            Assert.IsFalse(a.Visible);
        }

        [TestCase(false), TestCase(true)]
        public void Recovery(bool hard)
        {
            b.glanceDelay=0;
            a.Evidence(hard);
            for (int i = 0; i < 3; i++)
            {
                a.Observe(b, 2, 1, i, .2f);
                a.Observe(b, 2, 1, i+.1f, .2f);
                Assert.False(a.Check());
                for(int j = 0; j < 9; j++) a.Observe(b,-1,0,i+.2f+j*.09f,.1f);
                Assert.AreEqual(i+1,a.Strikes);
            }
            a.Observe(b,2,1,4,.1f);
            Assert.GreaterOrEqual(a.Zone,2);
            a.Observe(b,-1,0,5,.1f);
            Assert.False(a.Check());
            Assert.True(a.Check());
            Assert.AreEqual(hard,a.Alert);
            Assert.Zero(a.Strikes);
        }

        [TestCase(0), TestCase(2)]
        public void Grace(int band)
        {
            float t = 0;
            while (!a.Confirmed && t < 10) a.Observe(b,band,1,t+=.1f,.1f);
            Assert.True(a.Alert);
            Assert.That(a.ReadyAt-t, Is.EqualTo(1.95f).Within(.001f));
            a.Observe(b,-1,0,t+.1f,.1f);
            Assert.False(a.Visible);
            Assert.True(a.Alert);
        }

        [TestCase(0), TestCase(1)]
        public void FleetingGlance(int band)
        {
            a.Observe(b,band,1,0,.1f);
            a.Observe(b,-1,0,.1f,.1f);
            a.Observe(b,-1,0,.7f,.6f);
            Assert.Zero(a.Strikes);
            Assert.Zero(a.Meter);
            a.Observe(b,band,1,1,.1f);
            Assert.AreEqual(1,a.Zone);
            Assert.False(a.Alert);
        }

        [Test] public void LastQuietRound()
        {
            Assert.True(m.Shoot(0,out bool quiet) && quiet);
            Assert.False(m.Shoot(.01f,out _));
            Assert.True(m.Shoot(1,out quiet) && !quiet);
            Assert.False(m.Shoot(2,out _));
            Assert.Zero(m.Quiet);
        }

        [TestCase(.99f,1), TestCase(1,2), TestCase(1.1f,2)]
        public void Commit(float time,int loaded)
        {
            m.Reload(0);
            Assert.False(m.Loading);
            m.Shoot(0,out _);
            m.Reload(0);
            m.Reload(.8f);
            Assert.False(m.Shoot(.9f,out _));
            m.Tick(time,true);
            m.Tick(2,false);
            Assert.AreEqual(loaded,m.Loaded);
            Assert.AreEqual(4,m.Stock+m.Loaded);
        }

        [TestCase(-1,0), TestCase(2,2), TestCase(99,3)]
        public void Reserve(int offer,int accepted)
        {
            Assert.AreEqual(accepted,m.Supply(offer));
            Assert.AreEqual(3-accepted,m.Supply(9));
            Assert.Zero(m.Supply(1));
        }
    }
}
