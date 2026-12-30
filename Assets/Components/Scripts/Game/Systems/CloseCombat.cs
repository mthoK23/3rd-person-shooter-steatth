using UnityEngine;
using UnityEngine.AI;

namespace Field
{
    public enum Condition { Ready, Takedown, BeingTakenDown, Unconscious, WakingUp, RevivingAlly }

    public sealed class CloseCombat
    {
        readonly Squad team;
        readonly Balance tuning;
        Vital attacker, victim;
        Guard paired;
        Vector3 start, anchor, direction;
        Quaternion from, targetFrom;
        float immunity, releaseGap;
        public bool Locked => paired!=null;

        public CloseCombat(Squad squad)
        {
            team=squad;
            tuning=team.tuning;
        }

        public Guard Candidate()
        {
            if (!team.health.Ready || Locked || team.target.height<.8f) return null;
            Guard best=null;
            float limit=tuning.reach*tuning.reach;
            foreach (var g in team.guards)
            {
                float d=(g.Position-team.target.transform.position).sqrMagnitude;
                if (d>limit || !Eligible(g,true)) continue;
                best=g;
                limit=d;
            }
            return best;
        }

        bool Eligible(Guard g,bool playerStarts)
        {
            if (g==null || !team.health.Ready || Locked || !g.life.Alive ||
                (!g.life.Ready && g.life.State!=Condition.RevivingAlly) || !g.OnMesh) return false;
            Transform a=playerStarts ? team.target.transform : g.life.transform;
            Transform b=playerStarts ? g.life.transform : team.target.transform;
            var delta=b.position-a.position;
            float range=playerStarts ? tuning.reach : tuning.counterReach;
            if (Mathf.Abs(delta.y)>.35f || delta.sqrMagnitude>range*range || delta.sqrMagnitude<.12f) return false;
            delta.y=0;
            Vector3 axis=delta.normalized;
            if (Vector3.Dot(a.forward,axis)<.34f) return false;
            if (playerStarts)
            {
                if (team.target.height<.8f || Vector3.Dot(b.forward,axis)<.25f) return false;
            }
            else if (!g.eye.Confirmed || !g.eye.Visible || Time.time<g.eye.ReadyAt ||
                     team.health.Invulnerable || Time.time<immunity || g.weapon.Loading) return false;
            if (Physics.SphereCast(a.position+Vector3.up*.85f,.29f,axis,out _,delta.magnitude,1)) return false;
            var point=b.position-axis*.52f;
            if (!NavMesh.SamplePosition(point,out var hit,.28f,1) ||
                Physics.CheckCapsule(point+Vector3.up*.34f,point+Vector3.up*1.42f,.3f,1)) return false;
            foreach (var other in team.guards)
                if (other!=g && other.life.Alive && (other.Position-hit.position).sqrMagnitude<.52f) return false;
            return true;
        }

        public bool Start(Guard g,bool playerStarts)
        {
            if (!Eligible(g,playerStarts)) return false;
            attacker=playerStarts ? team.health : g.life;
            victim=playerStarts ? g.life : team.health;
            paired=g;
            g.Suspend();
            releaseGap=Mathf.Clamp(Vector3.Distance(attacker.transform.position,victim.transform.position),.68f,1.06f);
            start=attacker.transform.position;
            anchor=victim.transform.position;
            direction=Vector3.ProjectOnPlane(anchor-start,Vector3.up).normalized;
            from=attacker.transform.rotation;
            targetFrom=victim.transform.rotation;
            attacker.Enter(Condition.Takedown,tuning.takeTime);
            victim.Enter(Condition.BeingTakenDown,tuning.takeTime);
            return true;
        }

        public void Tick()
        {
            if (Locked)
            {
                if (!attacker.Alive || !victim.Alive || attacker.HitAt>=attacker.Started || victim.HitAt>=victim.Started)
                    Finish(false);
                else
                {
                    float t=attacker.Progress;
                    float blend=Mathf.SmoothStep(0,1,t/.21f);
                    float gap=Mathf.Lerp(.29f,releaseGap,Mathf.SmoothStep(0,1,(t-.76f)/.24f));
                    var pos=Vector3.Lerp(start,anchor-direction*gap,blend);
                    pos.y=start.y;
                    var face=Quaternion.LookRotation(direction);
                    attacker.transform.SetPositionAndRotation(pos,Quaternion.Slerp(from,face,blend));
                    victim.transform.SetPositionAndRotation(anchor,Quaternion.Slerp(targetFrom,face,blend));
                    if (t>=1) Finish(true);
                }
            }
            Recover(team.health,null);
            foreach(var g in team.guards) Recover(g.life,g);
        }

        void Finish(bool complete)
        {
            attacker.Enter(Condition.Ready);
            victim.Enter(complete ? Condition.Unconscious : Condition.Ready,tuning.sleepTime);
            if (paired.life.Alive)
            {
                if (complete && victim==paired.life) paired.Down();
                else paired.Resume();
            }
            paired=null;
            attacker=victim=null;
        }

        void Recover(Vital life,Guard g)
        {
            if (!life.Alive) return;
            if (life.State==Condition.Unconscious && life.Progress>=1) Wake(life,g);
            else if (life.State==Condition.WakingUp && life.Progress>=1)
            {
                life.Enter(Condition.Ready);
                if (g!=null) g.Resume();
                else immunity=Time.time+3;
            }
        }

        public void Wake(Vital life,Guard g)
        {
            if (!life.Alive || life.State!=Condition.Unconscious) return;
            life.Enter(Condition.WakingUp,tuning.riseTime);
            g?.RemoveEvidence();
        }
    }
}
