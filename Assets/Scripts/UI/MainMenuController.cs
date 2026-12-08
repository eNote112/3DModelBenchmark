
using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Model Selection")]
    [SerializeField] private TMP_InputField directoryInput;
    [SerializeField] private TMP_Dropdown modelDropdown;
    [SerializeField] private Button browseButton;
	
	[Header("Batch Settings")]
	[SerializeField] private Slider batchRepetitionsSlider;
	[SerializeField] private TMP_Text batchRepetitionsText;

    [Header("Benchmark Settings")]
    [SerializeField] private TMP_InputField objectCountInput;
    [SerializeField] private TMP_InputField testDurationInput;
    [SerializeField] private TMP_InputField warmUpInput;
    [SerializeField] private TMP_InputField randomSeedInput;
    [SerializeField] private TMP_InputField ramBudgetInput;

    [Header("Results")]
    [SerializeField] private TMP_InputField resultsInputField;
    [SerializeField] private Button copyButton;
    [SerializeField] private Button clearButton;

    [Header("Control Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button batchStartButton;
    [SerializeField] private Button exitButton;

    private string[] modelFiles = Array.Empty<string>();

    private void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        LoadSettings();
		
		batchRepetitionsSlider.minValue = 1;
		batchRepetitionsSlider.maxValue = 10;
		batchRepetitionsSlider.wholeNumbers = true;

		batchRepetitionsSlider.SetValueWithoutNotify(BenchmarkSettings.BatchRepetitions);

		batchRepetitionsSlider.onValueChanged.AddListener(UpdateBatchRepetitions);

		UpdateBatchRepetitions(batchRepetitionsSlider.value);
		
        browseButton.onClick.AddListener(RefreshModels);
        startButton.onClick.AddListener(StartBenchmark);
		batchStartButton.onClick.AddListener(StartBatchBenchmark);
        copyButton.onClick.AddListener(CopyResults);
        clearButton.onClick.AddListener(ClearResults);
        exitButton.onClick.AddListener(ExitApplication);

        directoryInput.onEndEdit.AddListener(
            _ => RefreshModels());

        RefreshModels();
        RefreshResults();
    }

    private void LoadSettings()
    {
        try
        {
            ModelDirectoryManager.CreateDefaultDirectory();
        }
        catch (Exception exception)
        {
            Debug.LogWarning(exception.Message);
        }

        if (string.IsNullOrEmpty(
            BenchmarkSettings.ModelsDirectory))
        {
            BenchmarkSettings.ModelsDirectory =
                ModelDirectoryManager.GetDefaultDirectory();
        }

        directoryInput.text =
            BenchmarkSettings.ModelsDirectory;

        objectCountInput.text =
            BenchmarkSettings.ObjectCount.ToString();

        testDurationInput.text =
            BenchmarkSettings.TestDuration.ToString();

        warmUpInput.text =
            BenchmarkSettings.WarmUpDuration.ToString();

        randomSeedInput.text =
            BenchmarkSettings.RandomSeed.ToString();

        ramBudgetInput.text =
            BenchmarkSettings.RAMBudgetMiB.ToString();
    }

	private void UpdateBatchRepetitions(float value)
	{
		int repetitions = Mathf.RoundToInt(value);

		BenchmarkSettings.BatchRepetitions =
			repetitions;

		batchRepetitionsText.text =
			$"×{repetitions}";
	}

    public void RefreshModels()
    {
        modelDropdown.ClearOptions();

        try
        {
            modelFiles =
                ModelDirectoryManager.GetModelFiles(
                    directoryInput.text);

            if (modelFiles.Length == 0)
            {
                modelDropdown.options.Add(
                    new TMP_Dropdown.OptionData(
                        "No OBJ files found"));

                modelDropdown.interactable = false;
                startButton.interactable = false;
		batchStartButton.interactable = false;
            }
            else
            {
                int selectedIndex = 0;

                for (int i = 0; i < modelFiles.Length; i++)
                {
                    modelDropdown.options.Add(
                        new TMP_Dropdown.OptionData(
                            Path.GetFileName(modelFiles[i])));

                    if (modelFiles[i] ==
                        BenchmarkSettings.ModelPath)
                    {
                        selectedIndex = i;
                    }
                }

                modelDropdown.SetValueWithoutNotify(
                    selectedIndex);

                modelDropdown.interactable = true;
                startButton.interactable = true;
		batchStartButton.interactable = true;
            }
        }
        catch (Exception exception)
        {
            modelFiles = Array.Empty<string>();

            modelDropdown.options.Add(
                new TMP_Dropdown.OptionData(
                    "Invalid directory"));

            modelDropdown.interactable = false;
            startButton.interactable = false;
	    batchStartButton.interactable = false;

            Debug.LogWarning(exception.Message);
        }

        modelDropdown.RefreshShownValue();
    }

    
public void StartBenchmark()
{
    if (!SaveBenchmarkSettings())
        return;

    string selectedModel =
        modelFiles[modelDropdown.value];

    if (!File.Exists(selectedModel))
    {
        ShowError("Selected model no longer exists.");
        RefreshModels();
        return;
    }

    BatchBenchmarkManager.Reset();

    BenchmarkSettings.ModelPath = selectedModel;

    SceneManager.LoadScene("Benchmark");
}


public void StartBatchBenchmark()
	{
		RefreshModels();

		if (!SaveBenchmarkSettings())
			return;

		BenchmarkSettings.BatchRepetitions =
			Mathf.RoundToInt(
				batchRepetitionsSlider.value);

		try
		{
			BatchBenchmarkManager.StartBatch(modelFiles);
		}
		catch (Exception exception)
		{
			BatchBenchmarkManager.Reset();

			ShowError(exception.Message);

			return;
		}

		if (!BatchBenchmarkManager.IsActive)
			return;

		SceneManager.LoadScene("Benchmark");
	}


private bool SaveBenchmarkSettings()
{
    if (modelFiles.Length == 0)
    {
        ShowError("No OBJ files found.");
        return false;
    }

    if (!int.TryParse(objectCountInput.text,
        out int objectCount) || objectCount < 1)
    {
        ShowError("Invalid object count.");
        return false;
    }

    if (!int.TryParse(testDurationInput.text,
        out int testDuration) || testDuration < 1)
    {
        ShowError("Invalid test duration.");
        return false;
    }

    if (!int.TryParse(warmUpInput.text,
        out int warmUp) || warmUp < 0)
    {
        ShowError("Invalid warm-up duration.");
        return false;
    }

    if (!int.TryParse(randomSeedInput.text,
        out int randomSeed))
    {
        ShowError("Invalid random seed.");
        return false;
    }

    if (!int.TryParse(ramBudgetInput.text,
        out int ramBudget) || ramBudget < 1)
    {
        ShowError("Invalid RAM budget.");
        return false;
    }

    BenchmarkSettings.ModelsDirectory =
        ModelDirectoryManager.NormalizeDirectory(
            directoryInput.text);

    BenchmarkSettings.ObjectCount = objectCount;
    BenchmarkSettings.TestDuration = testDuration;
    BenchmarkSettings.WarmUpDuration = warmUp;
    BenchmarkSettings.RandomSeed = randomSeed;
    BenchmarkSettings.RAMBudgetMiB = ramBudget;

    return true;
}


    private void RefreshResults()
    {
        resultsInputField.text =
            BenchmarkResults.GetResults();
    }

    public void CopyResults()
    {
        GUIUtility.systemCopyBuffer =
            BenchmarkResults.GetResults();
    }

    public void ClearResults()
	{
    		try
    		{
        		ResultsExporter.OpenResultsFolder();
    		}
    		catch (Exception exception)
    		{
        		ShowError(exception.Message);
    		}
	}

    private void ShowError(string message)
    {
        resultsInputField.text =
            BenchmarkResults.GetResults()
            + "\nERROR: " + message;

        Debug.LogWarning(message);
    }

    public void ExitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
