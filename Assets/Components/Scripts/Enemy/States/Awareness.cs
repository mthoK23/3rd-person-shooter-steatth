using UnityEngine;

namespace Field
{
    public sealed class Awareness
    {
        public float Meter { get; private set; }
        public bool Alert { get; private set; }
        public int Strikes { get; private set; }
        public bool Confirmed { get; private set; }
        public float ReadyAt { get; private set; }
        public int Checks { get; private set; }
        public bool Visible => previous >= 0;
        public int Zone => Confirmed ? 3 : Meter >= 33 ? 2 : Meter > 0 ? 1 : 0;
        int previous = -1;
        bool incident;
        float lost, glanceUntil;
        bool waiting;

        public static int Band(Balance b, float squared, float dot)
        {
            for (int i = 0; i < 3; i++)
                if (squared <= b.ranges[i] * b.ranges[i] && dot >= Mathf.Cos(b.halfAngles[i] * Mathf.Deg2Rad))
                    return i;
            return -1;
        }

        public void Evidence(bool hard)
        {
            Alert |= hard;
            Checks = 0;
        }

        public void Observe(Balance b, int band, float exposure, float now, float dt)
        {
            if (band < 0 || exposure <= 0)
            {
                if (Visible) lost = now;
                waiting=false;
                previous = -1;
                if (incident && now - lost >= .35f)
                {
                    Strikes = Mathf.Min(3, Strikes + 1);
                    incident = false;
                }
                Meter = Mathf.Max(0, Meter - dt * b.decay);
                if (now - lost > 1.8f) Confirmed = false;
                return;
            }

            if (!Visible && Meter<6 && Strikes<3 && b.glanceDelay>0)
            {
                waiting=true;
                glanceUntil=now+b.glanceDelay;
            }
            bool entry = !Visible || band < previous;
            previous = band;
            Checks = 0;
            if (Confirmed) { Meter = 100; return; }
            if (waiting)
            {
                if (now<glanceUntil)
                {
                    Meter=Mathf.Max(Meter,1+4*(1-(glanceUntil-now)/b.glanceDelay));
                    return;
                }
                waiting=false;
                entry=true;
            }
            if (entry)
            {
                float floor = (2 - band) * 33 + (Strikes >= 2 ? 10 : 0);
                Meter = Mathf.Max(Meter, Strikes == 3 ? Mathf.Max(floor, 33) : floor);
            }
            float speed = b.rates[band] * exposure * (1 + .23f * Strikes + (Alert ? .4f : 0));
            Meter = Mathf.Min(entry ? 99 : 100, Meter + speed * Mathf.Min(dt, .2f));
            incident |= Meter >= 6;
            if (Meter < 100) return;
            Alert = Confirmed = true;
            ReadyAt = now + b.grace;
        }

        public void LoseContact()
        {
            previous=-1;
            Meter=ReadyAt=0;
            Checks=0;
            waiting=incident=Confirmed=false;
        }

        public bool Check()
        {
            if (Visible || ++Checks < 2) return false;
            Strikes = Checks = 0;
            Meter = 0;
            incident = Confirmed = false;
            return true;
        }
    }
}
