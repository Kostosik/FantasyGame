using Engine.Core.Math;
using Engine.Graphics.Commands;
using Engine.Graphics.DebugGraphics;
using Engine.Runtime;

namespace GameProject;

internal sealed class GameMain : EngineGame
{
    public GameMain(EngineRuntime runtime)
        : base(runtime)
    {
    }

    protected override void OnInitialize()
    {
        Console.WriteLine(
            "VibeEngine2 game initialized.");
    }

    protected override void OnRender(
        double interpolationAlpha)
    {
        Runtime.Services.Graphics.Submit(
            new DrawDebugTextCommand(
                "VibeEngine2 game is running",
                new Vector2(24.0f, 24.0f),
                DebugColor.White,
                2.0f,
                DebugRenderSpace.Screen));
    }

    protected override void OnShutdown()
    {
        Console.WriteLine(
            "VibeEngine2 game stopped.");
    }
}
