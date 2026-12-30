using UnityEngine;

namespace Field
{
    public sealed class Spotlight
    {
        const float Duration=1.35f;
        readonly Camera view;
        readonly Lens lens;
        readonly AudioSource sound;
        readonly Squad squad;
        float age;
        bool armed=true;
        readonly System.Collections.Generic.HashSet<Guard> witnesses=new();

        bool Responding(Guard except=null)
        {
            foreach (var guard in squad.guards)
                if (guard!=except && guard.life.AwakeGuard &&
                    (guard.eye.Confirmed || (guard.Busy && guard.eye.Alert))) return true;
            return false;
        }
        public Guard Subject { get; private set; }
        public float Speed => Subject==null ? 1 : .75f;

        public Spotlight(Camera camera,AudioClip cue,Squad team)
        {
            view=camera;
            lens=view.GetComponent<Lens>();
            squad=team;
            sound=view.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            sound.spatialBlend=0;
            sound.clip=cue;
            team.Spotted=Begin;
        }

        void Begin(Guard witness)
        {
            if (!witness.life.Alive || !witness.eye.Confirmed || !witness.eye.Visible) return;
            bool first=witnesses.Add(witness);
            if (!armed || !first || Responding(witness)) return;
            Subject=witness;
            armed=false;
            age=0;
            Time.timeScale=Speed;
            if (sound.clip)
            {
                // Skip the leading silence in the supplied recording.
                sound.time=sound.clip.length>2 ? .71f : 0;
                sound.Play();
            }
        }

        public void Pause(bool paused)
        {
            if (paused) sound.Pause();
            else sound.UnPause();
            Time.timeScale=paused ? 0 : Speed;
        }

        public void Stop()
        {
            Subject=null;
            lens.alert=0;
            sound.Stop();
            Time.timeScale=1;
        }

        // Called after the shoulder camera has rebuilt its normal pose for this frame.
        public void Frame(float elapsed)
        {
            if (Subject==null)
            {
                if (!armed && !Responding()) armed=true;
                return;
            }
            age+=elapsed;
            if (!Subject.life.AwakeGuard || !Subject.eye.Visible) age=Mathf.Max(age,Duration-.32f);
            if (age>=Duration) { Stop(); return; }
            float mix=Mathf.SmoothStep(0,1,Mathf.Min(age/.32f,(Duration-age)/.43f));
            Vector3 target=Subject.Position+Vector3.up*(Subject.Height*.76f);
            var camera=view.transform;
            Vector3 pivot=squad.target.transform.position+Vector3.up*(squad.target.height*.9f);
            Vector3 ray=target-pivot;
            float distance=ray.magnitude;
            if (distance<.1f) return;
            Vector3 focus=pivot+ray.normalized*Mathf.Min(.65f,distance*.25f);
            if (Physics.Linecast(pivot,focus,out var wall,1)) focus=wall.point-ray.normalized*.06f;
            var look=Quaternion.LookRotation(ray);
            camera.SetPositionAndRotation(Vector3.Lerp(camera.position,focus,mix),
                Quaternion.Slerp(camera.rotation,look,mix));
            float fov=Mathf.Clamp(2*Mathf.Atan2(1.1f,(focus-target).magnitude)*Mathf.Rad2Deg,3,42);
            view.fieldOfView=Mathf.Lerp(view.fieldOfView,fov,mix);
            lens.alert=mix;
        }
    }
}
