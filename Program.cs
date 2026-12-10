
using Engine.Core.Time;
using Engine.Hosting.Desktop;
using Engine.Hosting.Desktop.SilkNet;
using Engine.Input;
using Engine.Runtime;
using Engine.Serialization.Content;
using Engine.Serialization.UI;
using Engine.UI.Assets;
using GameProject.Input;

namespace GameProject;

internal static class Program
{
    private static void Main(string[] args)
    {
        var input = new GameInputMap();


        SilkNetDesktopHost.Run(
            context => new GameMain(context, input),

            new DesktopGameHostOptions
            {
                Title = "FantasyGame",
                Width = 1280,
                Height = 720,
                InputActions = input.ActionMap,

                RuntimeOptions = new EngineRuntimeOptions
                {
                    SimulationRate = new SimulationRate(60)
                },

                ConfigureContentLoaders = loaders =>
                {
                    loaders.Register(
                        new BinaryContentLoader<UiAsset>(
                            new UiAssetSerializer(),
                            asset => asset.Extension.Equals(
                                ".ui",
                                StringComparison.OrdinalIgnoreCase)));
                }
            });
    }

    private static void Bind(
        InputActionMap map,
        InputAction action,
        params string[] paths)
    {
        foreach (var path in paths)
        {
            map.Bind(
                action,
                new InputBinding(path));
        }
    }
}
