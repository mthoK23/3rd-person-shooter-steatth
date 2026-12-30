using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Field
{
    public sealed class MotionLayers
    {
        enum Gait { Idle, Walk, Run, Back, Left, Right }
        enum Arms { Ready, Fire, Run, Cover, Raise, RightPeek, LeftPeek }

        readonly AnimationMixerPlayable legs, standing, crouched, arms;
        readonly AnimationLayerMixerPlayable layers;
        readonly AnimationClipPlayable shot, gunplay;
        float phase, nudgeWeight, peek;
        readonly AnimationClipPlayable nudge;
        public float Peek => peek;
        public float CrouchWeight => legs.GetInputWeight(1);
        float armed=1, transition, hold;
        bool raised, firing;
        public bool WeaponVisible => armed>.35f;
        public bool Transitioning => transition>0;
        public MotionLayers(PlayableGraph graph,AnimationLayerMixerPlayable output,AnimationClip[] clips,AvatarMask mask)
        {
            layers=output;
            // Adventure locomotion supplies the full pose when the masked layer fades out.
            legs=AnimationMixerPlayable.Create(graph,3);
            nudge=AnimationClipPlayable.Create(graph,clips[23]);
            nudge.SetSpeed(0);
            legs.ConnectInput(2,nudge,0,0);
            standing=Mixer(graph,clips,new[]{10,11,12,11,13,14});
            crouched=Mixer(graph,clips,new[]{15,11,12,11,16,17});
            legs.ConnectInput(0,standing,0,1);
            legs.ConnectInput(1,crouched,0,0);
            for(int i=1;i<6;i++)
            {
                standing.GetInput(i).SetSpeed(0);
                crouched.GetInput(i).SetSpeed(0);
            }
            arms=Mixer(graph,clips,new[]{0,6,2,8,9,24,25});
            arms.GetInput(5).SetSpeed(0);
            arms.GetInput(6).SetSpeed(0);
            layers.ConnectInput(0,legs,0,1);
            layers.ConnectInput(1,arms,0,1);
            layers.SetLayerMaskFromAvatarMask(1,mask);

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

        public static float DirectionWeight(Vector3 local,int index)
        {
            float total=Mathf.Abs(local.x)+Mathf.Abs(local.z);
            float moving=Mathf.SmoothStep(0,1,total/.65f);
            if (index==0) return 1-moving;
            if (total<.0001f) return 0;
            float running=Mathf.SmoothStep(0,1,(local.z-2.25f)/1.6f);
            float distance=(Gait)index switch
            {
                Gait.Walk => Mathf.Max(0,local.z)*(1-running),
                Gait.Run => Mathf.Max(0,local.z)*running,
                Gait.Back => Mathf.Max(0,-local.z),
                Gait.Left => Mathf.Max(0,-local.x),
                _ => Mathf.Max(0,local.x)
            };
            return moving*distance/total;
        }

        public void Move(Vector3 local,int stance,float dt,bool free=false)
        {
            local.y=0;
            float blend=1-Mathf.Exp(-16*dt);
            float low=Mathf.Lerp(CrouchWeight,stance==1 ? 1 : 0,blend);
            legs.SetInputWeight(0,1-low);
            legs.SetInputWeight(1,low);
            float speed=local.magnitude;
            if (free) local=Vector3.forward*speed;
            float frequency=Mathf.Lerp(speed/1.85f,speed/3.4f,Mathf.Clamp01((speed-2)/2));
            phase=Mathf.Repeat(phase+dt*Mathf.Min(frequency,2),1);
            for(int i=0;i<6;i++)
            {
                float target=DirectionWeight(local,i);
                float weight=Mathf.Lerp(standing.GetInputWeight(i),target,blend);
                standing.SetInputWeight(i,weight);
                // Retain a bent-knee base when no forward crouch clip is available.
                bool longitudinal=i>0 && i<4;
                float lowWeight=longitudinal ? target*.56f : target;
                if (i==0) lowWeight+=.44f*(DirectionWeight(local,1)+DirectionWeight(local,2)+DirectionWeight(local,3));
                crouched.SetInputWeight(i,Mathf.Lerp(crouched.GetInputWeight(i),lowWeight,blend));
                if (i==0) continue;
                float time=i==(int)Gait.Back ? 1-phase : phase;
                Sample(standing,i,time);
                Sample(crouched,i,time);
            }
        }

        static void Sample(AnimationMixerPlayable mixer,int i,float phase)
        {
            if (mixer.GetInputWeight(i)<.0001f) return;
            var source=(AnimationClipPlayable)mixer.GetInput(i);
            source.SetTime(phase*source.GetAnimationClip().length);
        }

        public void Nudge(Vital life,float dt)
        {
            bool active=life.State==Condition.RevivingAlly;
            nudgeWeight=Mathf.MoveTowards(nudgeWeight,active ? 1 : 0,dt*10);
            if (active) nudge.SetTime(life.Progress*nudge.GetAnimationClip().length);
            legs.SetInputWeight(0,legs.GetInputWeight(0)*(1-nudgeWeight));
            legs.SetInputWeight(1,legs.GetInputWeight(1)*(1-nudgeWeight));
            legs.SetInputWeight(2,nudgeWeight);
        }

        public void Weapon(bool holstered,bool cover,bool aim,bool fire,bool run,float dt,float edge,bool focused)
        {
            armed=Mathf.Lerp(armed,holstered ? 0 : 1,1-Mathf.Exp(-19*dt));
            layers.SetInputWeight(1,holstered ? 0 : armed);
            hold=fire ? .28f : Mathf.Max(0,hold-dt);
            bool lift=cover && !holstered && (aim || hold>0);
            if (!cover || holstered) transition=0;
            else if (lift!=raised) transition=.27f;
            raised=lift;
            if (fire && !firing) shot.SetTime(0);
            firing=fire;

            Arms pose=fire ? Arms.Fire : cover && !lift ? Arms.Cover :
                run && !aim && hold<=0 ? Arms.Run : Arms.Ready;
            bool atEdge=cover && !holstered && Mathf.Abs(edge)>.05f;
            peek=Mathf.MoveTowards(peek,atEdge ? 1 : 0,dt/(focused ? .26f : .105f));
            if (atEdge)
            {
                transition=0;
                pose=edge>0 ? Arms.RightPeek : Arms.LeftPeek;
                arms.GetInput((int)pose).SetTime(peek*.49f);
                if (fire || (!focused && hold>.12f)) pose=Arms.Fire;
            }
            else if (transition>0)
            {
                float t=1-transition/.27f;
                // Use only the rise and return from the longer Gunplay performance.
                gunplay.SetTime(lift ? Mathf.Lerp(.32f,.80f,t) : Mathf.Lerp(1.43f,1.88f,t));
                transition=Mathf.Max(0,transition-dt);
                pose=Arms.Raise;
            }
            Blend(arms,(int)pose,1-Mathf.Exp(-(pose==Arms.Fire ? 25 : 14)*dt));
        }
    }
}
