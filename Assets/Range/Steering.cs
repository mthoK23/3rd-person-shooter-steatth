using UnityEngine;

namespace Field
{
    public sealed class Steering
    {
        Vector3 velocity;
        float yaw, turnSpeed;
        public Vector3 WallNormal { get; private set; }
        public int Edge { get; private set; }
        public bool InCover => WallNormal.sqrMagnitude>.5f;

        public Steering(float initialYaw) => yaw=initialYaw;

        public void Probe(Vector3 position,Vector3 forward,Vector3 wish,bool allowed)
        {
            Vector3 direction=InCover ? -WallNormal : forward;
            float reach=InCover ? 1.26f : 1.05f;
            WallNormal=default;
            Edge=0;
            if (!allowed || Vector3.Dot(direction,forward)<.1f) return;
            if (!Physics.Raycast(position+Vector3.up*.82f,direction,out var hit,reach,1) ||
                Mathf.Abs(hit.normal.y)>.2f || hit.collider.TryGetComponent<Station>(out _)) return;
            if (Vector3.Dot(hit.normal,wish)>.45f || Vector3.Dot(hit.normal,forward)>-.14f) return;
            WallNormal=Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
            var origin=position+Vector3.up*1.41f;
            if (!Physics.Raycast(origin,-WallNormal,reach,1)) return;
            var lateral=Vector3.Cross(Vector3.up,-WallNormal)*.48f;
            bool left=Physics.Raycast(origin-lateral,-WallNormal,reach+.25f,1);
            bool right=Physics.Raycast(origin+lateral,-WallNormal,reach+.25f,1);
            if (left!=right) Edge=left ? 1 : -1;
        }

        public void Reset(float angle)
        {
            yaw=angle;
            velocity=WallNormal=default;
            turnSpeed=0;
            Edge=0;
        }

        public Vector3 Travel(Vector3 wish,float speed,float dt)
        {
            if (InCover) wish=Vector3.ProjectOnPlane(wish,WallNormal)+WallNormal*Mathf.Min(0,Vector3.Dot(wish,WallNormal))*.38f;
            float response=wish.sqrMagnitude>.001f ? 17 : 26;
            velocity=Vector3.Lerp(velocity,wish*speed,1-Mathf.Exp(-response*dt));
            if (velocity.sqrMagnitude<.0004f) velocity=default;
            return velocity;
        }

        public Quaternion Face(Vector3 direction,float dt,bool aiming)
        {
            if (direction.sqrMagnitude<.001f)
            {
                turnSpeed=0;
                return Quaternion.Euler(0,yaw,0);
            }
            float target=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
            float delta=Mathf.DeltaAngle(yaw,target);
            // Keep the turn direction stable through the wrap at 180 degrees.
            if (Mathf.Abs(delta)>169 && Mathf.Abs(turnSpeed)>40)
                delta=Mathf.Sign(turnSpeed)*Mathf.Abs(delta);
            float next=Mathf.SmoothDamp(yaw,yaw+delta,ref turnSpeed,aiming ? .083f : .13f,
                aiming ? 1600 : 1150,dt);
            yaw=Mathf.Repeat(next,360);
            return Quaternion.Euler(0,yaw,0);
        }
    }
}
