using Engine.Hosting.Desktop;
using Engine.Hosting.Desktop.SilkNet;
using Engine.Serialization.Content;
using Engine.Serialization.UI;
using Engine.UI.Assets;

namespace GameProject;

internal static class Program
{
    private static void Main(string[] args)
    {
        SilkNetDesktopHost.Run(
            (DesktopGameHostContext context) =>
                new GameMain(context.Runtime),
            new DesktopGameHostOptions
            {
                Title = "FantasyGame",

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
}
