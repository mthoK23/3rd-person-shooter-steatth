using UnityEngine;
using UnityEngine.InputSystem;

namespace Field
{
    public struct Commands
    {
        public Vector3 move;
        public Vector2 look;
        public bool takedown, crouch, prone, shoulder, sprint, holster, pistol, rifle, reload, aim, press, held;

        public static Commands Read()
        {
            var k=Keyboard.current;
            var m=Mouse.current;
            var pad=Gamepad.current;
            Vector2 stick=pad==null ? default : pad.leftStick.ReadValue();
            Vector2 pan=pad==null ? default : pad.rightStick.ReadValue()*(1300*Time.unscaledDeltaTime);
            Vector3 move=k==null ? default : new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
            if (stick.sqrMagnitude>move.sqrMagnitude) move=new(stick.x,0,stick.y);
            if (k==null || m==null) return new Commands { move=move, look=pan };
            return new Commands
            {
                move=move,
                look=m.delta.ReadValue()+pan, aim=m.rightButton.isPressed,
                held=m.leftButton.isPressed, press=m.leftButton.wasPressedThisFrame,
                takedown=k.fKey.wasPressedThisFrame, crouch=k.cKey.wasPressedThisFrame, prone=k.zKey.wasPressedThisFrame,
                shoulder=k.qKey.wasPressedThisFrame, sprint=k.leftShiftKey.isPressed,
                holster=k.hKey.wasPressedThisFrame, pistol=k.digit1Key.wasPressedThisFrame, rifle=k.digit2Key.wasPressedThisFrame,
                reload=k.rKey.wasPressedThisFrame
            };
        }
    }

    public sealed class Operator
    {
        readonly CharacterController motor;
        readonly Transform body;
        readonly Camera view;
        readonly Spotlight focus;
        readonly Steering steering;
        readonly Squad squad;
        readonly Magazine[] gear;
        int slot;
        bool locked;
        public Guard Nearby { get; private set; }
        readonly SphereCollider exposed;
        float shoulder=1, edgeHold;
        int edgeSide;
        public float Lean { get; private set; }
        public int Edge => steering.Edge;
        public float Shoulder => shoulder;
        bool pendingPeekShot;
        float peekStart;
        float yaw, pitch=9, side=1, zoom, kick, vertical, swap;
        public Magazine Gun => gear[slot];
        public bool Aiming { get; private set; }
        public bool Holstered { get; private set; }
        public bool InCover => steering.InCover;
        public Vector3 WallNormal => steering.WallNormal;
        public bool Peeking { get; private set; }
        public int PoseStance => Peeking ? 0 : Stance;
        public float HitUntil, ShotUntil, EmptyUntil;
        public int Stance { get; private set; }
        public float Pitch => pitch;
        public Vector3 Position => body.position;
        public Vector3 Velocity => motor.velocity;

        public Operator(Squad team,Camera camera,Spotlight spotlight=null)
        {
            focus=spotlight; squad=team; view=camera; motor=team.target; body=motor.transform;
            steering=new(body.eulerAngles.y);
            var peek=new GameObject("Exposed shoulder");
            peek.layer=8;
            peek.transform.SetParent(body,false);
            exposed=peek.AddComponent<SphereCollider>();
            exposed.radius=.19f;
            Physics.IgnoreCollision(motor,exposed);
            exposed.enabled=false;
            gear=new[]{new Magazine(team.tuning.pistol),new Magazine(team.tuning.rifle)};
        }

