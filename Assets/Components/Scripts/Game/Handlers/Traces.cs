using UnityEngine;

namespace Field
{
    public sealed class Traces
    {
        readonly LineRenderer[] pool=new LineRenderer[32];
        readonly float[] expiry=new float[32];
        int index;
        public Traces(Transform root,Material material)
        {
            for(int i=0;i<pool.Length;i++)
            {
                var line=new GameObject("Tracer").AddComponent<LineRenderer>();
                line.transform.SetParent(root);
                line.sharedMaterial=material;
                line.positionCount=2;
                line.enabled=false;
                pool[i]=line;
            }
        }
        public void Show(Vector3 start,Vector3 end,bool friendly)
        {
            index=(index+1)%pool.Length;
            LineRenderer line=pool[index];
            line.SetPosition(0,start);
            line.SetPosition(1,end);
            line.startWidth=friendly ? .025f : .04f;
            line.endWidth=.007f;
            expiry[index]=Time.time+.065f;
            line.enabled=true;
        }
        public void Tick()
        {
            for(int i=0;i<pool.Length;i++)
                if (pool[i].enabled && Time.time>=expiry[i]) pool[i].enabled=false;
        }
    }
}
