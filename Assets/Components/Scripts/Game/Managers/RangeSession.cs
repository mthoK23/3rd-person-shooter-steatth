using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Field
{
    public sealed class RangeSession : MonoBehaviour
    {
        public System.Func<Commands> ReadInput=Commands.Read;
        public Balance balance;
        public NavMeshData surface;
        public Camera view;
        public GameObject model;
        public AnimationClip[] clips;
        public AudioClip alertSound;
        public Spotlight Focus { get; private set; }
        public AvatarMask upper;
        public Material playerSuit, gun, trail;
        public GuardActor patrol, sentry;
        public Station[] stations;
        [Range(1,24)] public int stressCount=16;
        public Squad Team { get; private set; }
        public Operator Player { get; private set; }
        public static int Lane=5;
        int priorSync, priorCap;
        public static readonly string[] Names={"Range","Vision","Corners","Evidence","Squad","Yard","Load","Close quarters"};
        static readonly int[] counts={0,1,2,3,5,7,16,3};
        static int cap=60;
        static bool blur;
        NavMeshDataInstance nav;
        Rig playerRig;
        Rig[] rigs;
        Traces traces;
        Lens lens;
        public FieldOverlay Overlay { get; private set; }
        Station nearby;
        bool paused, debug;
        float aiMs,frameMs;
        long allocated;
        int tick;

        void Start()
        {
            nav=NavMesh.AddNavMeshData(surface);
            var placed=FindObjectsByType<GuardActor>();
            int generated=Lane==6 ? stressCount : counts[Lane];
            int count=generated+placed.Length;
            Vector3 start=Lane==7 ? new(-22,.04f,-18) : Lane>=5 ? new(0,.04f,32) : new((Lane-2)*22,.04f,-18);
            var actor=new GameObject("Operative",typeof(Vital));
            actor.layer=8;
            actor.transform.position=start;
            var motor=actor.AddComponent<CharacterController>();
            motor.height=1.8f;
            motor.radius=.28f;
            motor.center=Vector3.up*.9f;
            motor.stepOffset=.26f;
            motor.skinWidth=.034f;
            Team=new(balance,motor,count);
            Focus=new(view,alertSound,Team);
            Player=new(Team,view,Focus);
            playerRig=Suit(actor,playerSuit);
            traces=new(transform,trail);
            Team.Trace=traces.Show;
            rigs=new Rig[count];
            for(int i=0;i<generated;i++) Spawn(start,i);
            foreach(var guard in placed)
            {
                if (guard.gameObject.scene!=gameObject.scene) continue;
                if (!NavMesh.SamplePosition(guard.transform.position,out var hit,2,1))
                {
                    Debug.LogWarning("Guard outside the NavMesh",guard);
                    guard.gameObject.SetActive(false);
                    continue;
                }
                guard.transform.position=hit.position;
                var goal=guard.transform.TransformPoint(guard.patrolOffset);
                int index=Team.guards.Count;
                rigs[index]=guard.Join(this,NavMesh.SamplePosition(goal,out var end,2,1) ? end.position : hit.position);
            }
            if (Team.guards.Count!=count) System.Array.Resize(ref rigs,Team.guards.Count);
            lens=view.GetComponent<Lens>();
            lens.blur=blur;
            priorSync=QualitySettings.vSyncCount;
            priorCap=Application.targetFrameRate;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=cap;
            Pause(false);
        }

        Rig Suit(GameObject actor,Material material)
        {
            var rig=actor.AddComponent<Rig>();
            rig.Bind(model,clips,upper,material,gun);
            return rig;
        }

        void Spawn(Vector3 start,int i)
        {
            bool yard=Lane>=5;
            float x=yard ? ((i*3)%7-3)*6 : i==0 ? 0 : (i%2==1 ? -1 : 1)*((i+1)/2)*3;
            float z=yard ? 14+i%3*8+i/7*4 : Lane==1 ? 33 : Lane==3 ? 12+i*4 : 17+i*4;
            Vector3 pos=start+new Vector3(x,0,z);
            if (Lane==7) pos=start+(i==0 ? new Vector3(0,0,4) : new Vector3(i==1 ? 6 : -6,0,16));
            if (!NavMesh.SamplePosition(pos,out var hit,5,1)) throw new System.InvalidOperationException("Guard off mesh "+i);
            bool fixedPost=Lane==1 || (Lane==7 && i==0);
            var actor=Instantiate(fixedPost ? sentry : patrol,hit.position,Quaternion.Euler(0,Lane==7 ? 0 : 180,0));
            actor.name="Patrol "+i;
            var offset=Lane==7 ? Vector3.forward*6 : new Vector3(i%2==0 ? 4 : -4,0,-5);
            rigs[i]=actor.Join(this,hit.position+offset);
        }

        void Pause(bool state)
        {
            paused=state;
            Cursor.visible=state;
            Cursor.lockState=state ? CursorLockMode.None : CursorLockMode.Locked;
            Focus.Pause(state);
        }

        void OnDestroy()
        {
            if (nav.valid) nav.Remove();
            QualitySettings.vSyncCount=priorSync;
            Application.targetFrameRate=priorCap;
            Time.timeScale=1;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        public void ResetLane(int lane)
        {
            Lane=lane;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        public void ToggleOverlay()
        {
            if (!Overlay)
            {
                Overlay=view.gameObject.AddComponent<FieldOverlay>();
                Overlay.Bind(Team,Player);
            }
            else Overlay.enabled=!Overlay.enabled;
        }

        void Update()
        {
            var k=Keyboard.current;
            if (k!=null)
            {
                if (k.escapeKey.wasPressedThisFrame) Pause(!paused);
                if (k.f8Key.wasPressedThisFrame && Team.health.Alive)
                    Team.health.Invulnerable=!Team.health.Invulnerable;
                if (k.f11Key.wasPressedThisFrame) { ResetLane(7); return; }
                if (k.f9Key.wasPressedThisFrame && Debug.isDebugBuild) ToggleOverlay();
                if (k.f10Key.wasPressedThisFrame && Debug.isDebugBuild) debug=!debug;
                if (k.backspaceKey.wasPressedThisFrame) { ResetLane(Lane); return; }
                for(int i=0;i<7;i++)
                    if(k[(Key)((int)Key.F1+i)].wasPressedThisFrame) { ResetLane(i); return; }
            }
            if (paused) return;
            Team.close.Tick();
            if (!Team.health.Alive)
            {
                if (Focus.Subject!=null) Focus.Stop();
                traces.Tick();
                playerRig.Pose(default,0,0,false,Player.Gun,Team.health);
                return;
            }
            float now=Time.time, dt=Time.deltaTime;
            Player.Tick(now,dt,ReadInput());
            nearby=null;
            float best=5;
            foreach(var station in stations)
            {
                float d=(Player.Position-station.transform.position).sqrMagnitude;
                if (d>=best || !station.Available(Player.Gun)) continue;
                if (Physics.Linecast(Player.Position+Vector3.up*.65f,station.transform.position,out var hit,1)
                    && hit.transform!=station.transform) continue;
                best=d;
                nearby=station;
            }
            if (Team.health.Ready && nearby && k!=null && k.eKey.wasPressedThisFrame) nearby.Activate(Team,Player.Gun);
            double before=Time.realtimeSinceStartupAsDouble;
            long bytes=System.GC.GetAllocatedBytesForCurrentThread();
            Team.field.Begin(Player.Position,balance.pathsPerFrame);
            for (int i=0;i<rigs.Length;i++) Team.guards[(tick+i)%rigs.Length].Tick(now,dt);
            tick++;
            allocated=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
            aiMs=Mathf.Lerp(aiMs,(float)(Time.realtimeSinceStartupAsDouble-before)*1000,.08f);
            frameMs=Mathf.Lerp(frameMs,Time.unscaledDeltaTime*1000,.08f);
            traces.Tick();
            playerRig.Pose(Player.Velocity,Player.PoseStance,Player.Aiming ? Player.Pitch : 0,now<Player.ShotUntil,Player.Gun,Team.health,
                Player.Holstered,Player.InCover,Player.Aiming || Player.Peeking || Mathf.Abs(Player.Lean)>.1f,Player.Lean,Player.Aiming);
            for(int i=0;i<rigs.Length;i++)
            {
                var g=Team.guards[i];
                rigs[i].Pose(g.Velocity,g.Stance,0,g.Firing,g.weapon,g.life,false,g.Low,g.eye.Visible && !g.weapon.Loading);
            }
        }

        static void Bar(float x,float y,float width,float height,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void OnGUI()
        {
            if (Player==null) return;
            float w=Screen.width,h=Screen.height,x=w/2,y=h/2;
            if (Team.health.Invulnerable) GUI.Box(new(w-208,h-117,176,25),"F8   /   GOD MODE");
            if (paused)
            {
                GUI.Box(new(x-170,y-175,340,350),"FIELD   /   GRAPHICS");
                if (GUI.Button(new(x-135,y-128,270,34),"Frame limit     "+cap+" fps"))
                    Application.targetFrameRate=cap=cap==60 ? 30 : 60;
                lens.blur=blur=GUI.Toggle(new(x-130,y-78,250,30),blur,"   Camera motion blur");
                GUI.Label(new(x-132,y-36,300,145),"F1  Range       F2  Vision       F3  Corners\nF4  Evidence   F5  Squad       F6  Yard\nF7  Load     F8  God mode     F10  Diagnostics\nF9  Wireframe     F11  Close quarters\nC / Z    Crouch / prone      Q    Shoulder\n1 / 2  Equip   H  Holster   R  Reload   E  Use");
                if (GUI.Button(new(x-135,y+112,270,34),"Resume")) Pause(false);
                return;
            }
            if (Event.current.type!=EventType.Repaint) return;
            if (!Team.health.Alive) { GUI.Box(new(x-134,y-25,268,50),"DOWN    /    Backspace to reset"); return; }
            var gunState=Player.Gun;
            float now=Time.time;
            GUI.Box(new(w-208,h-86,176,55),"");
            GUI.Label(new(w-194,h-80,175,24),Player.Holstered ? "HOLSTERED" : $"{gunState.spec.name}      {gunState.Loaded:00}   /   {gunState.Stock:000}");
            string mod=gunState.spec.quietShots==0 ? "AUTO" : gunState.Quiet>0 ? "SUP   "+gunState.Quiet : "SUP   BROKEN";
            GUI.Label(new(w-194,h-58,175,24),Player.Holstered ? "H   /   DRAW" : gunState.Loading ? "RELOADING" : now<Player.EmptyUntil ? "EMPTY   /   R" : mod);
            if (!Team.health.Ready)
            {
                var status=Team.health.State==Condition.Unconscious ?
                    $"UNCONSCIOUS    {Mathf.CeilToInt(Team.health.Duration*(1-Team.health.Progress))}s    /    Backspace reset" :
                    Team.health.State.ToString();
                GUI.Box(new(x-160,y+78,320,28),status);
            }
            else if (Player.Nearby!=null) GUI.Box(new(x-90,y+78,180,28),"F    /    Takedown");
            else if (nearby) GUI.Box(new(x-72,y+78,144,28),"E    /    "+nearby.action);
            float size=Player.Holstered ? 0 : now<Player.HitUntil ? 8 : Player.Aiming ? 4 : 2;
            Bar(x-size/2,y-size/2,size,size,now<Player.HitUntil ? Color.red : Color.white);
            float damage=Mathf.Clamp01(1-(now-Team.health.HitAt)*2);
            if (damage>0) Bar(0,0,w,h,new Color(.75f,.08f,.02f,damage*.24f));
            Bar(w-208,h-31,1.76f*Team.health.HP,3,new Color(.35f,.87f,.74f));
            float awareness=0;
            foreach(var g in Team.guards)
            {
                if (!g.life.Alive) continue;
                if (g.life.Down)
                {
                    var sleep=view.WorldToScreenPoint(g.Position+Vector3.up*.62f);
                    if (sleep.z>0 && (debug || !Physics.Linecast(view.transform.position,g.Position+Vector3.up*.4f,1)))
                        GUI.Label(new(sleep.x-10,h-sleep.y,70,22),g.life.State==Condition.Unconscious ? "Zzz" : "Rising");
                    continue;
                }
                awareness=Mathf.Max(awareness,g.eye.Meter);
                var p=view.WorldToScreenPoint(g.Position+Vector3.up*2.15f);
                if (p.z>0 && (g.eye.Visible || debug))
                {
                    Bar(p.x-22,h-p.y,44,4,Color.black);
                    Bar(p.x-22,h-p.y,.44f*g.eye.Meter,4,g.eye.Confirmed ? Color.red : Color.yellow);
                    if (g.eye.ReadyAt>now) GUI.Label(new(p.x-5,h-p.y-25,45,25),"!");
                }
            }
            if (awareness>0) Bar(x-awareness,36,awareness*2,4,awareness>=99 ? Color.red : Color.yellow);
            if (Overlay && Overlay.enabled)
            {
                GUI.Box(new(14,h-74,382,58),"");
                GUI.Label(new(24,h-70,375,50),"F9    NAV MESH     /     Vision limits   red · gold · blue\nWhite   steering     Purple   slot     Orange   memory");
            }
            if (!debug) return;
            var f=Team.field;
            GUI.Box(new(10,10,450,88+rigs.Length*19),"");
            GUI.Label(new(20,16,430,65),$"{Names[Lane]}   {frameMs:F1} ms    AI {aiMs:F2} ms   {allocated} B   {rigs.Length} agents\nPaths {f.Paths}   rays {f.Rays}   cells {f.Points}   swaps {f.Changes}   reports {Team.messages}\nID    Task     Zone    Strikes    Checks    Alert    Radio    Destination");
            foreach(var g in Team.guards)
                GUI.Label(new(20,78+19*g.id,430,20),$"{g.id}    {(!g.life.Alive ? "Dead" : !g.life.Ready ? g.life.State.ToString() : g.Helping!=null ? "Assist" : g.Task.ToString())}    Z{g.eye.Zone}    {g.eye.Strikes}    {g.eye.Checks}    {g.eye.Alert}    {g.Reporting}    {f.Slot(g.id):F0}");
        }
    }
}
