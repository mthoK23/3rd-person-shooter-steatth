using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

namespace Field
{
    public sealed class Rig : MonoBehaviour
    {
        PlayableGraph graph;
        MotionLayers motion;
        ActionLayer actions;
        public float Peek => motion.Peek;
        public bool WeaponVisible => barrel && barrel.gameObject.activeSelf;
        public bool Transitioning => motion.Transitioning;
        AnimationLayerMixerPlayable layers;
        AnimationClipPlayable death;
        Animator animator;
        Transform hips, spine, hand, barrel;
        Transform support, leftArm, leftElbow, rightArm, rightElbow;
        float gripWeight, planted, corner;
        bool nudging;
        bool unarmed;
        Transform[] thighs, shins, feet;
        float crouch, prone, pitch, load, hit, fire, dying, tuck, lean;
        bool dead;

        public void Bind(GameObject model,AnimationClip[] clips,AvatarMask mask,Material suit,Material gun)
        {
            animator=Instantiate(model,transform,false).GetComponent<Animator>();
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var materials=skin.sharedMaterials;
                for(int i=0;i<materials.Length;i++) materials[i]=suit;
                skin.sharedMaterials=materials;
                skin.updateWhenOffscreen=true;
            }
            var receiver=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(receiver.GetComponent<Collider>());
            receiver.layer=2;
            receiver.GetComponent<Renderer>().sharedMaterial=gun;
            barrel=receiver.transform;
            barrel.SetParent(animator.GetBoneTransform(HumanBodyBones.RightHand),true);
            var grip=Instantiate(receiver,barrel).transform;
            grip.localPosition=new(0,-.75f,-.31f);
            grip.localScale=new(.8f,1.1f,.21f);
            Bind(animator,barrel,clips,mask);
        }

