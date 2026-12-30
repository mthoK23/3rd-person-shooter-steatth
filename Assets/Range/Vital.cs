using System;
using UnityEngine;

namespace Field
{
    public sealed class Vital : MonoBehaviour
    {
        public int HP { get; private set; } = 100;
        public float HitAt { get; private set; } = -10;
        public bool Alive => HP > 0;
        public bool Invulnerable { get; set; }
        public event Action Impact;
        public void Damage(int amount)
        {
            if (Invulnerable || !Alive || amount <= 0) return;
            HP = Mathf.Max(0,HP-amount);
            HitAt = Time.time;
            Impact?.Invoke();
        }
    }
}
