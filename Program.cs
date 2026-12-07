
using Engine.Hosting.Desktop;
using Engine.Hosting.Desktop.SilkNet;
using Engine.Input;
using Engine.Serialization.Content;
using Engine.Serialization.UI;
using Engine.UI.Assets;

namespace GameProject;

internal static class Program
{
    private static void Main(string[] args)
    {
        var inputActions = new InputActionMap();

        var moveUp = new InputAction("MoveUp");
        var moveDown = new InputAction("MoveDown");
        var moveLeft = new InputAction("MoveLeft");
        var moveRight = new InputAction("MoveRight");

        Bind(inputActions, moveUp,
            "Keyboard.W",
            "Keyboard.Up");

        Bind(inputActions, moveDown,
            "Keyboard.S",
            "Keyboard.Down");

        Bind(inputActions, moveLeft,
            "Keyboard.A",
            "Keyboard.Left");

        Bind(inputActions, moveRight,
            "Keyboard.D",
            "Keyboard.Right");

        SilkNetDesktopHost.Run(
            context => new GameMain(
                context.Runtime,
                moveUp,
                moveDown,
                moveLeft,
                moveRight),

            new DesktopGameHostOptions
            {
                Title = "FantasyGame",
                Width = 1280,
                Height = 720,
                InputActions = inputActions,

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
