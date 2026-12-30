using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Field
{
    public sealed class ActionLayer
    {
        readonly AnimationLayerMixerPlayable output;
        readonly AnimationMixerPlayable actions;
        readonly AnimationClipPlayable[] takes=new AnimationClipPlayable[5];
        readonly float[] lengths=new float[5];
        int last=-1;
        float weight;
        public bool Active => weight>.04f;

        public ActionLayer(PlayableGraph graph,AnimationLayerMixerPlayable layers,AnimationClip[] clips)
        {
            output=layers;
            actions=AnimationMixerPlayable.Create(graph,takes.Length);
            for(int i=0;i<takes.Length;i++)
            {
                var clip=clips[18+i];
                lengths[i]=clip.length;
                takes[i]=AnimationClipPlayable.Create(graph,clip);
                takes[i].SetSpeed(0);
                actions.ConnectInput(i,takes[i],0,0);
            }
            output.ConnectInput(2,actions,0,0);
        }

        public void Sample(Vital actor,float dt)
        {
            float elapsed=Time.time-actor.Started;
            const float fall=.52f;
            int clip=actor.State switch
            {
                Condition.Takedown=>0,
                Condition.BeingTakenDown=>1,
                Condition.Unconscious=>elapsed<fall ? 2 : 3,
                Condition.WakingUp=>4,
                _=>-1
            };
            if (!actor.Alive) clip=-1;
            weight=Mathf.MoveTowards(weight,clip<0 ? 0 : 1,dt*10);
            output.SetInputWeight(2,weight);
            if (clip<0) return;
            float time=clip switch
            {
                2=>elapsed/fall*lengths[2],
                3=>Mathf.Repeat((elapsed-fall)*.48f,lengths[3]),
                _=>actor.Progress*lengths[clip]
            };
            takes[clip].SetTime(time);
            for(int i=0;i<takes.Length;i++)
            {
                float target=i==clip ? 1 : 0;
                actions.SetInputWeight(i,last<0 ? target : Mathf.MoveTowards(actions.GetInputWeight(i),target,dt*11));
            }
            last=clip;
        }
    }
}
