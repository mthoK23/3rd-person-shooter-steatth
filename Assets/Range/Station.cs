using UnityEngine;

namespace Field
{
    public enum Use { Supply, Rattle, Disable }
    public sealed class Station : MonoBehaviour
    {
        public Use action;
        public int remaining=48;
        float ready;
        public bool Available(Magazine gun)
        {
            return remaining>0 && Time.time>=ready && (action!=Use.Supply || gun.Stock<gun.spec.reserve);
        }
        public void Activate(Squad squad,Magazine gun)
        {
            if (!Available(gun)) return;
            ready=Time.time+.65f;
            if (action==Use.Supply) remaining-=gun.Supply(remaining);
            else
            {
                squad.Noise(transform.position,17);
                if (action==Use.Disable)
                {
                    remaining=0;
                    squad.evidence.Add(new(Signal.Sabotage,transform.position,++squad.serial,Time.time));
                }
            }
            if (remaining==0) GetComponent<Renderer>().material.color=Color.black;
        }
    }
}
