using Spectre.Console;
using System.Reflection;
using System.Text;
using System.Text.Json;

internal sealed class EditorDependencyInitializerService
{
    private const string EmbeddedPackageName = "com.unifocl.cli";
    // v3 keeps its payload in "daemon-package" and copies whatever is in there into projects, so v4 files
    // must not land in that folder.
    private const string EmbeddedPackageFolder = "daemon-package-v4";
    private const string ExcludeEntry = "Packages/com.unifocl.cli/";
    private const string DaemonSourceResource = "Payload/EditorScripts/CLIDaemon.cs";
    private const string DaemonRuntimeModelsResource = "Payload/EditorScripts/Models/DaemonBridgeModels.cs";
    private const string DaemonAssetIndexServiceResource = "Payload/EditorScripts/Services/DaemonAssetIndexService.cs";
    private const string DaemonDryRunServicesResource = "Payload/EditorScripts/Services/DaemonDryRunServices.cs";
    private const string DaemonDryRunAssetModificationProcessorResource = "Payload/EditorScripts/Services/DaemonDryRunAssetModificationProcessor.cs";
    private const string DaemonDryRunFileIoResource = "Payload/EditorScripts/Services/DaemonDryRunFileIo.cs";
    private const string DaemonObjectIdsResource = "Payload/EditorScripts/Services/DaemonObjectIds.cs";
    private const string DaemonHierarchyServiceResource = "Payload/EditorScripts/Services/DaemonHierarchyService.cs";
    private const string DaemonInspectorServiceResource = "Payload/EditorScripts/Services/DaemonInspectorService.cs";
    private const string DaemonMutationCommandDispatcherResource = "Payload/EditorScripts/Services/DaemonMutationCommandDispatcher.cs";
    private const string DaemonMutationCommandStoreResource = "Payload/EditorScripts/Services/DaemonMutationCommandStore.cs";
    private const string DaemonMutationTransactionCoordinatorResource = "Payload/EditorScripts/Services/DaemonMutationTransactionCoordinator.cs";
    private const string DaemonProjectServiceResource = "Payload/EditorScripts/Services/DaemonProjectService.cs";
    private const string DaemonProjectServiceAssetCreationResource = "Payload/EditorScripts/Services/DaemonProjectService.AssetCreation.cs";
    private const string DaemonProjectServiceAssetDescribeResource = "Payload/EditorScripts/Services/DaemonProjectService.AssetDescribe.cs";
    private const string DaemonProjectServiceAddressablesResource = "Payload/EditorScripts/Services/DaemonProjectService.Addressables.cs";
    private const string DaemonProjectServiceBuildResource = "Payload/EditorScripts/Services/DaemonProjectService.Build.cs";
    private const string DaemonProjectServiceDryRunResource = "Payload/EditorScripts/Services/DaemonProjectService.DryRun.cs";
    private const string DaemonProjectServicePrefabResource = "Payload/EditorScripts/Services/DaemonProjectService.Prefab.cs";
    private const string DaemonProjectServiceTransactionResource = "Payload/EditorScripts/Services/DaemonProjectService.Transaction.cs";
    private const string DaemonProjectServiceTypeQueryResource = "Payload/EditorScripts/Services/DaemonProjectService.TypeQuery.cs";
    private const string DaemonBuildReportServiceResource = "Payload/EditorScripts/Services/DaemonBuildReportService.cs";
    private const string DaemonDiagServiceResource = "Payload/EditorScripts/Services/DaemonDiagService.cs";
    private const string DaemonImportTimingStoreResource = "Payload/EditorScripts/Services/DaemonImportTimingStore.cs";
    private const string DaemonValidateServiceResource = "Payload/EditorScripts/Services/DaemonValidateService.cs";
    private const string DaemonSceneManagerResource = "Payload/EditorScripts/Services/DaemonSceneManager.cs";
    private const string DaemonScenePersistenceServiceResource = "Payload/EditorScripts/Services/DaemonScenePersistenceService.cs";
    private const string DaemonSandboxSessionResource = "Payload/EditorScripts/Services/DaemonSandboxSession.cs";
    private const string UnifoclCommandAttributeResource = "Payload/EditorScripts/UnifoclCommandAttribute.cs";
    private const string UnifoclManifestGeneratorResource = "Payload/EditorScripts/UnifoclManifestGenerator.cs";
    private const string UnifoclEditorConfigResource = "Payload/EditorScripts/Models/UnifoclEditorConfig.cs";
    private const string DaemonCustomToolServiceResource = "Payload/EditorScripts/Services/DaemonCustomToolService.cs";
    private const string DaemonEvalServiceResource = "Payload/EditorScripts/Services/DaemonEvalService.cs";
    private const string UnifoclCompilationServiceResource = "Payload/EditorScripts/Services/UnifoclCompilationService.cs";
    private const string CompilationStateValidationServiceResource = "Payload/EditorScripts/Services/CompilationStateValidationService.cs";
    private const string CompileResultPersistenceServiceResource = "Payload/EditorScripts/Services/CompileResultPersistenceService.cs";
    private const string DaemonTestRunnerBridgeResource = "Payload/EditorScripts/Services/DaemonTestRunnerBridge.cs";
    // Test runner adapter — ships into its own assembly, see TestRunnerAsmdef below.
    private const string UnifoclTestRunnerAdapterResource = "Payload/EditorScripts/TestRunner/UnifoclTestRunnerAdapter.cs";
    private const string SharedModelsSourceResource = "Payload/SharedModels/BridgeModels.cs";
    // Runtime operations (3.7.0+)
    private const string DaemonRuntimeBridgeResource = "Payload/EditorScripts/Services/DaemonRuntimeBridge.cs";
    private const string DaemonRuntimeModelsServiceResource = "Payload/EditorScripts/Services/DaemonRuntimeModels.cs";
    // DaemonProjectService partials added in recent sprints
    private const string DaemonProjectServiceAnimatorResource = "Payload/EditorScripts/Services/DaemonProjectService.Animator.cs";
    private const string DaemonProjectServiceAssetFieldsResource = "Payload/EditorScripts/Services/DaemonProjectService.AssetFields.cs";
    private const string DaemonProjectServiceClipResource = "Payload/EditorScripts/Services/DaemonProjectService.Clip.cs";
    private const string DaemonProjectServiceConsoleResource = "Payload/EditorScripts/Services/DaemonProjectService.Console.cs";
    private const string DaemonProjectServicePlaymodeResource = "Payload/EditorScripts/Services/DaemonProjectService.Playmode.cs";
    private const string DaemonProjectServiceTagLayerResource = "Payload/EditorScripts/Services/DaemonProjectService.TagLayer.cs";
    private const string DaemonProjectServiceTimeResource = "Payload/EditorScripts/Services/DaemonProjectService.Time.cs";
    // Profiler services
    private const string DaemonProfilerServiceResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.cs";
    private const string DaemonProfilerServiceBinaryLogResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.BinaryLog.cs";
    private const string DaemonProfilerServiceCaptureResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Capture.cs";
    private const string DaemonProfilerServiceCompareResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Compare.cs";
    private const string DaemonProfilerServiceFramesResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Frames.cs";
    private const string DaemonProfilerServiceGpuResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Gpu.cs";
    private const string DaemonProfilerServiceLiveResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Live.cs";
    private const string DaemonProfilerServiceMarkersResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Markers.cs";
    private const string DaemonProfilerServiceMetadataResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Metadata.cs";
    private const string DaemonProfilerServiceSessionResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Session.cs";
    private const string DaemonProfilerServiceSnapshotResource = "Payload/EditorScripts/Services/Profiling/DaemonProfilerService.Snapshot.cs";
    private const string ProfilerEditorApiInterfaceResource = "Payload/EditorScripts/Services/Profiling/IProfilerEditorApi.cs";
    private const string ProfilerRuntimeApiInterfaceResource = "Payload/EditorScripts/Services/Profiling/IProfilerRuntimeApi.cs";
    private const string ProfilerDtosResource = "Payload/EditorScripts/Services/Profiling/ProfilerDtos.cs";
    private const string ProfilerEditorApiAdapterResource = "Payload/EditorScripts/Services/Profiling/ProfilerEditorApiAdapter.cs";
    private const string ProfilerPathUtilsResource = "Payload/EditorScripts/Services/Profiling/ProfilerPathUtils.cs";
    private const string ProfilerRuntimeApiAdapterResource = "Payload/EditorScripts/Services/Profiling/ProfilerRuntimeApiAdapter.cs";
    // Timeline service
    private const string DaemonTimelineServiceResource = "Payload/EditorScripts/Services/Timeline/DaemonTimelineService.cs";
    // Recorder service
    private const string DaemonRecorderServiceResource = "Payload/EditorScripts/Services/Recorder/DaemonRecorderService.cs";
    // ProBuilder tools — ship into their own assembly, see ProBuilderAsmdef below.
    private const string DaemonProBuilderServiceResource = "Payload/EditorScripts/ProBuilder/DaemonProBuilderService.cs";
    private const string DaemonProBuilderServiceFacesResource = "Payload/EditorScripts/ProBuilder/DaemonProBuilderService.Faces.cs";
    private const string DaemonProBuilderServiceSupportResource = "Payload/EditorScripts/ProBuilder/DaemonProBuilderService.Support.cs";
    // Unity Pipeline commands — ship into their own assembly, see pipelineAsmdef below.
    private const string UnifoclPipelineCommandsResource = "Payload/EditorScripts/Pipeline/UnifoclPipelineCommands.cs";
    private const string UnifoclBridgeCommandsResource = "Payload/EditorScripts/Pipeline/UnifoclBridgeCommands.cs";
    private const string UnifoclHostSessionResource = "Payload/EditorScripts/Pipeline/UnifoclHostSession.cs";
    private const string UnifoclRuntimeCommandsResource = "Payload/EditorScripts/Pipeline/UnifoclRuntimeCommands.cs";
    private const string UnifoclSandboxCommandsResource = "Payload/EditorScripts/Pipeline/UnifoclSandboxCommands.cs";
    private const string AddonAssemblyAccessResource = "Payload/EditorScripts/AddonAssemblyAccess.cs";
    // Runtime scripts (player-side)
    private const string RuntimeChunkAccumulatorResource = "Payload/RuntimeScripts/ChunkAccumulator.cs";
    private const string RuntimeCommandRegistryResource = "Payload/RuntimeScripts/RuntimeCommandRegistry.cs";
    private const string RuntimeEnvelopeResource = "Payload/RuntimeScripts/RuntimeEnvelope.cs";
    private const string RuntimeClientResource = "Payload/RuntimeScripts/UnifoclRuntimeClient.cs";
    private const string RuntimeCommandAttributeResource = "Payload/RuntimeScripts/UnifoclRuntimeCommandAttribute.cs";

