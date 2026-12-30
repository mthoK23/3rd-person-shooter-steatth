using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Field
{
    public sealed partial class Guard
    {
        public readonly int id;
        public readonly Vital life;
        public readonly Awareness eye = new();
        public readonly Magazine weapon;
        public Vector3 Position => body.position;
        public Vector3 SteeringTarget => OnMesh && agent.hasPath ? agent.steeringTarget : Position;
        public Vector3 Memory { get; private set; }
        public Role Task { get; private set; }
        public bool Busy { get; private set; }
        public bool Available => !Busy && !eye.Visible && life.Ready && aid==null;
        public bool Reporting => pending.HasValue;
        public bool Firing => Time.time < flash;
        public bool Low => Task == Role.Cover && Arrived;
        public Vector3 Velocity => life.Ready && OnMesh ? agent.velocity : default;
        public int Stance => Low ? (weapon.Loading && (Position-Memory).sqrMagnitude>144 ? 2 : 1) : 0;
        public float Height => Stance==2 ? .68f : Stance==1 ? 1.12f : 1.8f;

        readonly Squad squad;
        readonly Balance b;
        readonly Transform body;
        readonly NavMeshAgent agent;
        readonly CapsuleCollider capsule;
        readonly Vector3 home, route;
        readonly HashSet<int> seen = new();
        Vector3 direction, lastSample;
        Report? pending;
        float nextSense, lastSense, nextPlan, nextShot, commit, hold, inspect, flash, pause, lastSeen;
        bool returning, engaged, contactSent, advance;
        int step, scan, burst;
        float blockedUntil;
        bool Arrived => squad.field.Slot(id) is Vector3 p && (Position-p).sqrMagnitude < .85f;

        public Guard(Squad group,Vital actor,Vector3 post,int index)
        {
            id=index; squad=group; b=group.tuning; life=actor; body=actor.transform;
            home=Position; route=post;
            agent=actor.GetComponent<NavMeshAgent>();
            capsule=actor.GetComponent<CapsuleCollider>();
            agent.updateRotation=false;
            agent.acceleration=24;
            agent.stoppingDistance=.4f;
            weapon=new(b.guard);
            nextSense=Time.time + id*.017f;
            lastSense=Time.time;
            lastSeen=-10;
            life.Impact+=Interrupt;
        }

        void Interrupt()
        {
            pending=null;
            CancelAid();
            avoidAidUntil=Time.time+2;
            hold=Time.time+.28f;
            if (life.Alive) return;
            RemoveEvidence();
            squad.field.Release(id);
            agent.enabled=false;
            capsule.enabled=false;
            squad.evidence.Add(new(Signal.Body,Position,++squad.serial,Time.time));
        }

        void Queue(Signal kind,Vector3 p,float delay,int key=0)
        {
            pending=new(kind,p,key==0 ? ++squad.serial : key,Time.time);
            commit=Time.time+delay;
        }

        void Assign(Vector3 p,bool hard)
        {
            eye.Evidence(hard);
            Busy=true;
            Memory=p;
            nextPlan=inspect=0;
            direction=default;
            squad.field.Release(id);
        }

        public void Receive(Report r)
        {
            if (!life.AwakeGuard || (r.type!=Signal.Noise && !seen.Add(r.id))) return;
            if (r.type==Signal.Noise && Busy && eye.Alert && Time.time-lastSeen<2) return;
            if (aid!=null && (r.type==Signal.Contact || r.type==Signal.Lost || r.type==Signal.Noise))
            {
                CancelAid();
                avoidAidUntil=Time.time+2;
            }
            if (r.Hard) eye.Evidence(true);
            if (eye.Visible || engaged || (!r.Hard && Busy && r.type!=Signal.Noise)) return;
            Assign(r.point,r.Hard);
            if (r.type==Signal.Noise && !Reporting) Queue(Signal.Inquiry,r.point,b.reportDelay);
        }

        int Cone(Vector3 p)
        {
            var d=p-Position;
            d.y=0;
            return Awareness.Band(b,d.sqrMagnitude,Vector3.Dot(body.forward,d.normalized));
        }

        bool Clear(Vector3 p)
        {
            squad.field.Rays++;
            return !Physics.Linecast(Position+Vector3.up*(Height-.14f),p,1);
        }

        void Sense(float now)
        {
            var player=squad.target;
            var p=player.transform.position;
            int band=squad.health.Down || squad.health.State==Condition.BeingTakenDown ? -1 : Cone(p), samples=0;
            if (band>=0)
                for (int i=0;i<3;i++)
                    if (Clear(p+(i==0 ? Vector3.zero : squad.ExposureOffset)+Vector3.up*(player.height*(.44f+.24f*i)))) samples++;
            bool was=eye.Visible, confirmed=eye.Confirmed;
            float exposure=samples<2 ? 0 : samples/3f * Mathf.Lerp(.42f,1,player.height/1.8f);
            if (player.height<1.3f && !eye.Alert && band!=0) exposure*=b.sneakExposure;
            eye.Observe(b,band,exposure,now,now-lastSense);
            lastSense=now;
            nextSense=now+(Busy || eye.Visible || band>=0 ? .085f : .23f);
            if (eye.Visible)
            {
                CancelAid();
                if (was && (p-lastSample).sqrMagnitude>.002f) direction=(p-lastSample).normalized;
                lastSample=Memory=p+squad.ExposureOffset;
                lastSeen=now;
                inspect=0;
                if (!Busy && eye.Zone>=2)
                {
                    Busy=true;
                    Queue(Signal.Inquiry,p,b.reportDelay);
                }
                if (!confirmed && eye.Confirmed)
                {
                    pending=null;
                    engaged=true;
                    contactSent=false;
                    hold=eye.ReadyAt;
                    squad.Spotted?.Invoke(this);
                    nextPlan=0;
                }
                return;
            }
            if (was && engaged)
            {
                nextPlan=0;
                if (contactSent) Queue(Signal.Lost,Memory,b.reportDelay);
            }
            if (squad.evidence.Count==0 || engaged || Reporting) return;
            var item=squad.evidence[scan++ % squad.evidence.Count];
            if (item.type!=Signal.Unconscious && seen.Contains(item.id)) return;
            if (Cone(item.point)<0 || !Clear(item.point+Vector3.up*.35f)) return;
            if (item.type==Signal.Unconscious) ConsiderAid(item,now);
            if (!seen.Add(item.id)) return;
            Assign(item.point,true);
            hold=now+.55f;
            Queue(item.type,item.point,1.3f,item.id);
        }

        void Shoot(float now)
        {
            if (now<nextShot || weapon.Loading) return;
            Vector3 origin=Position+Vector3.up*(Height-.2f);
            Vector3 target=Memory+Vector3.up*(squad.target.height*.69f);
            if (now<blockedUntil || Vector3.Dot(body.forward,(Memory-Position).normalized)<.8f) return;
            if (!Clear(target))
            {
                blockedUntil=now+.12f;
                return;
            }
            if (!weapon.Shoot(now,out _)) return;
            flash=now+.12f;
            if (++burst%3==0) nextShot=now+.72f;
            var ray=(target-origin).normalized+Random.insideUnitSphere*weapon.spec.spread;
            var end=origin+ray*55;
            if (Physics.Raycast(origin,ray,out var hit,55,1 | 1<<8 | 1<<9))
            {
                end=hit.point;
                if (hit.collider.gameObject.layer==8) squad.health.Damage(weapon.spec.damage);
            }
            squad.Trace?.Invoke(origin,end,false);
            if (!Reporting && !contactSent) Queue(Signal.Contact,Memory,b.reportDelay);
            if (weapon.Loaded==0) { weapon.Reload(now); nextPlan=0; }
        }

        void Plan(float now,bool fight)
        {
            if (now<nextPlan) return;
            if (!eye.Visible && Busy && !engaged && !weapon.Loading &&
                (Task==Role.Investigate || Task==Role.Search) && squad.field.Slot(id).HasValue &&
                (Arrived || agent.hasPath) && !advance) return;
            nextPlan=now+.18f;
            Role role=Role.Patrol;
            Vector3 goal=returning ? home : route;
            if (Busy)
            {
                goal=Memory;
                role=eye.Alert ? Role.Search : Role.Investigate;
                if (fight || (engaged && now-lastSeen<1.6f)) role=squad.Assignment(this,now);
                if (weapon.Loading || (life.HP<40 && now-life.HitAt<2)) role=Role.Cover;
            }
            if (role==Role.Investigate && eye.Checks>0) role=Role.Search;
            int sector=role==Role.Search ? eye.Checks : step;
            step++;
            if (!squad.field.Move(id,agent,role,goal,direction,sector))
            {
                if (step%4==0) squad.field.Move(id,agent,Role.Investigate,goal,default,step);
                return;
            }
            advance=false;
            Task=role;
            nextPlan=now+(Busy ? 1.45f : 2.6f);
            agent.speed=Busy ? (eye.Alert ? 4.2f : 2.9f) : 1.65f;
        }

        public void Tick(float now,float dt)
        {
            if (!life.AwakeGuard || !OnMesh) return;
            weapon.Tick(now,false);
            if (now>=nextSense) Sense(now);
            if (agent.isPathStale || (agent.hasPath && agent.pathStatus!=NavMeshPathStatus.PathComplete))
            {
                squad.field.Release(id);
                agent.ResetPath();
                nextPlan=now;
            }
            bool wait=now<Mathf.Max(hold,eye.ReadyAt);
            bool fight=eye.Confirmed && eye.Visible && !wait;
            if (!wait && engaged && !eye.Visible && !Reporting && !contactSent)
                Queue(Signal.Contact,Memory,b.reportDelay);
            if (pending is Report r && now>=commit && !wait)
            {
                squad.Broadcast(this,r);
                if (r.type==Signal.Contact) contactSent=true;
                pending=null;
            }
            if (aid!=null)
            {
                if (wait || Reporting)
                {
                    agent.isStopped=true;
                    return;
                }
                if (Assist(now,dt)) return;
            }
            if (fight && (Position-Memory).sqrMagnitude<4 && squad.close.Start(this,false)) return;
            bool glance=!Busy && (eye.Visible || now-lastSeen<.65f);
            agent.isStopped=wait || glance || now<pause;
            if (!agent.isStopped) Plan(now,fight);
            if (fight) Shoot(now);
            if (!wait && !eye.Visible && Arrived && now>=pause && !weapon.Loading)
            {
                if (!Busy) { returning=!returning; pause=now+1.4f; nextPlan=pause; }
                else if (Task==Role.Search || Task==Role.Investigate)
                {
                    if (inspect==0) inspect=now+1.6f;
                    if (now>=inspect && !Reporting && now-lastSeen>1.5f)
                    {
                        inspect=nextPlan=0;
                        advance=true;
                        squad.cleared++;
                        if (eye.Check())
                        {
                            Busy=engaged=contactSent=false;
                            returning=true;
                            squad.field.Release(id);
                        }
                    }
                }
            }
            Vector3 face=eye.Visible || glance || wait ? Memory-Position : agent.desiredVelocity;
            if (face.sqrMagnitude<.05f && Busy) face=Quaternion.Euler(0,Mathf.Sin(now*2)*55,0)*(Memory-Position);
            face.y=0;
            if (face.sqrMagnitude>.001f)
                body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(face),dt*410);
            capsule.height=Height;
            capsule.center=Vector3.up*(Height/2);
        }
    }
}
