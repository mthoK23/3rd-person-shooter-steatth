using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

namespace Field
{
    public sealed class Rig : MonoBehaviour
    {
        PlayableGraph graph;
        MotionLayers motion;
        public bool WeaponVisible => barrel && barrel.gameObject.activeSelf;
        public bool Transitioning => motion.Transitioning;
        AnimationLayerMixerPlayable layers;
        AnimationClipPlayable death;
        Animator animator;
        Transform hips, spine, hand, barrel;
        Transform[] thighs, shins;
        float crouch, prone, pitch, load, hit, fire, dying;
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
            hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            spine=animator.GetBoneTransform(HumanBodyBones.Spine);
            hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
            thighs=new[]{animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg),animator.GetBoneTransform(HumanBodyBones.RightUpperLeg)};
            shins=new[]{animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),animator.GetBoneTransform(HumanBodyBones.RightLowerLeg)};
            var receiver=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(receiver.GetComponent<Collider>());
            receiver.layer=2;
            receiver.GetComponent<Renderer>().sharedMaterial=gun;
            barrel=receiver.transform;
            barrel.SetParent(hand,true);
            var grip=Instantiate(receiver,barrel).transform;
            grip.localPosition=new(0,-.75f,-.31f);
            grip.localScale=new(.8f,1.1f,.21f);
            graph=PlayableGraph.Create("Field rig");
            layers=AnimationLayerMixerPlayable.Create(graph,3);
            motion=new MotionLayers(graph,layers,clips,mask);
            death=AnimationClipPlayable.Create(graph,clips[7]);
            layers.ConnectInput(2,death,0,0);
            AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(layers);
            graph.Play();
        }

        public void Pose(Vector3 velocity,int stance,float aim,bool firing,Magazine gun,Vital health,
            bool holstered=false,bool cover=false,bool aiming=false)
        {
            float dt=Time.deltaTime, blend=1-Mathf.Exp(-21*dt);
            var local=transform.InverseTransformDirection(velocity);
            motion.Move(local,stance,blend);
            motion.Weapon(holstered,cover,aiming,firing,local.z>3.25f,dt,blend);
            if (!dead && WeaponVisible!=motion.WeaponVisible) barrel.gameObject.SetActive(motion.WeaponVisible);
            if (!health.Alive && !dead)
            {
                dead=true;
                death.SetTime(0);
                death.SetDone(false);
                barrel.gameObject.SetActive(false);
            }
            dying=Mathf.MoveTowards(dying,dead ? 1 : 0,dt*7);
            layers.SetInputWeight(2,dying);
            fire=Mathf.Lerp(fire,firing ? 1 : 0,blend);
            pitch=Mathf.Lerp(pitch,aim,blend);
            crouch=Mathf.Lerp(crouch,Mathf.Max(0,(stance==1 ? 1 : 0)-motion.LowWeight),blend);
            prone=Mathf.Lerp(prone,stance==2 ? 1 : 0,blend);
            load=Mathf.Lerp(load,gun.Loading ? 1 : 0,blend);
            hit=Mathf.Clamp01(1-(Time.time-health.HitAt)*5);
            barrel.localScale=new Vector3(.075f,.1f,gun.spec.quietShots>0 ? .29f : .68f)/hand.lossyScale.x;
        }

        void LateUpdate()
        {
            if (dead || !animator) return;
            var axis=transform.right;
            hips.position-=Vector3.up*(crouch*.44f+prone*.72f);
            hips.Rotate(axis,prone*83,Space.World);
            for(int i=0;i<2;i++)
            {
                thighs[i].Rotate(axis,-61*crouch,Space.World);
                shins[i].Rotate(axis,112*crouch,Space.World);
            }
            spine.Rotate(axis,pitch*.78f+13*crouch-22*prone+load*19-hit*12-fire*3,Space.World);
            Quaternion facing=transform.rotation*Quaternion.Euler(pitch+load*28-fire*5,0,0);
            barrel.SetPositionAndRotation(hand.position+facing*new Vector3(0,.055f,barrel.lossyScale.z*.3f),facing);
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
