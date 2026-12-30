using UnityEngine;
using UnityEngine.AI;

namespace Field
{
    [DisallowMultipleComponent, RequireComponent(typeof(Vital),typeof(Rig),typeof(NavMeshAgent))]
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class GuardActor : MonoBehaviour
    {
        public Animator body;
        public Transform weapon;
        public bool holdPost;
        [Tooltip("Local patrol destination for guards placed in the scene.")]
        public Vector3 patrolOffset=new(0,0,6);

        public Rig Join(RangeSession session,Vector3 destination)
        {
            var team=session.Team;
            int index=team.guards.Count;
            var agent=GetComponent<NavMeshAgent>();
            agent.avoidancePriority=Mathf.Min(99,35+index);
            agent.enabled=true;
            var rig=GetComponent<Rig>();
            rig.Bind(body,weapon,session.clips,session.upper);
            var post=holdPost ? transform.position : destination;
            team.guards.Add(new Guard(team,GetComponent<Vital>(),post,index));
            return rig;
        }
    }
}
