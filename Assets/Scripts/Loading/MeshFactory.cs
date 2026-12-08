
using UnityEngine;
using UnityEngine.Rendering;

public static class MeshFactory
{
    public static GameObject CreateInstance(
        GameObject sourceModel,
        Material material,
        Transform parent)
    {
        GameObject instance = Object.Instantiate(
            sourceModel, parent);

        MeshFilter[] filters =
            instance.GetComponentsInChildren<MeshFilter>(true);

        foreach (MeshFilter filter in filters)
        {
            if (filter.sharedMesh == null)
                continue;

            Mesh independentMesh =
                Object.Instantiate(filter.sharedMesh);

            independentMesh.name =
                filter.sharedMesh.name + "_Independent";

            filter.sharedMesh = independentMesh;
        }

        MeshRenderer[] renderers =
            instance.GetComponentsInChildren<MeshRenderer>(true);

        foreach (MeshRenderer renderer in renderers)
        {
            Material[] materials =
                new Material[renderer.sharedMaterials.Length];

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = material;
            }

            renderer.sharedMaterials = materials;

            renderer.shadowCastingMode =
                ShadowCastingMode.Off;

            renderer.receiveShadows = false;
        }

        return instance;
    }
}