        public void Bind(Animator body,Transform weapon,AnimationClip[] clips,AvatarMask mask)
        {
            animator=body;
            barrel=weapon;
            hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            spine=animator.GetBoneTransform(HumanBodyBones.Spine);
            hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
            support=animator.GetBoneTransform(HumanBodyBones.LeftHand);
            leftArm=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftElbow=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightArm=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightElbow=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            thighs=new[]{animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg),animator.GetBoneTransform(HumanBodyBones.RightUpperLeg)};
            shins=new[]{animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),animator.GetBoneTransform(HumanBodyBones.RightLowerLeg)};
            feet=new[]{animator.GetBoneTransform(HumanBodyBones.LeftFoot),animator.GetBoneTransform(HumanBodyBones.RightFoot)};
            graph=PlayableGraph.Create("Field rig");
            layers=AnimationLayerMixerPlayable.Create(graph,4);
            actions=new ActionLayer(graph,layers,clips);
            motion=new MotionLayers(graph,layers,clips,mask);
            death=AnimationClipPlayable.Create(graph,clips[7]);
            layers.ConnectInput(3,death,0,0);
            AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(layers);
            graph.Play();
        }

        public void Pose(Vector3 velocity,int stance,float aim,bool firing,Magazine gun,Vital health,
            bool holstered=false,bool cover=false,bool aiming=false,float edge=0,bool focused=false)
        {
            float dt=Time.deltaTime, blend=1-Mathf.Exp(-21*dt);
            var local=transform.InverseTransformDirection(velocity);
            nudging=health.State==Condition.RevivingAlly;
            unarmed=holstered;
            corner=edge;
            motion.Move(local,stance,dt,holstered && !cover);
            motion.Nudge(health,dt);
            actions.Sample(health,dt);
            motion.Weapon(holstered,cover,aiming,firing,local.z>3.25f,dt,edge,focused);
            bool visible=motion.WeaponVisible && !actions.Active && !dead;
            if (WeaponVisible!=visible) barrel.gameObject.SetActive(visible);
            if (!health.Alive && !dead)
            {
                dead=true;
                death.SetTime(0);
                death.SetDone(false);
                barrel.gameObject.SetActive(false);
            }
            dying=Mathf.MoveTowards(dying,dead ? 1 : 0,dt*7);
            layers.SetInputWeight(3,dying);
            fire=Mathf.Lerp(fire,firing ? 1 : 0,blend);
            bool steady=!holstered && !gun.Loading && (!cover || aiming || firing) && (aiming || firing || local.z<=3.25f);
            gripWeight=Mathf.Lerp(gripWeight,steady ? Mathf.Lerp(1,.76f,Mathf.Abs(edge)) : 0,1-Mathf.Exp(-14*dt));
            pitch=Mathf.Lerp(pitch,aim,blend);
            crouch=motion.CrouchWeight;
            float planar=local.x*local.x+local.z*local.z;
            planted=Mathf.Lerp(planted,stance!=2 && !holstered ? 1-Mathf.Clamp01(planar/.64f) : 0,blend);
            tuck=Mathf.Lerp(tuck,cover && !aiming && !firing ? 1 : 0,blend);
            lean=Mathf.Lerp(lean,Mathf.Clamp(local.x*1.4f,-6,6),1-Mathf.Exp(-10*dt));
            prone=Mathf.Lerp(prone,stance==2 ? 1 : 0,blend);
            load=Mathf.Lerp(load,gun.Loading ? 1 : 0,blend);
            hit=Mathf.Clamp01(1-(Time.time-health.HitAt)*5);
            barrel.localScale=new Vector3(.075f,.1f,gun.spec.quietShots>0 ? .29f : .68f)/hand.lossyScale.x;
        }

        void LateUpdate()
        {
            if (dead || !animator || actions.Active) return;
            var axis=transform.right;
            if (unarmed && prone<.01f)
            {
                SettleFeet();
                return;
            }
            if (!nudging && (crouch>.005f || planted>.005f)) FitStance();
            hips.position+=transform.right*(corner*.13f);
            hips.position-=Vector3.up*(prone*.72f);
            hips.Rotate(axis,prone*83,Space.World);
            spine.Rotate(axis,pitch*.72f+crouch*(12-9*tuck)-22*prone+load*16-hit*9-fire*3,Space.World);
            spine.Rotate(transform.forward,-lean-corner*12,Space.World);
            Quaternion facing=transform.rotation*Quaternion.Euler(pitch+load*28-fire*5+tuck*64,0,0);
            if (gripWeight>.005f)
            {
                var shoulder=transform.position+transform.right*(corner*.42f)+Vector3.up*(1.37f-.4f*crouch-.95f*prone);
                var grip=shoulder+facing*new Vector3(.14f*Mathf.Lerp(1,-1,Mathf.Max(0,-corner)),-.045f,.34f-fire*.045f);
                FitLimb(rightArm,rightElbow,hand,grip,transform.right*.6f-Vector3.up,gripWeight);
                float reach=barrel.lossyScale.z>.4f ? .17f : .055f;
                FitLimb(leftArm,leftElbow,support,hand.position+facing*new Vector3(-.05f,.01f,reach),
                    -transform.right*.45f-Vector3.up,gripWeight);
            }
            barrel.SetPositionAndRotation(hand.position+facing*new Vector3(0,.055f,barrel.lossyScale.z*.3f),facing);
        }

        void SettleFeet()
        {
            float floor=Mathf.Min(feet[0].position.y,feet[1].position.y)-transform.position.y;
            hips.position+=Vector3.up*Mathf.Clamp(.1f-floor,-.065f,.065f);
        }

        void FitStance()
        {
            Vector3 left=feet[0].position, right=feet[1].position;
            float height=hips.position.y-transform.position.y;
            float weight=Mathf.Max(crouch,planted);
            float targetHeight=Mathf.Lerp(Mathf.Lerp(height,.94f,planted),.63f,crouch);
            hips.position+=Vector3.up*(targetHeight-height);
            // Keep the armed stance square to the controller through a change of pose.
            var lateral=Vector3.ProjectOnPlane(thighs[1].position-thighs[0].position,Vector3.up);
            float twist=Vector3.SignedAngle(lateral,transform.right,Vector3.up);
            hips.Rotate(Vector3.up,Mathf.Clamp(twist,-65,65)*weight*.8f,Space.World);
            for(int i=0;i<2;i++)
            {
                Vector3 target=transform.InverseTransformPoint(i==0 ? left : right);
                float sign=i==0 ? -1 : 1;
                target.x=sign*Mathf.Clamp(target.x*sign,.135f,.32f);
                target.y=Mathf.Clamp(target.y,.09f,.21f);
                target.z=Mathf.Clamp(target.z,-.39f,.39f);
                var rest=new Vector3(sign*Mathf.Lerp(.17f,.22f,crouch),.105f,-sign*.11f);
                target=Vector3.Lerp(target,rest,planted);
                FitLimb(thighs[i],shins[i],feet[i],transform.TransformPoint(target),
                    transform.forward+transform.right*(sign*.24f),weight);
            }
        }

        static void FitLimb(Transform start,Transform joint,Transform end,Vector3 target,Vector3 pole,float weight)
        {
            var rotation=end.rotation;
            float a=Vector3.Distance(start.position,joint.position);
            float b=Vector3.Distance(joint.position,end.position);
            Vector3 reach=target-start.position;
            float d=Mathf.Clamp(reach.magnitude,.05f,a+b-.001f);
            float along=(a*a-b*b+d*d)/(2*d);
            var side=Vector3.ProjectOnPlane(pole,reach).normalized;
            var bend=reach.normalized*along+side*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var turn=Quaternion.FromToRotation(joint.position-start.position,bend);
            start.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*start.rotation;
            turn=Quaternion.FromToRotation(end.position-joint.position,target-joint.position);
            joint.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*joint.rotation;
            end.rotation=rotation;
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
