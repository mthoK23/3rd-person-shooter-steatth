using System.Collections.Generic;
using UnityEngine;

namespace Field
{
    public enum Signal { Noise, Inquiry, Contact, Body, Sabotage, Lost, Unconscious }
    public readonly struct Report
    {
        public readonly Vector3 point;
        public readonly Signal type;
        public readonly int id;
        public readonly float time;
        public bool Hard => type >= Signal.Contact;
        public Report(Signal kind,Vector3 p,int serial,float now)
        {
            point=p; type=kind; id=serial; time=now;
        }
    }

    public sealed class Squad
    {
        public readonly Balance tuning;
        public readonly CloseCombat close;
        public readonly Tactics field;
        public readonly List<Guard> guards = new();
        public readonly List<Report> evidence = new();
        public readonly CharacterController target;
        public readonly Vital health;
        public Vector3 ExposureOffset;
        public System.Action<Vector3,Vector3,bool> Trace;
        public System.Action<Guard> Spotted;
        public int serial, messages, cleared;
        public Squad(Balance b,CharacterController player,int count)
        {
            tuning=b;
            target=player;
            health=player.GetComponent<Vital>();
            field=new(count);
            close=new(this);
        }

        public void Noise(Vector3 p,float radius)
        {
            var sound = new Report(Signal.Noise,p,++serial,Time.time);
            foreach (var g in guards)
                if ((g.Position-p).sqrMagnitude <= radius*radius) g.Receive(sound);
        }

        public void Broadcast(Guard sender,Report data)
        {
            if (!sender.life.Ready || Time.time-data.time > 8) return;
            messages++;
            bool broad = data.Hard || sender.eye.Alert;
            float limit = tuning.radioRange*tuning.radioRange;
            Guard helper = null;
            foreach (var g in guards)
            {
                if (g == sender || !g.life.AwakeGuard) continue;
                float d = (g.Position-sender.Position).sqrMagnitude;
                if (d > limit) continue;
                if (broad) g.Receive(data);
                else if (g.Available) { helper=g; limit=d; }
            }
            helper?.Receive(data);
        }

        public Role Assignment(Guard guard,float now)
        {
            int rank = 0, count = 1;
            foreach(var g in guards)
                if (g != guard && g.life.Ready && g.Busy && !g.weapon.Loading &&
                    (g.Memory-guard.Memory).sqrMagnitude < 225)
                {
                    count++;
                    if (g.id<guard.id) rank++;
                }
            return ((rank + (int)(now/7)) % count % 4) switch
            {
                1 => Role.Flank, 2 => Role.Block, _ => Role.Engage
            };
        }
    }
}
