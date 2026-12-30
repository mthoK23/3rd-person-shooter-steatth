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
        public Condition State { get; private set; }
        public float Started { get; private set; }
        public float Duration { get; private set; }
        public float Progress => Duration<=0 ? 1 : Mathf.Clamp01((Time.time-Started)/Duration);
        public bool Ready => Alive && State==Condition.Ready;
        public bool AwakeGuard => Ready || (Alive && State==Condition.RevivingAlly);
        public bool Down => State==Condition.Unconscious || State==Condition.WakingUp;
        public event Action Impact;

        internal void Enter(Condition state,float seconds=0)
        {
            State=state;
            Started=Time.time;
            Duration=seconds;
        }

        public void Damage(int amount)
        {
            if (Invulnerable || !Alive || amount <= 0) return;
            HP = Mathf.Max(0,HP-amount);
            HitAt = Time.time;
            Impact?.Invoke();
        }
    }
}
