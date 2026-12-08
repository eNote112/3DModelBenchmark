# 3D Model Benchmark

**An open-source Unity-based benchmarking tool for evaluating the computational performance and memory efficiency of 3D models.**

## Overview

3D Model Benchmark is a research-oriented application designed to evaluate the computational performance of three-dimensional models in a controlled and reproducible rendering environment.

The application was developed as part of scientific research investigating the relationship between geometric complexity, mesh simplification, loading performance, rendering performance, and memory consumption.

Unlike conventional graphics benchmarks that primarily evaluate hardware performance using predefined scenes, 3D Model Benchmark allows users to import and evaluate their own 3D models without modifying the Unity project or requiring programming knowledge.

The application enables comparative analysis of different mesh simplification algorithms, geometric complexity levels, and hardware configurations.

## Key Features

- Runtime import of external OBJ models.
- No need to import models into the Unity project before building the application.
- Configurable number of model instances.
- Independent mesh allocation for each model instance.
- Continuous object rotation around individual central points.
- Reproducible rotation behaviour using a configurable random seed.
- Measurement of model loading and object creation times.
- Measurement of rendering performance.
- Monitoring of process memory and Unity memory allocation.
- Configurable memory budget with automatic benchmark termination.
- Configurable warm-up and measurement durations.
- Automated batch testing of multiple models.
- Automatic repetition of complete benchmark sequences from 1 to 10 times.
- Resource cleanup and memory stabilization between experiments.
- Automatic generation of individual benchmark log files.
- Hierarchical organization of batch testing results.

## Benchmark Methodology

The benchmarking process is divided into several stages.

### 1. Memory Stabilization

Before importing a model, the application performs resource cleanup and waits for memory usage to stabilize.

Baseline memory measurements are recorded before model loading. These measurements provide a reference for evaluating additional memory consumption associated with the tested model.

### 2. Model Import

The selected OBJ file is imported at runtime.

The application records the time required to parse the file and construct the corresponding Unity geometry.

### 3. Object Creation

The application creates the requested number of model instances.

Each instance uses an independent mesh rather than sharing a single mesh resource. This approach allows the benchmark to evaluate the memory and computational requirements of multiple independent geometric objects.

### 4. Warm-up

Before performance measurements begin, the application performs a configurable warm-up period.

During this stage, the models are rendered and rotated, allowing initial rendering operations and resource initialization to take place.

Performance measurements collected during the warm-up period are excluded from the final rendering statistics.

### 5. Performance Measurement

During the measurement stage, all model instances continuously rotate around their individual central points.

The application records rendering performance and memory consumption over the specified measurement period.

### 6. Resource Cleanup

After the experiment is completed, the application releases model-related resources, destroys generated objects and meshes, unloads unused assets, and performs garbage collection.

In batch mode, the application automatically proceeds to the next model.

## Benchmark Metrics

### Model Information

| Metric | Description |
|---|---|
| Model name | Name of the imported OBJ file |
| File size | Size of the source model file |
| Triangles per object | Number of triangles in an individual model |
| Object count | Number of instantiated model copies |

### Loading Performance

| Metric | Description |
|---|---|
| OBJ import time | Time required to import the external OBJ file |
| Object creation time | Time required to create the requested model instances |
| Total loading time | Combined model import and object creation time |

Loading times are reported in milliseconds (ms).

### Rendering Performance

| Metric | Description |
|---|---|
| Average FPS | Average frame rate during the measurement period |
| Minimum FPS | Minimum recorded frame rate |
| Maximum FPS | Maximum recorded frame rate |
| Average frame time | Average time required to process a frame |

Frame time is reported in milliseconds (ms).

### Memory Usage

The application monitors both operating system process memory and memory managed by Unity.

Recorded memory measurements include:

- Baseline RAM
- Loaded RAM
- Average RAM
- Peak RAM
- Delta RAM
- Peak loading RAM
- Peak private memory
- Unity allocated memory
- Unity reserved memory
- Unity memory measurements at different benchmark stages

Memory measurements are reported in mebibytes (MiB).

Unity allocated memory, reserved memory, process working set, and private memory represent different aspects of memory consumption and should be interpreted separately.

### Hardware and Test Configuration

Benchmark results also include relevant hardware and software configuration information, including:

- Processor
- Graphics processing unit
- System memory
- Graphics memory reported by Unity
- Unity version
- Graphics API
- Rendering resolution
- Requested object count
- Measurement duration
- Actual measurement time
- Warm-up duration
- Random seed
- Memory budget
- Unity Editor or standalone application execution mode

This information supports the interpretation and reproducibility of experimental results.

## Benchmark Configuration

The following parameters can be configured before starting an experiment:

| Parameter | Description |
|---|---|
| Model | OBJ model selected for testing |
| Number of objects | Number of independent model instances |
| Test duration | Duration of performance measurements |
| Warm-up time | Stabilization period before measurements |
| Random seed | Seed used to reproduce object rotation behaviour |
| RAM budget | Process memory threshold |
| Batch repetitions | Number of complete batch repetitions, from 1 to 10 |

The memory budget acts as a protective termination threshold rather than a hard operating system memory limit. Temporary memory consumption above the specified threshold may occur.

## Benchmark Modes

### Single Model Benchmark

Allows the user to select and evaluate an individual OBJ model using the specified benchmark configuration.

This mode is suitable for:

- Individual model evaluation.
- Preliminary performance testing.
- Hardware compatibility testing.
- Investigation of specific model characteristics.

### Batch Benchmark

Automatically evaluates all available OBJ models in the selected model directory.

The complete sequence can be repeated up to ten times without restarting the application or requiring user interaction between experiments.

This mode is particularly suitable for:

- Comparative evaluation of mesh simplification algorithms.
- Evaluation of different geometric complexity levels.
- Statistical analysis of repeated measurements.
- Large-scale automated experiments.

## Results and Logging

Each benchmark generates an individual human-readable LOG file containing model information, benchmark configuration, loading performance, rendering performance, memory measurements, and experiment completion status.

Single-model benchmark results are stored directly in the results directory.

Batch benchmark results are organized using the following directory structure:

```text
Results/
├── Batch_2026-12-07_10-00-00/
│   ├── Repetition_01/
│   │   ├── Model_A_2026-12-07_10-00-00.log
│   │   ├── Model_B_2026-12-07_10-00-30.log
│   │   └── Model_C_2026-12-07_10-01-00.log
│   ├── Repetition_02/
│   │   ├── Model_A_2026-12-07_10-01-30.log
│   │   ├── Model_B_2026-12-07_10-02-00.log
│   │   └── Model_C_2026-12-07_10-02-30.log
│   └── ...
└── Model_A_2026-12-07_12-00-00.log
```

This structure simplifies data collection, experiment management, and subsequent statistical analysis.

## Rendering Memory Efficiency

In addition to the directly measured benchmark metrics, the collected results can be used to calculate Rendering Memory Efficiency (RME).

RME is a supplementary research metric describing rendering performance relative to additional Unity allocated memory.

Additional rendering memory is calculated as:

```text
ΔM = Peak Benchmark Unity Allocated Memory
     − Baseline Unity Allocated Memory
```

Rendering Memory Efficiency normalized to 1 GiB is calculated as:

```text
RME = (Average FPS / ΔM) × 1024
```

Where:

- Average FPS is the measured average frame rate.
- ΔM is the additional Unity allocated memory in MiB.
- 1024 is the reference memory quantity in MiB.

The resulting metric is expressed in FPS/GiB.

For repeated experiments, RME should be calculated independently for each repetition before calculating the arithmetic mean and statistical dispersion.

A higher RME value indicates greater measured rendering performance relative to additional Unity allocated memory.

RME is a proposed research metric rather than an established industry standard. It does not represent the actual frame rate achievable under a fixed memory allocation and does not account for all system or graphics memory consumption.

## Scientific Applications

3D Model Benchmark can be used in various research and engineering fields, including:

- Mesh simplification and geometric optimization.
- Robotics and robotic simulation.
- Digital twins.
- Industrial simulation.
- CAD model optimization.
- 3D scanning and photogrammetry.
- Digital preservation of cultural heritage.
- Game development.
- Virtual and augmented reality.
- Computer graphics research.
- Hardware performance evaluation using custom geometry.

The application is particularly useful when evaluating the trade-off between geometric complexity and computational resource requirements.

## Reproducibility

For comparative experiments, the following parameters should remain consistent:

- Hardware configuration.
- Application version.
- Graphics API.
- Rendering resolution.
- Number of model instances.
- Measurement duration.
- Warm-up duration.
- Random seed.
- Memory budget.
- Model import settings.
- Benchmark execution order.
- Operating system and power management settings.

Multiple repetitions are recommended to reduce the influence of temporary system conditions and evaluate measurement variability.

For formal research, benchmark results should be presented together with appropriate statistical measures, such as the arithmetic mean, standard deviation, and coefficient of variation.

## Limitations

- The current implementation supports OBJ models.
- The benchmark evaluates rendering performance within the Unity engine.
- Results are dependent on hardware, software configuration, and rendering conditions.
- Unity allocated memory does not represent total system RAM or VRAM consumption.
- Reserved memory may remain allocated after individual experiments.
- The configured memory budget is not a hard system-level memory restriction.
- Independent mesh allocation may produce different memory requirements compared with applications using shared meshes or GPU instancing.
- The benchmark does not directly evaluate geometric accuracy or structural integrity.
- Physics simulation and collision detection performance are not evaluated in the current version.
- Results obtained in Unity cannot be directly transferred to other rendering or simulation engines.

## Technical Information

| Component | Technology |
|---|---|
| Game engine | Unity 6 |
| Development version | 6000.6.11f1 |
| Programming language | C# |
| Supported model format | Wavefront OBJ |
| Graphics API | Direct3D 11 |
| Target platform | Windows |
| Model loading | Runtime OBJ import |
| Results format | LOG |
| Current version | 1.1 |

## Third-Party Dependencies

Runtime OBJ model loading is implemented using the following third-party library:

**Unity Runtime OBJ Importer**

https://github.com/liamzebedee/unity-runtime-obj-importer

All third-party components remain subject to their respective licenses.

## Getting Started

### Using the Standalone Application

1. Download the application from the Releases section of this repository, if a standalone release is available.
2. Extract the application files.
3. Launch the executable.
4. Select the directory containing the OBJ models.
5. Configure the benchmark parameters.
6. Start an individual or batch benchmark.
7. Access the generated LOG files in the results directory.

### Using the Unity Project

1. Clone or download this repository.
2. Open the project using Unity Hub.
3. Install the required Unity version and project dependencies.
4. Open the MainMenu scene.
5. Run the application or create a standalone Windows build.

For formal performance measurements, a standalone build is recommended instead of running the benchmark directly inside the Unity Editor.

## Development Roadmap

### Version 1.0 — Basic Benchmark

- Runtime OBJ import.
- Independent model instances.
- Model rotation.
- Loading performance measurements.
- Rendering performance measurements.
- Memory monitoring.
- Batch testing.

### Version 1.1 — Automated Benchmark

- Improved resource cleanup.
- Memory stabilization.
- Automatic benchmark repetitions.
- Hierarchical result organization.

### Planned Rendering Improvements

- Dynamic camera movement.
- Dynamic lighting.
- Real-time shadows.
- Configurable model sorting.
- Estimated experiment duration.

### Version 1.2 — Hardware Resource Benchmark

Planned functionality:

- Configurable FPS limits.
- CPU utilization monitoring.
- GPU utilization monitoring.
- VRAM monitoring.
- Hardware temperature monitoring.
- Power consumption monitoring.
- Resource efficiency evaluation at a specified target frame rate.

### Version 2.0 — Physics Benchmark

Planned functionality:

- Collider performance evaluation.
- Collider generation and cooking time measurements.
- Dynamic physical interactions.
- Collision detection performance.
- Contact point statistics.
- Physics simulation step measurements.
- Real-time factor evaluation.

## Scientific Research

3D Model Benchmark was developed to support scientific research on the computational efficiency of three-dimensional models and mesh simplification methods.

The application provides an experimental environment for evaluating the relationship between geometric complexity, loading performance, rendering performance, and memory requirements.

The source code is intended to support transparency, reproducibility, and further development of experimental methodologies for 3D model evaluation.

## Citation

If you use this application in scientific research, please cite this repository.

Publication details and a formal citation will be added when available.

## Author

**Dmitry Matveev**

Tallinn University of Technology (TalTech)  
Estonia

## License

Please refer to the LICENSE file for information regarding the use, modification, and distribution of this software.
