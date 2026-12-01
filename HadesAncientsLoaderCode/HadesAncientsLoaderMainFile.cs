using System.Reflection;
using System.Runtime.Loader;
using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace HadesAncientsLoader.HadesAncientsLoaderCode;

[ModInitializer(nameof(Initialize))]
public partial class HadesAncientsLoaderMainFile : Node
{
    private const string ModId = "HadesAncients";
    private const string SubModId = "HadesAncientsMod";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } =
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        var loaderPath = Path.GetDirectoryName(typeof(HadesAncientsLoaderMainFile).Assembly.Location);

        if (loaderPath == null)
        {
            Logger.Warn($"Failed to determine the path of the {ModId} loader mod.");
            return;
        }

        var submodPath = LoadVersions.GetSelectedSubmodPath(ModId, Path.Combine(loaderPath, "../"));
        if (submodPath != null)
        {
            InitializeSubmod(submodPath);
        }
    }

    private static void InitializeSubmod(string submodPath)
    {
        try
        {
            var pckPath = Path.Combine(submodPath, $"{SubModId}.pck");
            if (File.Exists(pckPath))
            {
                if (!ProjectSettings.LoadResourcePack(pckPath))
                {
                    Logger.Error($"Godot errored while loading {SubModId}'s resource pack at '{pckPath}'.");
                }
            }
            else
            {
                Logger.Error($"{SubModId}.pck not found at '{pckPath}' - its assets will not be available.");
            }

            var dllPath = Path.Combine(submodPath, $"{SubModId}.dll");
            if (!File.Exists(dllPath))
            {
                Logger.Error($"{SubModId}.dll not found at '{dllPath}' - internal submod will not be loaded.");
                return;
            }

            var loadContext = AssemblyLoadContext.GetLoadContext(typeof(HadesAncientsLoaderMainFile).Assembly);
            var assembly = loadContext != null
                ? loadContext.LoadFromAssemblyPath(dllPath)
                : Assembly.LoadFrom(dllPath);

            ModManager.AssociateAssemblyWithMod(ModId, assembly);

            var initializerTypes = assembly.GetTypes()
                .Where(type => type.GetCustomAttribute<ModInitializerAttribute>() != null)
                .ToList();
            if (initializerTypes.Count == 0)
            {
                Logger.Error($"Loaded {SubModId}.dll but found no type with {nameof(ModInitializerAttribute)}.");
                return;
            }

            foreach (var initializerType in initializerTypes)
            {
                ModManager.CallModInitializer(initializerType);
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to initialize the internal {SubModId} submod:\n{ex}");
        }
    }
}