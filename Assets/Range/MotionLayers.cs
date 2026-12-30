using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Field
{
    public sealed class MotionLayers
    {
        enum Gait { Idle, Walk, Run, Back, Left, Right, LowIdle, LowLeft, LowRight }
        enum Arms { Ready, Fire, Run, Cover, Raise }

        readonly AnimationMixerPlayable legs, arms;
        readonly AnimationLayerMixerPlayable layers;
        readonly AnimationClipPlayable shot, gunplay;
        readonly float strideLength;
        float armed=1, transition, hold;
        bool raised, firing;
        public bool WeaponVisible => armed>.35f;
        public bool Transitioning => transition>0;
        public float LowWeight => legs.GetInputWeight((int)Gait.LowIdle)
            + legs.GetInputWeight((int)Gait.LowLeft)+legs.GetInputWeight((int)Gait.LowRight);

        public MotionLayers(PlayableGraph graph,AnimationLayerMixerPlayable output,AnimationClip[] clips,AvatarMask mask)
        {
            layers=output;
            // Adventure locomotion supplies the full pose when the masked layer fades out.
            legs=Mixer(graph,clips,new[]{10,11,12,11,13,14,15,16,17});
            arms=Mixer(graph,clips,new[]{0,6,2,8,9});
            layers.ConnectInput(0,legs,0,1);
            layers.ConnectInput(1,arms,0,1);
            layers.SetLayerMaskFromAvatarMask(1,mask);
            strideLength=clips[11].length;
            shot=(AnimationClipPlayable)arms.GetInput((int)Arms.Fire);
            gunplay=(AnimationClipPlayable)arms.GetInput((int)Arms.Raise);
            gunplay.SetSpeed(0);
        }

        static AnimationMixerPlayable Mixer(PlayableGraph graph,AnimationClip[] clips,int[] indices)
        {
            var mixer=AnimationMixerPlayable.Create(graph,indices.Length);
            for(int i=0;i<indices.Length;i++)
                mixer.ConnectInput(i,AnimationClipPlayable.Create(graph,clips[indices[i]]),0,i==0 ? 1 : 0);
            return mixer;
        }

        static void Blend(AnimationMixerPlayable mixer,int selected,float blend)
        {
            for(int i=0;i<mixer.GetInputCount();i++)
            {
                float weight=Mathf.Lerp(mixer.GetInputWeight(i),i==selected ? 1 : 0,blend);
                mixer.SetInputWeight(i,weight<.0001f ? 0 : weight);
            }
        }

        public void Move(Vector3 local,int stance,float blend)
        {
            local.y=0;
            float speed=local.magnitude;
            bool low=stance==1;
            Gait gait;
            if (speed<.18f) gait=low ? Gait.LowIdle : Gait.Idle;
            else if (Mathf.Abs(local.x)>Mathf.Abs(local.z))
                gait=local.x<0 ? (low ? Gait.LowLeft : Gait.Left) : (low ? Gait.LowRight : Gait.Right);
            else gait=local.z<0 ? Gait.Back : speed>3.25f ? Gait.Run : Gait.Walk;
            Blend(legs,(int)gait,blend);
            var current=legs.GetInput((int)gait);
            if (gait==Gait.Idle || gait==Gait.LowIdle) return;
            float rate=Mathf.Clamp(speed/(gait==Gait.Run ? 5 : 2),.65f,1.6f);
            if (gait==Gait.Back)
            {
                // Reverse the adventure walk. The pack has no backward cycle.
                if (current.GetTime()<=0 || current.GetTime()>strideLength)
                    current.SetTime(strideLength);
                rate=-rate;
            }
            current.SetSpeed(rate);
        }

        public void Weapon(bool holstered,bool cover,bool aim,bool fire,bool run,float dt,float blend)
        {
            armed=Mathf.MoveTowards(armed,holstered ? 0 : 1,dt*7);
            layers.SetInputWeight(1,armed);
            hold=fire ? .28f : Mathf.Max(0,hold-dt);
            bool lift=cover && !holstered && (aim || hold>0);
            if (!cover || holstered) transition=0;
            else if (lift!=raised) transition=.27f;
            raised=lift;
            if (fire && !firing) shot.SetTime(0);
            firing=fire;

            Arms pose=fire ? Arms.Fire : cover && !lift ? Arms.Cover :
                run && !aim && hold<=0 ? Arms.Run : Arms.Ready;
            if (transition>0)
            {
                float t=1-transition/.27f;
                // Use only the rise and return from the longer Gunplay performance.
                gunplay.SetTime(lift ? Mathf.Lerp(.32f,.80f,t) : Mathf.Lerp(1.43f,1.88f,t));
                transition=Mathf.Max(0,transition-dt);
                pose=Arms.Raise;
            }
            Blend(arms,(int)pose,blend);
        }
    }
}
