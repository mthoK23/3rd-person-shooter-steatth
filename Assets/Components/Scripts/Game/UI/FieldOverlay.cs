using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Field
{
    [RequireComponent(typeof(Camera))]
    public sealed class FieldOverlay : MonoBehaviour
    {
        static readonly Color[] bands={new(1,.28f,.15f),new(1,.8f,.15f),new(.22f,.85f,1)};
        static readonly Color meshColor=new(.1f,1,.8f,.38f);
        static readonly Vector3 lift=Vector3.up*.085f;
        Squad squad;
        Operator player;
        Material ink;
        NavMeshTriangulation mesh;
        public int Triangles => mesh.indices?.Length/3 ?? 0;

        public void Bind(Squad team,Operator controller)
        {
            squad=team;
            player=controller;
            mesh=NavMesh.CalculateTriangulation();
            ink=new Material(Shader.Find("Hidden/Internal-Colored")) {hideFlags=HideFlags.HideAndDontSave};
            ink.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
            ink.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            ink.SetInt("_Cull",(int)CullMode.Off);
            ink.SetInt("_ZWrite",0);
            ink.SetInt("_ZTest",(int)CompareFunction.LessEqual);
        }

        static void Line(Vector3 a,Vector3 b)
        {
            GL.Vertex(a);
            GL.Vertex(b);
        }

        static void Ring(Vector3 p,float radius)
        {
            var last=p+Vector3.forward*radius;
            for(int i=1;i<=16;i++)
            {
                var next=p+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*radius;
                Line(last,next);
                last=next;
            }
        }

        void Vision(Guard g,Vector3 origin)
        {
            for(int i=0;i<3;i++)
            {
                float half=squad.tuning.halfAngles[i];
                Vector3 forward=g.life.transform.forward*squad.tuning.ranges[i];
                var last=origin;
                GL.Color(bands[i]);
                for(int j=0;j<=24;j++)
                {
                    var next=origin+Quaternion.Euler(0,half*(j/12f-1),0)*forward;
                    Line(last,next);
                    last=next;
                }
                Line(last,origin);
            }
        }

        void OnPostRender()
        {
            if (!ink || !ink.SetPass(0)) return;
            GL.PushMatrix();
            GL.Begin(GL.LINES);
            GL.Color(meshColor);
            for(int i=0;i<mesh.indices.Length;i+=3)
            {
                var a=mesh.vertices[mesh.indices[i]]+lift;
                var b=mesh.vertices[mesh.indices[i+1]]+lift;
                var c=mesh.vertices[mesh.indices[i+2]]+lift;
                Line(a,b); Line(b,c); Line(c,a);
            }
            GL.Color(Color.white);
            Vector3 p=player.Position+lift;
            Ring(p,.35f);
            Line(p,p+squad.target.transform.forward*1.5f);
            if (player.InCover)
            {
                GL.Color(Color.cyan);
                Line(p+Vector3.up*.7f,p+Vector3.up*.7f+player.WallNormal);
            }

            foreach(var g in squad.guards)
            {
                if (!g.life.AwakeGuard) continue;
                Vector3 ground=g.Position+lift;
                Vision(g,ground);
                GL.Color(g.eye.Alert ? Color.red : Color.yellow);
                Ring(ground,.38f);
                if (g.Busy || g.eye.Visible)
                {
                    GL.Color(g.eye.Visible ? Color.red : new Color(1,.55f,.1f));
                    var memory=g.Memory+lift;
                    Ring(memory,.48f);
                    Line(g.Position+Vector3.up*(g.Height-.14f),memory+Vector3.up*.6f);
                }
                if (squad.field.Slot(g.id) is Vector3 slot)
                {
                    GL.Color(new Color(.94f,.43f,1));
                    Ring(slot+lift,.34f);
                    Line(ground,slot+lift);
                    GL.Color(Color.white);
                    Line(ground,g.SteeringTarget+lift);
                }
            }
            GL.End();
            GL.PopMatrix();
        }

        void OnDestroy()
        {
            if (ink) Destroy(ink);
        }
    }
}