    private const string PipelinePackageName = "com.unity.pipeline";

    public OperationResult InitializeProject(string projectPath, Action<string> log)
    {
        if (!Directory.Exists(Path.Combine(projectPath, "ProjectSettings")))
        {
            return OperationResult.Fail("target is not a Unity project (missing ProjectSettings/)");
        }

        if (!Directory.Exists(Path.Combine(projectPath, "Packages")))
        {
            return OperationResult.Fail("target is not a Unity project (missing Packages/)");
        }

        log("[grey]init[/]: step 1/4 ensure global editor payload");
        var globalPayloadResult = EnsureGlobalPayload();
        if (!globalPayloadResult.Ok)
        {
            return globalPayloadResult;
        }

        log("[grey]init[/]: step 2/4 install embedded editor package");
        var installResult = EnsureEmbeddedPackage(projectPath);
        if (!installResult.Ok)
        {
            return installResult;
        }

        log("[grey]init[/]: step 3/4 add com.unity.pipeline (unity pipeline install)");
        if (!HasPipelinePackage(projectPath))
        {
            var pipelineError = UnityEditorLifecycle.InstallPipelinePackageAsync(projectPath).GetAwaiter().GetResult();
            if (pipelineError is not null)
            {
                return OperationResult.Fail($"could not add com.unity.pipeline: {pipelineError}");
            }
        }

        log("[grey]init[/]: step 4/4 update local git exclude (if repository)");
        var excludeResult = EnsureGitExclude(projectPath);
        if (!excludeResult.Ok)
        {
            return excludeResult;
        }

        log("[green]init[/]: editor dependencies initialized");
        return OperationResult.Success();
    }

