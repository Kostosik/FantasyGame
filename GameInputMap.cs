using Engine.Input;

namespace GameProject.Input;

internal sealed class GameInputMap
{
    public InputActionMap ActionMap { get; } = new();

    // Movement
    public InputAction MoveUp { get; } = new("MoveUp");
    public InputAction MoveDown { get; } = new("MoveDown");
    public InputAction MoveLeft { get; } = new("MoveLeft");
    public InputAction MoveRight { get; } = new("MoveRight");

    // Magic debug
    public InputAction MagicNextWord { get; } = new("MagicNextWord");
    public InputAction MagicAddWord { get; } = new("MagicAddWord");
    public InputAction MagicRemoveWord { get; } = new("MagicRemoveWord");
    public InputAction MagicReset { get; } = new("MagicReset");
    public InputAction MagicCast { get; } = new("MagicCast");

    public InputAction Interact { get; } = new("Interact");

    public GameInputMap()
    {
        Bind(Interact, "Keyboard.E");
        Bind(MoveUp, "Keyboard.W", "Keyboard.Up");
        Bind(MoveDown, "Keyboard.S", "Keyboard.Down");
        Bind(MoveLeft, "Keyboard.A", "Keyboard.Left");
        Bind(MoveRight, "Keyboard.D", "Keyboard.Right");

        Bind(MagicNextWord, "Keyboard.Tab");
        Bind(MagicAddWord, "Keyboard.Space");
        Bind(MagicRemoveWord, "Keyboard.Backspace");
        Bind(MagicReset, "Keyboard.R");
        Bind(MagicCast, "Keyboard.Enter");
    }

    private void Bind(InputAction action, params string[] paths)
    {
        foreach (var path in paths)
        {
            ActionMap.Bind(action, new InputBinding(path));
        }
    }
}