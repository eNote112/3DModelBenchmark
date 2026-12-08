
using System;
using System.IO;
using System.Linq;
using UnityEngine;

public static class ModelDirectoryManager
{
    public static string GetDefaultDirectory()
    {
        string rootDirectory =
            Path.GetDirectoryName(Application.dataPath);

        return Path.Combine(rootDirectory, "Models");
    }

    public static string NormalizeDirectory(string path)
    {
        string rootDirectory =
            Path.GetDirectoryName(Application.dataPath);

        if (!Path.IsPathRooted(path))
        {
            path = Path.Combine(rootDirectory, path);
        }

        return Path.GetFullPath(path);
    }

    public static void CreateDefaultDirectory()
    {
        Directory.CreateDirectory(GetDefaultDirectory());
    }

    public static string[] GetModelFiles(string directory)
    {
        directory = NormalizeDirectory(directory);

        if (!Directory.Exists(directory))
        {
            return Array.Empty<string>();
        }

        return Directory.GetFiles(directory)
            .Where(file => string.Equals(
                Path.GetExtension(file),
                ".obj",
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(file => file,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