    public bool PromptForInitialization(Action<string> log)
    {
        log("[grey]init[/]: initialization installs the unifocl Editor package and adds com.unity.pipeline, so CLI commands can reach the Editor through the Unity CLI.");
        if (Console.IsInputRedirected)
        {
            log("[yellow]init[/]: prompt skipped in redirected input mode; run /init to install editor dependencies");
            return false;
        }

        return CliTheme.ConfirmWithDividers("Initialize editor dependencies now?", defaultValue: true);
    }

    public bool NeedsInitialization(string projectPath, out string reason)
    {
        if (!HasPipelinePackage(projectPath))
        {
            reason = "com.unity.pipeline is not in Packages/manifest.json";
            return true;
        }

        var packagePath = Path.Combine(projectPath, "Packages", EmbeddedPackageName);
        if (!Directory.Exists(packagePath))
        {
            reason = "embedded package folder is missing";
            return true;
        }

        var packageJsonPath = Path.Combine(packagePath, "package.json");
        if (!File.Exists(packageJsonPath))
        {
            reason = "package.json is missing";
            return true;
        }

        try
        {
            using var packageJson = JsonDocument.Parse(File.ReadAllText(packageJsonPath));
            if (!packageJson.RootElement.TryGetProperty("name", out var packageNameElement))
            {
                reason = "package.json is missing required field 'name'";
                return true;
            }

            var packageName = packageNameElement.GetString();
            if (!string.Equals(packageName, EmbeddedPackageName, StringComparison.Ordinal))
            {
                reason = "package.json has an unexpected package name";
                return true;
            }
        }
        catch (Exception)
        {
            reason = "package.json is invalid";
            return true;
        }

        var requiredFiles = new[]
        {
            Path.Combine(packagePath, "Editor", "UniFocl.EditorBridge.asmdef"),
            Path.Combine(packagePath, "Runtime", "UniFocl.Runtime.asmdef"),
            Path.Combine(packagePath, "Editor", "CLIDaemon.cs"),
            Path.Combine(packagePath, "Editor", "BridgeModels.cs"),
            Path.Combine(packagePath, "Editor", "Models", "DaemonBridgeModels.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonAssetIndexService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonDryRunServices.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonDryRunAssetModificationProcessor.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonDryRunFileIo.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonObjectIds.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonHierarchyService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonInspectorService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonMutationCommandDispatcher.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonMutationCommandStore.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonMutationTransactionCoordinator.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.AssetCreation.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Addressables.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Build.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.DryRun.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Prefab.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Transaction.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.TypeQuery.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonBuildReportService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonDiagService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonImportTimingStore.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonValidateService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonSceneManager.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonScenePersistenceService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonSandboxSession.cs"),
            Path.Combine(packagePath, "Editor", "UnifoclCommandAttribute.cs"),
            Path.Combine(packagePath, "Editor", "UnifoclManifestGenerator.cs"),
            Path.Combine(packagePath, "Editor", "Models", "UnifoclEditorConfig.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonCustomToolService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonEvalService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "UnifoclCompilationService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "CompilationStateValidationService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "CompileResultPersistenceService.cs"),
            // In-editor test runner
            Path.Combine(packagePath, "Editor", "Services", "DaemonTestRunnerBridge.cs"),
            Path.Combine(packagePath, "Editor", "TestRunner", "UniFocl.EditorBridge.TestRunner.asmdef"),
            Path.Combine(packagePath, "Editor", "TestRunner", "UnifoclTestRunnerAdapter.cs"),
            // Runtime operations (3.7.0+)
            Path.Combine(packagePath, "Editor", "Services", "DaemonRuntimeBridge.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonRuntimeModels.cs"),
            // DaemonProjectService partials
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Animator.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.AssetFields.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Clip.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Console.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Playmode.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.TagLayer.cs"),
            Path.Combine(packagePath, "Editor", "Services", "DaemonProjectService.Time.cs"),
            // Profiler services
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.BinaryLog.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Capture.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Compare.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Frames.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Gpu.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Live.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Markers.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Metadata.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Session.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "DaemonProfilerService.Snapshot.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "IProfilerEditorApi.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "IProfilerRuntimeApi.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "ProfilerDtos.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "ProfilerEditorApiAdapter.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "ProfilerPathUtils.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Profiling", "ProfilerRuntimeApiAdapter.cs"),
            // Recorder service
            Path.Combine(packagePath, "Editor", "Services", "Recorder", "DaemonRecorderService.cs"),
            Path.Combine(packagePath, "Editor", "Services", "Timeline", "DaemonTimelineService.cs"),
            // ProBuilder tools (optional category)
            Path.Combine(packagePath, "Editor", "AddonAssemblyAccess.cs"),
            Path.Combine(packagePath, "Editor", "ProBuilder", "UniFocl.EditorBridge.ProBuilder.asmdef"),
            Path.Combine(packagePath, "Editor", "ProBuilder", "DaemonProBuilderService.cs"),
            Path.Combine(packagePath, "Editor", "ProBuilder", "DaemonProBuilderService.Faces.cs"),
            Path.Combine(packagePath, "Editor", "ProBuilder", "DaemonProBuilderService.Support.cs"),
            // Unity Pipeline commands (optional, own assembly)
            Path.Combine(packagePath, "Editor", "Pipeline", "UniFocl.EditorBridge.Pipeline.asmdef"),
            Path.Combine(packagePath, "Editor", "Pipeline", "UnifoclPipelineCommands.cs"),
            Path.Combine(packagePath, "Editor", "Pipeline", "UnifoclBridgeCommands.cs"),
            Path.Combine(packagePath, "Editor", "Pipeline", "UnifoclHostSession.cs"),
            Path.Combine(packagePath, "Editor", "Pipeline", "UnifoclRuntimeCommands.cs"),
            Path.Combine(packagePath, "Editor", "Pipeline", "UnifoclSandboxCommands.cs"),
            // Runtime scripts (player-side)
            Path.Combine(packagePath, "Runtime", "ChunkAccumulator.cs"),
            Path.Combine(packagePath, "Runtime", "RuntimeCommandRegistry.cs"),
            Path.Combine(packagePath, "Runtime", "RuntimeEnvelope.cs"),
            Path.Combine(packagePath, "Runtime", "UnifoclRuntimeClient.cs"),
            Path.Combine(packagePath, "Runtime", "UnifoclRuntimeCommandAttribute.cs")
        };
        foreach (var requiredFile in requiredFiles)
        {
            if (!File.Exists(requiredFile))
            {
                reason = $"required file missing: {Path.GetRelativePath(packagePath, requiredFile)}";
                return true;
            }
        }

        var expectedDaemonSource = ReadEmbeddedResource(DaemonSourceResource);
        if (string.IsNullOrWhiteSpace(expectedDaemonSource))
        {
            reason = "embedded daemon payload is unavailable";
            return true;
        }

        var installedDaemonSource = File.ReadAllText(Path.Combine(packagePath, "Editor", "CLIDaemon.cs"));
        if (!NormalizeText(installedDaemonSource).Equals(NormalizeText(expectedDaemonSource), StringComparison.Ordinal))
        {
            reason = "embedded daemon package is outdated; CLIDaemon.cs does not match current CLI payload";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    /// <summary>Whether <c>Packages/manifest.json</c> lists <c>com.unity.pipeline</c>.</summary>
    internal static bool HasPipelinePackage(string projectPath)
    {
        try
        {
            var manifestPath = Path.Combine(projectPath, "Packages", "manifest.json");
            if (!File.Exists(manifestPath))
            {
                return false;
            }

            using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
            return manifest.RootElement.ValueKind == JsonValueKind.Object
                   && manifest.RootElement.TryGetProperty("dependencies", out var dependencies)
                   && dependencies.ValueKind == JsonValueKind.Object
                   && dependencies.TryGetProperty(PipelinePackageName, out _);
        }
        catch (JsonException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static OperationResult EnsureEmbeddedPackage(string projectPath)
    {
        try
        {
            var targetPath = Path.Combine(projectPath, "Packages", EmbeddedPackageName);
            var sourcePath = GetGlobalPayloadPath();
            if (!Directory.Exists(sourcePath))
            {
                return OperationResult.Fail($"global payload not found at {sourcePath}");
            }

            CopyDirectory(sourcePath, targetPath);
            RemoveStaleScripts(targetPath, Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(sourcePath, file)));
            return OperationResult.Success();
        }
        catch (Exception ex)
        {
            return OperationResult.Fail($"failed to install embedded package ({ex.Message})");
        }
    }

    private static OperationResult EnsureGlobalPayload()
    {
        try
        {
            var payloadPath = GetGlobalPayloadPath();
            Directory.CreateDirectory(payloadPath);
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor", "Models"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor", "Services"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor", "Services", "Profiling"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor", "Services", "Recorder"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor", "TestRunner"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor", "ProBuilder"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Editor", "Pipeline"));
            Directory.CreateDirectory(Path.Combine(payloadPath, "Runtime"));

            var packageJson =
                """
                {
                  "name": "com.unifocl.cli",
                  "displayName": "UniFocl CLI Bridge",
                  "version": "0.1.0",
                  "unity": "2021.3",
                  "description": "Local embedded editor bridge for UniFocl CLI",
                  "author": {
                    "name": "UniFocl"
                  }
                }
                """;

            var asmdef =
                """
                {
                  "name": "UniFocl.EditorBridge",
                  "rootNamespace": "UniFocl",
                  "references": [
                    "UniFocl.Runtime"
                  ],
                  "includePlatforms": [
                    "Editor"
                  ],
                  "excludePlatforms": [],
                  "allowUnsafeCode": false,
                  "overrideReferences": false,
                  "precompiledReferences": [],
                  "autoReferenced": true,
                  "defineConstraints": [],
                  "versionDefines": [],
                  "noEngineReferences": false
                }
                """;

            // Kept out of UniFocl.EditorBridge because UnityEditor.TestRunner sets
            // "autoReferenced": false and is gated behind UNITY_TESTS_FRAMEWORK. Carrying the
            // same define constraint here means Unity skips this assembly entirely when the test
            // framework package is absent, instead of failing the whole bridge to compile.
            var testRunnerAsmdef =
                """
                {
                  "name": "UniFocl.EditorBridge.TestRunner",
                  "rootNamespace": "UniFocl.EditorBridge.TestRunner",
                  "references": [
                    "UniFocl.EditorBridge",
                    "UnityEditor.TestRunner"
                  ],
                  "includePlatforms": [
                    "Editor"
                  ],
                  "excludePlatforms": [],
                  "allowUnsafeCode": false,
                  "overrideReferences": false,
                  "precompiledReferences": [],
                  "autoReferenced": false,
                  "defineConstraints": [
                    "UNITY_TESTS_FRAMEWORK"
                  ],
                  "versionDefines": [
                    {
                      "name": "com.unity.test-framework",
                      "expression": "",
                      "define": "UNITY_TESTS_FRAMEWORK"
                    }
                  ],
                  "noEngineReferences": false
                }
                """;

            // Same shape as the test runner assembly: UniFocl.EditorBridge cannot reference ProBuilder
            // without breaking projects that lack it, so the ProBuilder tools compile separately. The
            // versionDefine only fires for com.unity.probuilder 5.0+ (the API floor the tools use); below
            // that, or with the package absent, Unity skips the assembly and the "probuilder" category
            // simply never appears in the tool manifest.
            var proBuilderAsmdef =
                """
                {
                  "name": "UniFocl.EditorBridge.ProBuilder",
                  "rootNamespace": "UniFocl.EditorBridge.ProBuilder",
                  "references": [
                    "UniFocl.EditorBridge",
                    "Unity.ProBuilder",
                    "Unity.ProBuilder.Editor"
                  ],
                  "includePlatforms": [
                    "Editor"
                  ],
                  "excludePlatforms": [],
                  "allowUnsafeCode": false,
                  "overrideReferences": false,
                  "precompiledReferences": [],
                  "autoReferenced": false,
                  "defineConstraints": [
                    "UNIFOCL_PROBUILDER"
                  ],
                  "versionDefines": [
                    {
                      "name": "com.unity.probuilder",
                      "expression": "5.0.0",
                      "define": "UNIFOCL_PROBUILDER"
                    }
                  ],
                  "noEngineReferences": false
                }
                """;

            // Exposes unifocl operations as Unity Pipeline [CliCommand]s, reachable through the official
            // `unity command` CLI and `unity mcp`. Same optional-assembly shape as ProBuilder: without
            // com.unity.pipeline the define never fires and Unity skips the assembly. The attributes live
            // in Unity.Pipeline.Attributes; Unity.Pipeline supplies CommandRegistry, used to register one
            // command per [UnifoclCommand] tool. Newtonsoft (a Pipeline dependency) is referenced
            // explicitly so results embed as JSON objects. UniFocl.Runtime holds the player-link types the
            // runtime relay commands use.
            var pipelineAsmdef =
                """
                {
                  "name": "UniFocl.EditorBridge.Pipeline",
                  "rootNamespace": "UniFocl.EditorBridge.Pipeline",
                  "references": [
                    "UniFocl.EditorBridge",
                    "UniFocl.Runtime",
                    "Unity.Pipeline.Attributes",
                    "Unity.Pipeline"
                  ],
                  "includePlatforms": [
                    "Editor"
                  ],
                  "excludePlatforms": [],
                  "allowUnsafeCode": false,
                  "overrideReferences": true,
                  "precompiledReferences": [
                    "Newtonsoft.Json.dll"
                  ],
                  "autoReferenced": false,
                  "defineConstraints": [
                    "UNIFOCL_PIPELINE"
                  ],
                  "versionDefines": [
                    {
                      "name": "com.unity.pipeline",
                      "expression": "1.0.0",
                      "define": "UNIFOCL_PIPELINE"
                    }
                  ],
                  "noEngineReferences": false
                }
                """;

            var runtimeAsmdef =
                """
                {
                  "name": "UniFocl.Runtime",
                  "rootNamespace": "UniFocl.Runtime",
                  "includePlatforms": [],
                  "excludePlatforms": [],
                  "allowUnsafeCode": false,
                  "overrideReferences": false,
                  "precompiledReferences": [],
                  "autoReferenced": true,
                  "defineConstraints": [],
                  "versionDefines": [],
                  "noEngineReferences": false
                }
                """;

            var generatedFiles = new (string RelativePath, string Content)[]
            {
                ("package.json", packageJson),
                (Path.Combine("Editor", "UniFocl.EditorBridge.asmdef"), asmdef),
                (Path.Combine("Editor", "TestRunner", "UniFocl.EditorBridge.TestRunner.asmdef"), testRunnerAsmdef),
                (Path.Combine("Editor", "ProBuilder", "UniFocl.EditorBridge.ProBuilder.asmdef"), proBuilderAsmdef),
                (Path.Combine("Editor", "Pipeline", "UniFocl.EditorBridge.Pipeline.asmdef"), pipelineAsmdef),
                (Path.Combine("Runtime", "UniFocl.Runtime.asmdef"), runtimeAsmdef),
            };
            foreach (var file in generatedFiles)
            {
                File.WriteAllText(Path.Combine(payloadPath, file.RelativePath), file.Content + Environment.NewLine, Encoding.UTF8);
            }

            var resourceToTarget = new (string Resource, string RelativePath)[]
            {
                (DaemonSourceResource, Path.Combine("Editor", "CLIDaemon.cs")),
                (SharedModelsSourceResource, Path.Combine("Editor", "BridgeModels.cs")),
                (DaemonRuntimeModelsResource, Path.Combine("Editor", "Models", "DaemonBridgeModels.cs")),
                (DaemonAssetIndexServiceResource, Path.Combine("Editor", "Services", "DaemonAssetIndexService.cs")),
                (DaemonDryRunServicesResource, Path.Combine("Editor", "Services", "DaemonDryRunServices.cs")),
                (DaemonDryRunAssetModificationProcessorResource, Path.Combine("Editor", "Services", "DaemonDryRunAssetModificationProcessor.cs")),
                (DaemonDryRunFileIoResource, Path.Combine("Editor", "Services", "DaemonDryRunFileIo.cs")),
                (DaemonObjectIdsResource, Path.Combine("Editor", "Services", "DaemonObjectIds.cs")),
                (DaemonHierarchyServiceResource, Path.Combine("Editor", "Services", "DaemonHierarchyService.cs")),
                (DaemonInspectorServiceResource, Path.Combine("Editor", "Services", "DaemonInspectorService.cs")),
                (DaemonMutationCommandDispatcherResource, Path.Combine("Editor", "Services", "DaemonMutationCommandDispatcher.cs")),
                (DaemonMutationCommandStoreResource, Path.Combine("Editor", "Services", "DaemonMutationCommandStore.cs")),
                (DaemonMutationTransactionCoordinatorResource, Path.Combine("Editor", "Services", "DaemonMutationTransactionCoordinator.cs")),
                (DaemonProjectServiceResource, Path.Combine("Editor", "Services", "DaemonProjectService.cs")),
                (DaemonProjectServiceAssetCreationResource, Path.Combine("Editor", "Services", "DaemonProjectService.AssetCreation.cs")),
                (DaemonProjectServiceAssetDescribeResource, Path.Combine("Editor", "Services", "DaemonProjectService.AssetDescribe.cs")),
                (DaemonProjectServiceAddressablesResource, Path.Combine("Editor", "Services", "DaemonProjectService.Addressables.cs")),
                (DaemonProjectServiceBuildResource, Path.Combine("Editor", "Services", "DaemonProjectService.Build.cs")),
                (DaemonProjectServiceDryRunResource, Path.Combine("Editor", "Services", "DaemonProjectService.DryRun.cs")),
                (DaemonProjectServicePrefabResource, Path.Combine("Editor", "Services", "DaemonProjectService.Prefab.cs")),
                (DaemonProjectServiceTransactionResource, Path.Combine("Editor", "Services", "DaemonProjectService.Transaction.cs")),
                (DaemonProjectServiceTypeQueryResource, Path.Combine("Editor", "Services", "DaemonProjectService.TypeQuery.cs")),
                (DaemonBuildReportServiceResource, Path.Combine("Editor", "Services", "DaemonBuildReportService.cs")),
                (DaemonDiagServiceResource, Path.Combine("Editor", "Services", "DaemonDiagService.cs")),
                (DaemonImportTimingStoreResource, Path.Combine("Editor", "Services", "DaemonImportTimingStore.cs")),
                (DaemonValidateServiceResource, Path.Combine("Editor", "Services", "DaemonValidateService.cs")),
                (DaemonSceneManagerResource, Path.Combine("Editor", "Services", "DaemonSceneManager.cs")),
                (DaemonScenePersistenceServiceResource, Path.Combine("Editor", "Services", "DaemonScenePersistenceService.cs")),
                (DaemonSandboxSessionResource,          Path.Combine("Editor", "Services", "DaemonSandboxSession.cs")),
                (UnifoclCommandAttributeResource,        Path.Combine("Editor", "UnifoclCommandAttribute.cs")),
                (UnifoclManifestGeneratorResource,      Path.Combine("Editor", "UnifoclManifestGenerator.cs")),
                (UnifoclEditorConfigResource,           Path.Combine("Editor", "Models", "UnifoclEditorConfig.cs")),
                (DaemonCustomToolServiceResource,       Path.Combine("Editor", "Services", "DaemonCustomToolService.cs")),
                (DaemonEvalServiceResource,             Path.Combine("Editor", "Services", "DaemonEvalService.cs")),
                (UnifoclCompilationServiceResource,     Path.Combine("Editor", "Services", "UnifoclCompilationService.cs")),
                (CompilationStateValidationServiceResource, Path.Combine("Editor", "Services", "CompilationStateValidationService.cs")),
                (CompileResultPersistenceServiceResource, Path.Combine("Editor", "Services", "CompileResultPersistenceService.cs")),
                (DaemonTestRunnerBridgeResource,        Path.Combine("Editor", "Services", "DaemonTestRunnerBridge.cs")),
                (UnifoclTestRunnerAdapterResource,      Path.Combine("Editor", "TestRunner", "UnifoclTestRunnerAdapter.cs")),
                // Runtime operations (3.7.0+)
                (DaemonRuntimeBridgeResource,           Path.Combine("Editor", "Services", "DaemonRuntimeBridge.cs")),
                (DaemonRuntimeModelsServiceResource,    Path.Combine("Editor", "Services", "DaemonRuntimeModels.cs")),
                // DaemonProjectService partials
                (DaemonProjectServiceAnimatorResource,   Path.Combine("Editor", "Services", "DaemonProjectService.Animator.cs")),
                (DaemonProjectServiceAssetFieldsResource, Path.Combine("Editor", "Services", "DaemonProjectService.AssetFields.cs")),
                (DaemonProjectServiceClipResource,       Path.Combine("Editor", "Services", "DaemonProjectService.Clip.cs")),
                (DaemonProjectServiceConsoleResource,    Path.Combine("Editor", "Services", "DaemonProjectService.Console.cs")),
                (DaemonProjectServicePlaymodeResource,   Path.Combine("Editor", "Services", "DaemonProjectService.Playmode.cs")),
                (DaemonProjectServiceTagLayerResource,   Path.Combine("Editor", "Services", "DaemonProjectService.TagLayer.cs")),
                (DaemonProjectServiceTimeResource,       Path.Combine("Editor", "Services", "DaemonProjectService.Time.cs")),
                // Profiler services
                (DaemonProfilerServiceResource,          Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.cs")),
                (DaemonProfilerServiceBinaryLogResource, Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.BinaryLog.cs")),
                (DaemonProfilerServiceCaptureResource,   Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Capture.cs")),
                (DaemonProfilerServiceCompareResource,   Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Compare.cs")),
                (DaemonProfilerServiceFramesResource,    Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Frames.cs")),
                (DaemonProfilerServiceGpuResource,       Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Gpu.cs")),
                (DaemonProfilerServiceLiveResource,      Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Live.cs")),
                (DaemonProfilerServiceMarkersResource,   Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Markers.cs")),
                (DaemonProfilerServiceMetadataResource,  Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Metadata.cs")),
                (DaemonProfilerServiceSessionResource,   Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Session.cs")),
                (DaemonProfilerServiceSnapshotResource,  Path.Combine("Editor", "Services", "Profiling", "DaemonProfilerService.Snapshot.cs")),
                (ProfilerEditorApiInterfaceResource,     Path.Combine("Editor", "Services", "Profiling", "IProfilerEditorApi.cs")),
                (ProfilerRuntimeApiInterfaceResource,    Path.Combine("Editor", "Services", "Profiling", "IProfilerRuntimeApi.cs")),
                (ProfilerDtosResource,                   Path.Combine("Editor", "Services", "Profiling", "ProfilerDtos.cs")),
                (ProfilerEditorApiAdapterResource,       Path.Combine("Editor", "Services", "Profiling", "ProfilerEditorApiAdapter.cs")),
                (ProfilerPathUtilsResource,              Path.Combine("Editor", "Services", "Profiling", "ProfilerPathUtils.cs")),
                (ProfilerRuntimeApiAdapterResource,      Path.Combine("Editor", "Services", "Profiling", "ProfilerRuntimeApiAdapter.cs")),
                // Timeline service
                (DaemonTimelineServiceResource,          Path.Combine("Editor", "Services", "Timeline", "DaemonTimelineService.cs")),
                // Recorder service
                (DaemonRecorderServiceResource,          Path.Combine("Editor", "Services", "Recorder", "DaemonRecorderService.cs")),
                // ProBuilder tools (optional category, own assembly)
                (AddonAssemblyAccessResource,            Path.Combine("Editor", "AddonAssemblyAccess.cs")),
                (DaemonProBuilderServiceResource,        Path.Combine("Editor", "ProBuilder", "DaemonProBuilderService.cs")),
                (DaemonProBuilderServiceFacesResource,   Path.Combine("Editor", "ProBuilder", "DaemonProBuilderService.Faces.cs")),
                (DaemonProBuilderServiceSupportResource, Path.Combine("Editor", "ProBuilder", "DaemonProBuilderService.Support.cs")),
                // Unity Pipeline commands (optional, own assembly)
                (UnifoclPipelineCommandsResource,        Path.Combine("Editor", "Pipeline", "UnifoclPipelineCommands.cs")),
                (UnifoclBridgeCommandsResource,          Path.Combine("Editor", "Pipeline", "UnifoclBridgeCommands.cs")),
                (UnifoclHostSessionResource,             Path.Combine("Editor", "Pipeline", "UnifoclHostSession.cs")),
                (UnifoclRuntimeCommandsResource,         Path.Combine("Editor", "Pipeline", "UnifoclRuntimeCommands.cs")),
                (UnifoclSandboxCommandsResource,         Path.Combine("Editor", "Pipeline", "UnifoclSandboxCommands.cs")),
                // Runtime scripts (player-side)
                (RuntimeChunkAccumulatorResource,        Path.Combine("Runtime", "ChunkAccumulator.cs")),
                (RuntimeCommandRegistryResource,         Path.Combine("Runtime", "RuntimeCommandRegistry.cs")),
                (RuntimeEnvelopeResource,                Path.Combine("Runtime", "RuntimeEnvelope.cs")),
                (RuntimeClientResource,                  Path.Combine("Runtime", "UnifoclRuntimeClient.cs")),
                (RuntimeCommandAttributeResource,        Path.Combine("Runtime", "UnifoclRuntimeCommandAttribute.cs"))
            };

            foreach (var item in resourceToTarget)
            {
                var source = ReadEmbeddedResource(item.Resource);
                if (source is null)
                {
                    return OperationResult.Fail($"missing embedded resource {item.Resource}");
                }

                var targetPath = Path.Combine(payloadPath, item.RelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
                File.WriteAllText(targetPath, source, Encoding.UTF8);
            }

            RemoveStaleScripts(payloadPath, generatedFiles.Select(file => file.RelativePath)
                .Concat(resourceToTarget.Select(item => item.RelativePath)));

            return OperationResult.Success();
        }
        catch (Exception ex)
        {
            return OperationResult.Fail($"failed to prepare global payload ({ex.Message})");
        }
    }

    private static string? ReadEmbeddedResource(string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static OperationResult EnsureGitExclude(string projectPath)
    {
        try
        {
            var gitInfoPath = ResolveGitInfoPath(projectPath);
            if (gitInfoPath is null)
            {
                return OperationResult.Success();
            }

            Directory.CreateDirectory(gitInfoPath);
            var excludePath = Path.Combine(gitInfoPath, "exclude");
            if (!File.Exists(excludePath))
            {
                File.WriteAllText(excludePath, ExcludeEntry + Environment.NewLine, Encoding.UTF8);
                return OperationResult.Success();
            }

            var existingEntries = File.ReadAllLines(excludePath)
                .Select(line => NormalizeExcludePattern(line.Trim()))
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .ToHashSet(StringComparer.Ordinal);
            if (!existingEntries.Contains(NormalizeExcludePattern(ExcludeEntry)))
            {
                File.AppendAllText(excludePath, ExcludeEntry + Environment.NewLine, Encoding.UTF8);
            }

            return OperationResult.Success();
        }
        catch (Exception ex)
        {
            return OperationResult.Fail($"failed to update .git/info/exclude ({ex.Message})");
        }
    }

    private static string? ResolveGitInfoPath(string projectPath)
    {
        var gitDirPath = Path.Combine(projectPath, ".git");
        if (Directory.Exists(gitDirPath))
        {
            return Path.Combine(gitDirPath, "info");
        }

        if (!File.Exists(gitDirPath))
        {
            return null;
        }

        var content = File.ReadAllText(gitDirPath).Trim();
        const string gitDirPrefix = "gitdir:";
        if (!content.StartsWith(gitDirPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var rawPath = content[gitDirPrefix.Length..].Trim();
        var resolvedGitDir = Path.IsPathRooted(rawPath)
            ? rawPath
            : Path.GetFullPath(Path.Combine(projectPath, rawPath));
        return Path.Combine(resolvedGitDir, "info");
    }

    private static string GetGlobalPayloadPath()
    {
        var overrideRoot = Environment.GetEnvironmentVariable("UNIFOCL_GLOBAL_PAYLOAD_ROOT");
        if (!string.IsNullOrWhiteSpace(overrideRoot))
        {
            return Path.Combine(Path.GetFullPath(overrideRoot), EmbeddedPackageFolder);
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var homePayload = Path.Combine(home, ".unifocl", EmbeddedPackageFolder);
        if (CanUsePayloadPath(homePayload))
        {
            return homePayload;
        }

        var cwdPayload = Path.Combine(
            Path.GetFullPath(Environment.CurrentDirectory),
            ".unifocl-runtime",
            "global-payload",
            EmbeddedPackageFolder);
        if (CanUsePayloadPath(cwdPayload))
        {
            return cwdPayload;
        }

        var tempPayload = Path.Combine(Path.GetTempPath(), "unifocl", "global-payload", EmbeddedPackageFolder);
        if (CanUsePayloadPath(tempPayload))
        {
            return tempPayload;
        }

        // Final fallback keeps deterministic behavior even if all probes fail.
        return homePayload;
    }

    private static bool CanUsePayloadPath(string payloadPath)
    {
        try
        {
            Directory.CreateDirectory(payloadPath);
            var probePath = Path.Combine(payloadPath, ".write-probe");
            File.WriteAllText(probePath, "ok", Encoding.UTF8);
            File.Delete(probePath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string NormalizeExcludePattern(string value)
    {
        var normalized = value.Replace('\\', '/').Trim();
        return normalized.EndsWith('/') ? normalized : normalized + "/";
    }

    private static void CopyDirectory(string sourcePath, string targetPath)
    {
        Directory.CreateDirectory(targetPath);
        foreach (var dir in Directory.GetDirectories(sourcePath, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourcePath, dir);
            Directory.CreateDirectory(Path.Combine(targetPath, relative));
        }

        foreach (var file in Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourcePath, file);
            var destination = Path.Combine(targetPath, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, overwrite: true);
        }
    }

    /// <summary>
    /// Deletes the scripts and assembly definitions under <paramref name="packagePath"/> that are not in
    /// <paramref name="currentFiles"/>. Unity compiles every script in the package, so one left by another
    /// unifocl version can break the build.
    /// </summary>
    /// <remarks>Links are not followed: a package linked to a source checkout must not lose files there.</remarks>
    internal static void RemoveStaleScripts(string packagePath, IEnumerable<string> currentFiles)
    {
        if (new DirectoryInfo(packagePath).LinkTarget is not null)
        {
            return;
        }

        var current = currentFiles.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var file in Directory.GetFiles(packagePath, "*", options))
        {
            if (Path.GetExtension(file).ToLowerInvariant() is not (".cs" or ".asmdef")
                || current.Contains(Path.GetRelativePath(packagePath, file)))
            {
                continue;
            }

            File.Delete(file);
            File.Delete(file + ".meta");

            // Unity warns about the .meta of a folder that is gone, so an emptied folder takes it along.
            var folder = Path.GetDirectoryName(file)!;
            while (!folder.Equals(packagePath, StringComparison.Ordinal) && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
                File.Delete(folder + ".meta");
                folder = Path.GetDirectoryName(folder)!;
            }
        }
    }

    private static string NormalizeText(string value)
    {
        return value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Trim();
    }
}
