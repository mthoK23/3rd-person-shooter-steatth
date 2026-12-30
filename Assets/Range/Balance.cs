using UnityEngine;

namespace Field
{
    [System.Serializable]
    public struct Weapon
    {
        public string name;
        public int size, reserve, damage, quietShots;
        public float interval, reload, spread;
        public Weapon(string label, int rounds, int stock, int power, int quiet, float delay, float duration, float scatter)
        {
            name = label; size = rounds; reserve = stock; damage = power; quietShots = quiet;
            interval = delay; reload = duration; spread = scatter;
        }
    }

    [CreateAssetMenu(menuName = "Range/Balance")]
    public sealed class Balance : ScriptableObject
    {
        public Weapon pistol = new("P9", 12, 60, 40, 16, .21f, 1.25f, .003f);
        public Weapon rifle = new("AR", 30, 150, 28, 0, .095f, 1.65f, .009f);
        public Weapon guard = new("Patrol", 12, 360, 9, 0, .17f, 2.5f, .049f);
        public Vector3 ranges = new(7, 18, 36), halfAngles = new(68, 52, 27), rates = new(81, 42, 19);
        [Range(1,2)] public float grace = 1.95f;
        [Range(0,1)] public float glanceDelay=.35f;
        public float decay = 21, reportDelay = .85f, radioRange = 29, walk = 4.6f, sprint = 7.7f;
        [Min(.1f)] public float crouchSpeed=2.95f;
        [Range(1,6)] public int pathsPerFrame = 2;
        [Header("Close quarters")]
        [Range(1,2.5f)] public float reach=1.8f;
        [Range(.8f,1.65f)] public float counterReach=1.25f;
        [Min(.4f)] public float takeTime=.88f;
        [Min(1)] public float sleepTime=180;
        [Min(.3f)] public float riseTime=.91f;
        [Min(.3f)] public float nudgeTime=.68f;
        [Range(.5f,1)] public float sneakExposure=.78f;
    }
}
