using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class InteractionHighlight : MonoBehaviour
{
    private readonly List<Renderer> outlines = new();
    private Material auraMaterial;

    private void Awake()
    {
        Shader shader = Resources.Load<Shader>("InteractionAura");

        if (shader == null)
        {
            Debug.LogError("Не найден шейдер InteractionAura.", this);
            return;
        }

        auraMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };

        // Expanded copies draw outside the silhouette; original materials stay intact.
        foreach (MeshFilter source in GetComponentsInChildren<MeshFilter>(true))
        {
            if (source.sharedMesh == null || source.GetComponent<MeshRenderer>() == null)
                continue;

            GameObject halo = new GameObject("Interaction Aura");
            halo.layer = source.gameObject.layer;
            halo.transform.SetParent(source.transform, false);
            halo.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            MeshRenderer renderer = halo.AddComponent<MeshRenderer>();
            Material[] materials = new Material[source.sharedMesh.subMeshCount];

            for (int i = 0; i < materials.Length; i++)
                materials[i] = auraMaterial;

            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetVector("_MeshCenter", source.sharedMesh.bounds.center);
            renderer.SetPropertyBlock(properties);
            renderer.enabled = false;
            outlines.Add(renderer);
        }
    }

    public void SetHighlighted(bool value)
    {
        foreach (Renderer outline in outlines)
        {
            if (outline != null)
                outline.enabled = value;
        }
    }

    private void OnDisable()
    {
        SetHighlighted(false);
    }

    private void OnDestroy()
    {
        if (auraMaterial != null)
            Destroy(auraMaterial);
    }
}
