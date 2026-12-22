using System.Collections.Generic;
using UnityEngine;

namespace EduGallery
{
    /// <summary>A canvas that keeps a splash of paint wherever a paint ball hits it.</summary>
    public class PaintCanvas : MonoBehaviour
    {
        [SerializeField] private int maxSplats = 60;
        [SerializeField] private Vector2 splatSize = new Vector2(0.14f, 0.3f);

        private int splatCount;
        private Mesh splatMesh;
        private Material baseMaterial;
        // One material per colour: all the splats of a colour share it (no new material for every splat).
        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        public void AddSplat(Vector3 point, Vector3 normal, Color color)
        {
            if (splatCount >= maxSplats) return;
            splatCount++;

            var splat = new GameObject("PaintSplat");
            if (splatMesh == null) TakeSphere();
            splat.AddComponent<MeshFilter>().sharedMesh = splatMesh;
            var meshRenderer = splat.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.sharedMaterial = MaterialFor(color);

            float size = Random.Range(splatSize.x, splatSize.y);
            splat.transform.SetPositionAndRotation(point + normal * 0.004f, Quaternion.LookRotation(normal));
            splat.transform.localScale = new Vector3(size, size * Random.Range(0.7f, 1.3f), 0.012f);
            splat.transform.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self);
            splat.transform.SetParent(transform, true);
        }

        // The mesh and the material of Unity's sphere, taken once.
        private void TakeSphere()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            splatMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            baseMaterial = sphere.GetComponent<Renderer>().sharedMaterial;
            Destroy(sphere);
        }

        private Material MaterialFor(Color color)
        {
            if (!materials.TryGetValue(color, out Material material))
            {
                material = new Material(baseMaterial) { color = color };
                materials[color] = material;
            }
            return material;
        }

        private void OnDestroy()
        {
            foreach (Material material in materials.Values) Destroy(material);
        }
    }
}
