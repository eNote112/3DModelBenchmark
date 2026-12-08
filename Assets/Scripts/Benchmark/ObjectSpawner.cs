
using System;
using UnityEngine;

public static class ObjectSpawner
{
    public static Bounds GetModelBounds(GameObject model)
    {
        MeshFilter[] filters =
            model.GetComponentsInChildren<MeshFilter>(true);

        Bounds bounds = new Bounds();
        bool initialized = false;

        foreach (MeshFilter filter in filters)
        {
            if (filter.sharedMesh == null)
                continue;

            Bounds localBounds = filter.sharedMesh.bounds;

            Vector3 center = localBounds.center;
            Vector3 extents = localBounds.extents;

            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = center + Vector3.Scale(
                    extents, new Vector3(x, y, z));

                Vector3 point = filter.transform.TransformPoint(
                    corner);

                if (!initialized)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }

        if (!initialized)
        {
            throw new InvalidOperationException(
                "Model contains no valid meshes.");
        }

        return bounds;
    }

    public static float GetSpacing(Bounds bounds)
    {
        return Mathf.Max(
            bounds.size.magnitude * 1.25f, 0.001f);
    }

    public static GameObject SpawnObject(
        GameObject sourceModel,
        Material material,
        Transform container,
        Bounds modelBounds,
        int index,
        int totalCount,
        System.Random random)
    {
        int columns = Mathf.CeilToInt(
            Mathf.Sqrt(totalCount));

        int rows = Mathf.CeilToInt(
            (float)totalCount / columns);

        float spacing = GetSpacing(modelBounds);

        int column = index % columns;
        int row = index / columns;

        float x = (column - (columns - 1) / 2f)
            * spacing;

        float y = ((rows - 1) / 2f - row)
            * spacing;

        GameObject pivot =
            new GameObject($"Object_{index + 1:D4}");

        pivot.transform.SetParent(container, false);
        pivot.transform.localPosition =
            new Vector3(x, y, 0f);

        GameObject instance = MeshFactory.CreateInstance(
            sourceModel, material, pivot.transform);

        instance.transform.localPosition =
            -modelBounds.center;

        instance.SetActive(true);

        float axisZ = (float)random.NextDouble() * 2f - 1f;
        float angle = (float)random.NextDouble()
            * Mathf.PI * 2f;

        float radius = Mathf.Sqrt(
            Mathf.Max(0f, 1f - axisZ * axisZ));

        Vector3 axis = new Vector3(
            radius * Mathf.Cos(angle),
            radius * Mathf.Sin(angle),
            axisZ);

        float speed = Mathf.Lerp(
            BenchmarkSettings.MinRotationSpeed,
            BenchmarkSettings.MaxRotationSpeed,
            (float)random.NextDouble());

        pivot.transform.rotation = Quaternion.AngleAxis(
            (float)random.NextDouble() * 360f, axis);

        ObjectRotation rotation =
            pivot.AddComponent<ObjectRotation>();

        rotation.Initialize(axis, speed);

        return pivot;
    }

    public static void ConfigureCamera(
        Camera camera,
        Bounds bounds,
        int objectCount)
    {
        int columns = Mathf.CeilToInt(
            Mathf.Sqrt(objectCount));

        int rows = Mathf.CeilToInt(
            (float)objectCount / columns);

        float spacing = GetSpacing(bounds);

        float totalWidth = columns * spacing;
        float totalHeight = rows * spacing;

        camera.orthographic = true;

        camera.orthographicSize = Mathf.Max(
            totalHeight / 2f,
            totalWidth / (2f * camera.aspect))
            * 1.1f;

        float distance = Mathf.Max(
            spacing * 2f, 1f);

        camera.transform.position =
            new Vector3(0f, 0f, -distance);

        camera.transform.rotation =
            Quaternion.identity;

        camera.nearClipPlane =
            Mathf.Max(distance * 0.001f, 0.001f);

        camera.farClipPlane =
            distance + spacing * 2f;
    }
}