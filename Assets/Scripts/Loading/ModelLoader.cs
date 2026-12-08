
using System.IO;
using UnityEngine;
using Dummiesman;

public static class ModelLoader
{
    public static GameObject LoadModel(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "OBJ file not found.", filePath);
        }

        GameObject model;

        using (FileStream stream = File.OpenRead(filePath))
        {
            model = new OBJLoader().Load(stream);
        }

        model.name = "SourceModel";

        model.transform.position = Vector3.zero;
        model.transform.rotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        model.SetActive(false);

        return model;
    }
}
