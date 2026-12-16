using UnityEngine;

namespace EduGallery
{
    /// <summary>A canvas that keeps a splash of paint wherever a paint ball hits it.</summary>
    public class PaintCanvas : MonoBehaviour
    {
        [SerializeField] private int maxSplats = 60;
        [SerializeField] private Vector2 splatSize = new Vector2(0.14f, 0.3f);

        private int splatCount;

        public void AddSplat(Vector3 point, Vector3 normal, Color color)
        {
            if (splatCount >= maxSplats) return;
            splatCount++;

            GameObject splat = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            splat.name = "PaintSplat";
            Destroy(splat.GetComponent<Collider>());
            float size = Random.Range(splatSize.x, splatSize.y);
            splat.transform.SetPositionAndRotation(point + normal * 0.004f, Quaternion.LookRotation(normal));
            splat.transform.localScale = new Vector3(size, size * Random.Range(0.7f, 1.3f), 0.012f);
            splat.transform.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self);
            splat.transform.SetParent(transform, true);
            splat.GetComponent<Renderer>().material.color = color;
        }
    }
}
