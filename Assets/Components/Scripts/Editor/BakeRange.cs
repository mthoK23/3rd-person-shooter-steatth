using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Field.Editor
{
    public static class BakeRange
    {
        const string Folder="Assets/Components/Systems/Data/";
        const string Clips=MotionRoot+"clips/";
        const string ScenePath="Assets/Scenes/Scene01.unity";
        const string Pack="Assets/Components/animations/Shooter Pack/";
        const string Fx="Assets/Bullet FX Pack Trail, Fire, Energy/Materials/";

        static T Asset<T>(T asset,string name) where T:Object
        {
            string path=(asset is AnimationClip || asset is AvatarMask ? Clips : Folder)+name;
            T current=AssetDatabase.LoadAssetAtPath<T>(path);
            if (current) { EditorUtility.CopySerialized(asset,current); return current; }
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }

        static Material Paint(string name,string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            var mat=new Material(Shader.Find("Standard")) {color=color,name=name};
            mat.SetFloat("_Glossiness",.18f);
            return Asset(mat,name+".mat");
        }

        const string MotionRoot="Assets/Components/animations/";
        const string Adventure=MotionRoot+"action adventure locomotion pack/";
        const string Extracted="Adventure/";

        static AnimationClip Clip(string name) => Extract(Pack,name,"",name!="walking to dying");

        static AnimationClip Extract(string source,string name,string folder,bool loop)
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(source+name+".fbx").OfType<AnimationClip>()
                .First(c=>!c.name.StartsWith("__preview__"));
            if (!clip.humanMotion) throw new System.Exception("Invalid motion "+name);
            var copy=Object.Instantiate(clip);
            copy.name=name;

            // The controller owns travel. Keep vertical motion, including the fall.
            foreach (var binding in AnimationUtility.GetCurveBindings(copy))
            {
                if (binding.propertyName!="RootT.x" && binding.propertyName!="RootT.z") continue;
                AnimationUtility.SetEditorCurve(copy,binding,AnimationCurve.Constant(0,clip.length,0));
            }
            if (source==Adventure && (name=="idle (4)" || name.Contains("sneak")))
                FaceForward(copy);
            var settings=AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime=loop;
            settings.loopBlend=loop;
            settings.keepOriginalPositionXZ=false;
            settings.loopBlendPositionXZ=false;
            settings.keepOriginalPositionY=true;
            settings.loopBlendPositionY=true;
            settings.keepOriginalOrientation=true;
            settings.loopBlendOrientation=true;
            AnimationUtility.SetAnimationClipSettings(copy,settings);
            return Asset(copy,folder+name+".anim");
        }

        static AnimationClip Slice(string file,string label,int first,int last,bool loop=false,bool mirror=false)
        {
            var source=AssetDatabase.LoadAllAssetsAtPath(file+".fbx").OfType<AnimationClip>()
                .First(c=>!c.name.StartsWith("__preview__"));
            var clip=Object.Instantiate(source);
            clip.name=label;
            int frames=Mathf.Abs(last-first);
            float rate=source.frameRate;
            var bindings=AnimationUtility.GetCurveBindings(clip);
            var curves=new AnimationCurve[bindings.Length];
            for(int i=0;i<bindings.Length;i++)
            {
                var input=AnimationUtility.GetEditorCurve(clip,bindings[i]);
                var keys=new Keyframe[frames+1];
                for(int j=0;j<=frames;j++)
                {
                    float time=(first+Mathf.Sign(last-first)*j)/rate;
                    float value=bindings[i].propertyName is "RootT.x" or "RootT.z" ? 0 : input.Evaluate(time);
                    keys[j]=new Keyframe(j/rate,value);
                }
                curves[i]=new AnimationCurve(keys);
                for(int j=0;j<=frames;j++) curves[i].SmoothTangents(j,0);
            }
            AnimationUtility.SetEditorCurves(clip,bindings,curves);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.mirror=mirror;
            settings.startTime=0;
            settings.stopTime=frames/rate;
            settings.loopTime=settings.loopBlend=loop;
            settings.keepOriginalPositionXZ=settings.loopBlendPositionXZ=false;
            settings.keepOriginalPositionY=settings.loopBlendPositionY=true;
            settings.keepOriginalOrientation=settings.loopBlendOrientation=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            return Asset(clip,label+".anim");
        }

        static AnimationClip[] Peeks() => new[]{
            Slice(MotionRoot+"Female Peek And Aim","RightPeek",16,34),
            Slice(MotionRoot+"Female Peek And Aim","LeftPeek",16,34,false,true)
        };

        [MenuItem("Field/Extract corner peeks")]
        public static void ExtractPeeks()
        {
            Peeks();
            AssetDatabase.SaveAssets();
        }

        static AnimationClip[] CloseClips() => new[]{
            Slice(MotionRoot+"Strangling","Restrain",208,249),
            Slice(MotionRoot+"Being Strangled","Restrained",208,249),
            Slice(Pack+"walking to dying","Collapse",33,66),
            Slice(Pack+"walking to dying","Ground",66,91,true),
            Slice(Pack+"walking to dying","Rise",66,33),
            Slice(MotionRoot+"Kick Up Soccerball","Nudge",9,36)
        };

        [MenuItem("Field/Extract takedown clips")]
        public static void ExtractClose()
        {
            CloseClips();
            AssetDatabase.SaveAssets();
        }

        static AnimationClip[] Motions() =>
            new[]{"rifle aiming idle","walking","rifle run","walking backwards","strafe","strafe (2)","firing rifle","walking to dying"}.Select(Clip).ToArray();

        // These wall-facing takes are turned 180 degrees relative to free locomotion.
        static void FaceForward(AnimationClip clip)
        {
            var bindings=AnimationUtility.GetCurveBindings(clip);
            var root="xyzw".Select(axis=>bindings.Single(b=>b.propertyName=="RootQ."+axis)).ToArray();
            var curves=root.Select(binding=>AnimationUtility.GetEditorCurve(clip,binding)).ToArray();
            for(int i=0;i<4;i++)
            {
                var curve=curves[(i+2)%4];
                if (i>=2)
                {
                    var keys=curve.keys;
                    for(int j=0;j<keys.Length;j++)
                    {
                        keys[j].value=-keys[j].value;
                        keys[j].inTangent=-keys[j].inTangent;
                        keys[j].outTangent=-keys[j].outTangent;
                    }
                    curve.keys=keys;
                }
                AnimationUtility.SetEditorCurve(clip,root[i],curve);
            }
        }

        [MenuItem("Field/Extract adventure and cover clips")]
        public static void ExtractAdventure()
        {
            if (!AssetDatabase.IsValidFolder(Clips+"Adventure"))
                AssetDatabase.CreateFolder(Clips.TrimEnd('/'),"Adventure");
            foreach(var path in System.IO.Directory.GetFiles(Adventure,"*.fbx"))
            {
                string name=System.IO.Path.GetFileNameWithoutExtension(path);
                bool loop=name.StartsWith("idle") || name=="walking" || name=="running" ||
                          name.Contains("sneak") || name=="falling idle";
                Extract(Adventure,name,Extracted,loop);
            }
            Extract(MotionRoot,"Cover Idle",Extracted,true);
            Extract(MotionRoot,"Gunplay",Extracted,false);
            AssetDatabase.SaveAssets();
        }

        static AnimationClip[] AdventureClips() =>
            new[]{"Cover Idle","Gunplay","idle","walking","running","left cover sneak","right cover sneak",
                "idle (4)","crouched sneaking left","crouched sneaking right"}
                .Select(name=>AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips+Extracted+name+".anim")).ToArray();

        [MenuItem("Field/Refresh in-place clips")]
        public static void RefreshMotion()
        {
            Motions();
            ExtractAdventure();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Field/Rebuild Scene 01")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder("Assets/Components/Systems/Data")) AssetDatabase.CreateFolder("Assets/Components/Systems","Data");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var session=new GameObject("FIELD    /    01").AddComponent<RangeSession>();
            session.balance=AssetDatabase.LoadAssetAtPath<Balance>(Folder+"Baseline.asset");
            if (!session.balance) session.balance=Asset(ScriptableObject.CreateInstance<Balance>(),"Baseline.asset");
            session.alertSound=AssetDatabase.LoadAssetAtPath<AudioClip>(
                System.IO.Directory.GetFiles("Assets/Components/Audio","*Alert*.mp3").Single().Replace('\\','/'));
            session.model=AssetDatabase.LoadAssetAtPath<GameObject>(Pack+"X Bot.fbx");
            if (!session.model.GetComponent<Animator>().isHuman) throw new System.Exception("Missing humanoid model");
            ExtractAdventure();
            session.clips=Motions().Concat(AdventureClips()).Concat(CloseClips()).Concat(Peeks()).ToArray();
            var mask=new AvatarMask();
            foreach(var part in new[]{AvatarMaskBodyPart.Root,AvatarMaskBodyPart.LeftLeg,AvatarMaskBodyPart.RightLeg,AvatarMaskBodyPart.LeftFootIK,AvatarMaskBodyPart.RightFootIK})
                mask.SetHumanoidBodyPartActive(part,false);
            session.upper=Asset(mask,"Upper.mask");
            const string enemies="Assets/Components/Prefabs/Enemy/";
            session.patrol=AssetDatabase.LoadAssetAtPath<GameObject>(enemies+"Patrol.prefab").GetComponent<GuardActor>();
            session.sentry=AssetDatabase.LoadAssetAtPath<GameObject>(enemies+"Sentry.prefab").GetComponent<GuardActor>();
            session.playerSuit=Paint("Operative","274D59");
            session.gun=AssetDatabase.LoadAssetAtPath<Material>(Fx+"GunMat.mat");
            session.trail=AssetDatabase.LoadAssetAtPath<Material>(Fx+"BulletTrailMat.mat");
            var view=new GameObject("Shoulder",typeof(AudioListener),typeof(Camera),typeof(Lens));
            session.view=view.GetComponent<Camera>();
            session.view.nearClipPlane=.04f;
            session.view.farClipPlane=155;
            view.tag="MainCamera";
            view.transform.SetPositionAndRotation(new(0,2,29),Quaternion.Euler(9,0,0));
            view.GetComponent<Lens>().finish=Asset(new Material(Shader.Find("Field/Lens")),"Finish.mat");
            var sun=new GameObject("Afternoon").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.65f;
            sun.transform.rotation=Quaternion.Euler(48,-32,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.68f,.72f,.8f);
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.68f,.76f,.81f);
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=34;
            RenderSettings.fogEndDistance=115;

            var sources=new List<NavMeshBuildSource>();
            var stations=new List<Station>();
            var floor=Paint("Paving","898B86");
            var wall=Paint("Concrete","C9C5B8");
            var low=Paint("Barrier","435466");
            var trim=Paint("Markings","F7B451");
            var supply=Paint("Supply","38D4B4");
            var sabotage=Paint("Power","E35136");
            var group=new GameObject("Civil works").transform;
            GameObject Box(string label,float x,float z,float width,float depth,float h,Material mat,float bottom=0,bool solid=true)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.name=label;
                obj.transform.SetParent(group);
                obj.transform.position=new(x,bottom+h*.5f,z);
                obj.transform.localScale=new(width,h,depth);
                obj.GetComponent<Renderer>().sharedMaterial=mat;
                obj.isStatic=true;
                if (!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
                else sources.Add(new NavMeshBuildSource { shape=NavMeshBuildSourceShape.Box,
                    transform=Matrix4x4.Translate(obj.transform.position),size=obj.transform.localScale,area=h>.75f ? 1 : 0 });
                return obj;
            }
            void Cover(float x,float z,float width,float depth,float h)
            {
                Box("Cover",x,z,width,depth,h,h<1.6f ? low : wall);
                Box("Edge",x,z,width+.025f,depth+.025f,.08f,trim,h-.12f,false);
            }
            void Prop(float x,float z,Use use)
            {
                var obj=Box(use.ToString(),x,z,1,1,.9f,use==Use.Supply ? supply : use==Use.Disable ? sabotage : trim);
                obj.isStatic=false;
                var station=obj.AddComponent<Station>();
                station.action=use;
                stations.Add(station);
            }
            Box("Slab",0,28,112,108,.5f,floor,-.5f);
            foreach(int side in new[]{-1,1})
            {
                Cover(55*side,28,1,108,4);
                Cover(0,28+53*side,110,1,4);
            }
            for(int i=0;i<5;i++)
            {
                int x=(i-2)*22;
                group=new GameObject("0"+(i+1)+"   "+RangeSession.Names[i]).transform;
                if(i<4) Cover(x+11,0,.6f,50,4);
                for(int z=-15;z<=20;z+=5) Box("Distance",x,z,16,.09f,.01f,trim,0,false);
                Prop(x-4,-17,Use.Supply);
                if (i==1) continue;
                Cover(x-2,-11,6,1,1.24f);
                Cover(x+5,-4,2,7,2.8f);
                Cover(x-6,2,2,8,2.8f);
                Cover(x,8,5,1,1.3f);
                if (i==0)
                    for(int j=-3;j<=3;j++) Cover(x+j*2.5f,15+Mathf.Abs(j)*1.5f,.75f,.5f,1.8f);
                if (i==3 || i==4)
                {
                    Prop(x+3,-14,Use.Rattle);
                    Prop(x+4,-11,Use.Disable);
                }
            }
            group=new GameObject("06    Yard").transform;
            Cover(0,26,110,1,5);
            Cover(0,39,7,1,1.25f);
            for(int i=-2;i<=2;i++)
            {
                float x=i*12;
                Cover(x+4,46,2,7,3);
                Cover(x-3,54,6,1.2f,1.25f);
                Cover(x,63,1,8,3.2f);
                Cover(x+4,68,7,1,1.25f);
                Cover(x-2,73,4,2,2);
                if (i!=0) Cover(x-2,38,5,2,2.4f);
            }
            Prop(-4,35,Use.Supply);
            Prop(5,36,Use.Rattle);
            Prop(-6,43,Use.Disable);
            Prop(14,56,Use.Supply);
            Prop(-20,67,Use.Supply);
            Prop(20,49,Use.Disable);
            session.stations=stations.ToArray();
            session.surface=Asset(UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),sources,
                new Bounds(new(0,2,28),new(118,15,114)),Vector3.zero,Quaternion.identity),"Ground.asset");
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)}
                .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Field bake complete");
        }
    }
}