        public void Tick(float now,float dt,Commands input)
        {
            Nearby=squad.close.Candidate();
            if (input.takedown && Nearby!=null) squad.close.Start(Nearby,true);
            if (!squad.health.Ready)
            {
                locked=true;
                Aiming=Peeking=pendingPeekShot=false;
                Lean=zoom=0;
                Nearby=null;
                squad.ExposureOffset=default;
                exposed.enabled=false;
                Gun.Tick(now,true);
                if (focus?.Subject!=null) focus.Stop();
                motor.height=squad.health.Down ? .62f : 1.8f;
                motor.center=Vector3.up*(motor.height*.5f);
                Frame(Quaternion.Euler(12,yaw,0));
                return;
            }
            if (locked)
            {
                steering.Reset(body.eulerAngles.y);
                locked=false;
            }
            if (input.crouch) Stance=Stance==1 ? 0 : 1;
            if (input.prone) Stance=Stance==2 ? 0 : 2;
            if (input.shoulder) side=-side;
            var axes=input.move;
            bool run=input.sprint && axes.sqrMagnitude>0 && Stance==0;
            int desired=input.pistol ? 0 : input.rifle ? 1 : slot;
            bool previous=Holstered;
            if (input.holster) Holstered=!Holstered;
            if (input.pistol || input.rifle) Holstered=false;
            Gun.Tick(now,run || Holstered || desired!=slot);
            if (desired!=slot || previous!=Holstered) { slot=desired; swap=now+.15f; }
            if (!Holstered && !run && input.reload) Gun.Reload(now);
            Aiming=!Holstered && !run && input.aim && !Gun.Loading;
            float blend=1-Mathf.Exp(-17*dt);
            zoom=Mathf.Lerp(zoom,Aiming ? 1 : 0,blend);
            Vector2 delta=input.look*Mathf.Lerp(.12f,.067f,zoom);
            yaw+=delta.x;
            pitch=Mathf.Clamp(pitch-delta.y,-60,66);
            var heading=Quaternion.Euler(0,yaw,0);
            var move=heading*Vector3.ClampMagnitude(axes,1);
            float speed=Stance==2 ? 1.05f : Stance==1 ? squad.tuning.crouchSpeed : run ? squad.tuning.sprint : squad.tuning.walk;
            bool trigger=!Holstered && (slot==1 ? input.held : input.press);
            Vector3 forward=heading*Vector3.forward;
            steering.Probe(Position,forward,move,!run && Stance!=2);
            if (Edge!=0) { edgeHold=now+.25f; edgeSide=Edge; }
            float shoulderGoal=now<edgeHold && !Holstered ? edgeSide : side;
            shoulder=Mathf.Lerp(shoulder,shoulderGoal,blend);
            bool leanOut=Edge!=0 && !Holstered && (pendingPeekShot || Aiming || trigger || now<ShotUntil+.22f);
            if (!leanOut || Mathf.Abs(Lean)<.01f) peekStart=now;
            Lean=Mathf.Lerp(Lean,leanOut ? Edge : 0,blend);
            bool lowWall=InCover && Stance==1 && !Holstered &&
                !Physics.Raycast(Position+Vector3.up*1.44f,forward,1.12f,1);
            if ((!lowWall && Edge==0) || Gun.Loading || now<swap || Holstered) pendingPeekShot=false;
            else if (trigger && (lowWall && motor.height<1.68f || Edge!=0 && (Lean*Edge<.92f || now-peekStart<(Aiming ? .26f : .1f))))
                pendingPeekShot=true;
            if (pendingPeekShot && Edge!=0) Lean=Mathf.Lerp(Lean,Edge,blend);
            Peeking=lowWall && (Aiming || trigger || pendingPeekShot || now<ShotUntil+.16f);
            float h=PoseStance==2 ? .62f : PoseStance==1 ? 1.12f : 1.8f;
            motor.height=Mathf.Lerp(motor.height,h,blend);
            motor.center=Vector3.up*(motor.height*.5f);
            vertical=motor.isGrounded ? -2 : Mathf.Max(-20,vertical-22*dt);
            var travel=steering.Travel(move,speed*(Aiming ? .7f : 1),dt);
            motor.Move((travel+Vector3.up*vertical)*dt);
            bool sighted=Aiming || trigger || Peeking || pendingPeekShot || (!Holstered && now<ShotUntil+.22f);
            Vector3 facing=sighted ? forward : InCover ? WallNormal : travel;
            body.rotation=steering.Face(facing,dt,sighted);
            squad.ExposureOffset=Quaternion.Euler(0,yaw,0)*Vector3.right*(Lean*.43f);
            exposed.enabled=Mathf.Abs(Lean)>.12f;
            if (exposed.enabled) exposed.center=body.InverseTransformDirection(squad.ExposureOffset)+Vector3.up*(motor.height*.78f);
            kick=Mathf.MoveTowards(kick,0,dt*9);
            Frame(Quaternion.Euler(pitch-kick,yaw,0));
            focus?.Frame(Time.unscaledDeltaTime);
            if (pendingPeekShot)
            {
                if (lowWall && motor.height<1.68f || Edge!=0 && (Lean*Edge<.92f || now-peekStart<(Aiming ? .26f : .1f))) return;
                trigger=true;
                pendingPeekShot=false;
            }
            if (run || !trigger || now<swap) return;
            if (Gun.Shoot(now,out bool quiet)) Fire(now,quiet);
            else if (Gun.Loaded==0) EmptyUntil=now+.4f;
        }

        void Frame(Quaternion aim)
        {
            var pivot=Position+Vector3.up*(motor.height*.87f);
            var offset=aim*new Vector3(shoulder*Mathf.Lerp(Mathf.Lerp(.63f,.48f,zoom),.84f,Mathf.Abs(Lean)),.22f,-Mathf.Lerp(3.15f,1.52f,zoom));
            float distance=offset.magnitude;
            if (Physics.SphereCast(pivot,.17f,offset.normalized,out var hit,distance,1))
                distance=Mathf.Max(.03f,hit.distance-.04f);
            view.transform.SetPositionAndRotation(pivot+offset.normalized*distance,aim);
            view.fieldOfView=Mathf.Lerp(63,45,zoom);
        }

        public static bool Shot(Vector3 chest,Vector3 muzzle,Vector3 goal,out RaycastHit hit)
        {
            const int mask=1 | 1<<9;
            return Physics.Linecast(chest,muzzle,out hit,mask) || Physics.Linecast(muzzle,goal,out hit,mask);
        }

        void Fire(float now,bool quiet)
        {
            var ray=view.ViewportPointToRay(new Vector3(.5f,.5f,0));
            float spread=Gun.spec.spread*(Aiming ? 1 : 3)*(Velocity.sqrMagnitude>1 ? 1.6f : 1);
            Vector3 dir=(ray.direction+Random.insideUnitSphere*spread).normalized;
            Vector3 goal=ray.origin+dir*110;
            if (Physics.Raycast(ray.origin,dir,out var intent,110,1 | 1<<9)) goal=intent.point+dir*.04f;
            Vector3 chest=Position+Vector3.up*(motor.height*.81f);
            Vector3 hand=chest+squad.ExposureOffset+Quaternion.Euler(0,yaw,0)*Vector3.right*(shoulder*.19f);
            Vector3 muzzle=hand+ray.direction*.57f;
            if (Physics.Linecast(chest,hand,out var hit,1 | 1<<9) || Shot(hand,muzzle,goal,out hit))
            {
                goal=hit.point;
                if (hit.collider.TryGetComponent<Vital>(out var victim))
                {
                    bool head=hit.point.y>hit.collider.bounds.max.y-.29f;
                    victim.Damage(head ? 100 : Gun.spec.damage);
                    HitUntil=now+.16f;
                }
            }
            squad.Trace?.Invoke(muzzle,goal,true);
            squad.Noise(Position,quiet ? 5 : 33);
            ShotUntil=now+.105f;
            kick=Mathf.Min(4,kick+(slot==0 ? 1.2f : .82f));
        }
    }
}
