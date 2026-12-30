using UnityEngine;

namespace Field
{
    [RequireComponent(typeof(Camera))]
    public sealed class Lens : MonoBehaviour
    {
        public Material finish;
        public bool blur;
        [System.NonSerialized] public float alert;
        Vector3 last;
        void OnEnable() => last=transform.forward;
        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            var delta=transform.InverseTransformDirection(last-transform.forward);
            finish.SetFloat("_Alert",alert);
            finish.SetVector("_Sweep",blur ? Vector3.ClampMagnitude(delta*.22f,.012f) : Vector3.zero);
            last=transform.forward;
            Graphics.Blit(source,destination,finish);
        }
    }
}
