using UnityEngine;

namespace Field
{
    public sealed class Magazine
    {
        public readonly Weapon spec;
        public int Loaded { get; private set; }
        public int Stock { get; private set; }
        public int Quiet { get; private set; }
        public bool Loading => finish > 0;
        float finish, next;

        public Magazine(Weapon data)
        {
            spec = data;
            Loaded = spec.size;
            Stock = spec.reserve / 2;
            Quiet = spec.quietShots;
        }

        public bool Shoot(float now, out bool muted)
        {
            muted = false;
            if (Loading || Loaded == 0 || now < next) return false;
            next = now + spec.interval;
            Loaded--;
            muted = Quiet > 0;
            if (muted) Quiet--;
            return true;
        }

        public int Supply(int amount)
        {
            int accepted = Mathf.Clamp(amount, 0, spec.reserve - Stock);
            Stock += accepted;
            return accepted;
        }

        public void Reload(float now)
        {
            if (!Loading && Stock > 0 && Loaded < spec.size) finish = now + spec.reload;
        }

        public void Tick(float now, bool cancel)
        {
            if (!Loading) return;
            if (now >= finish)
            {
                int transfer = Mathf.Min(spec.size - Loaded, Stock);
                Loaded += transfer;
                Stock -= transfer;
                finish = 0;
            }
            if (cancel) finish = 0;
        }
    }
}
