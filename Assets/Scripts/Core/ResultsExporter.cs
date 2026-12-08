
using System;
using System.IO;
using System.Text;
using System.Globalization;
using UnityEngine;

public static class ResultsExporter
{
    public static string GetResultsDirectory()
    {
        string rootDirectory =
            Path.GetDirectoryName(Application.dataPath);

        return Path.Combine(rootDirectory, "Results");
    }

    public static string SaveResult(
        string modelPath,
        string report,
        DateTime experimentStart)
    {
        string directory = BatchBenchmarkManager.GetCurrentResultsDirectory();

        Directory.CreateDirectory(directory);

        string modelName =
            Path.GetFileNameWithoutExtension(modelPath);

        if (string.IsNullOrWhiteSpace(modelName))
        {
            modelName = "UnknownModel";
        }

        foreach (char character in
            Path.GetInvalidFileNameChars())
        {
            modelName = modelName.Replace(character, '_');
        }

        string timestamp = experimentStart.ToString(
            "yyyy-MM-dd_HH-mm-ss",
            CultureInfo.InvariantCulture);

        string baseName = modelName + "_" + timestamp;

        string filePath = Path.Combine(
            directory, baseName + ".log");

        int index = 1;

        while (File.Exists(filePath))
        {
            filePath = Path.Combine(
                directory,
                baseName + "_" + index + ".log");

            index++;
        }

        File.WriteAllText(
            filePath,
            report,
            new UTF8Encoding(false));

        return filePath;
    }

    public static void OpenResultsFolder()
    {
        string directory = GetResultsDirectory();

        Directory.CreateDirectory(directory);

        Application.OpenURL(
            new Uri(directory + Path.DirectorySeparatorChar)
                .AbsoluteUri);
    }
}