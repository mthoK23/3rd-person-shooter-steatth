using UnityEngine;

namespace Field
{
    public sealed partial class Guard
    {
        Guard aid, helper;
        float retryRoute, deadline, avoidAidUntil;
        int evidenceId;
        public bool OnMesh => agent.enabled && agent.isOnNavMesh;
        public Guard Helping => aid;

        internal void Suspend()
        {
            CancelAid();
            pending=null;
            engaged=Busy=contactSent=false;
            eye.LoseContact();
            squad.field.Release(id);
            agent.ResetPath();
            agent.isStopped=true;
            weapon.Tick(Time.time,true);
            capsule.enabled=false;
            Task=Role.Patrol;
        }

        internal void Down()
        {
            evidenceId=++squad.serial;
            squad.evidence.Add(new(Signal.Unconscious,Position,evidenceId,Time.time));
            capsule.height=.36f;
            capsule.radius=.18f;
            capsule.center=Vector3.up*.19f;
            capsule.enabled=true;
        }

        internal void RemoveEvidence()
        {
            helper?.CancelAid();
            if (evidenceId==0) return;
            for(int i=squad.evidence.Count-1;i>=0;i--)
                if (squad.evidence[i].id==evidenceId) squad.evidence.RemoveAt(i);
            evidenceId=0;
        }

        internal void Resume()
        {
            capsule.radius=.33f;
            capsule.height=1.8f;
            capsule.center=Vector3.up*.9f;
            capsule.enabled=true;
            if (OnMesh) agent.isStopped=false;
            lastSense=Time.time;
            nextPlan=nextSense=pause=hold=inspect=0;
            returning=true;
            avoidAidUntil=Time.time+2;
        }

        void ConsiderAid(Report item,float now)
        {
            if (aid!=null || engaged || eye.Visible || weapon.Loading || now<avoidAidUntil) return;
            if (Busy && eye.Alert && !seen.Contains(item.id) && Task==Role.Engage) return;
            foreach(var ally in squad.guards)
            {
                if (ally.evidenceId!=item.id || ally.helper!=null ||
                    !ally.life.Alive || ally.life.State!=Condition.Unconscious) continue;
                ally.helper=this;
                aid=ally;
                Busy=true;
                retryRoute=0;
                deadline=now+18;
                squad.field.Release(id);
                return;
            }
        }

        void CancelAid()
        {
            if (aid==null) return;
            aid.helper=null;
            aid=null;
            if (life.State==Condition.RevivingAlly) life.Enter(Condition.Ready);
            if (OnMesh)
            {
                agent.ResetPath();
                agent.isStopped=false;
            }
            avoidAidUntil=Time.time+1;
            nextPlan=0;
        }

        bool Assist(float now,float dt)
        {
            if (!aid.life.Alive || aid.life.State!=Condition.Unconscious || now>deadline || eye.Visible)
            {
                CancelAid();
                return false;
            }
            Vector3 offset=aid.Position-Position;
            offset.y=0;
            bool close=offset.sqrMagnitude<=1.42f*1.42f && Clear(aid.Position+Vector3.up*.24f);
            agent.isStopped=close;
            if (!close)
            {
                if (life.State==Condition.RevivingAlly) { CancelAid(); return false; }
                if (now>=retryRoute)
                {
                    agent.speed=3.4f;
                    var goal=aid.Position-offset.normalized*.82f;
                    if (squad.field.TryApproach(agent,goal,out bool issued)) retryRoute=now+1.6f;
                    else if (issued) { CancelAid(); return false; }
                }
                offset=agent.desiredVelocity;
            }
            if (offset.sqrMagnitude>.001f)
                body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(offset),dt*450);
            if (!close) return true;
            if (life.Ready)
            {
                if (Vector3.Dot(body.forward,offset.normalized)>.9f)
                    life.Enter(Condition.RevivingAlly,b.nudgeTime);
            }
            else if (life.Progress>=1) squad.close.Wake(aid.life,aid);
            return true;
        }
    }
}
