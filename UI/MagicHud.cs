using Engine.Core.Math;
using Engine.Graphics.Commands;
using Engine.UI.Controls;
using Engine.UI.Layout;
using GameProject.Magic;

namespace GameProject.UI;

internal sealed class MagicHud : UiPanel
{
    private readonly UiLabel _spellLabel;
    private readonly UiLabel _availableWordsLabel;
    private readonly UiLabel _manaLabel;
    private readonly UiLabel _statusLabel;
    private readonly UiProgressBar _manaBar;
    private readonly UiStackPanel _wordButtonsPanel;
    private readonly UiButton _undoButton;
    private readonly UiButton _resetButton;
    private readonly UiButton _castButton;
    private readonly UiLabel _manaCostLabel;

    public event Action<MagicWordId>? WordSelected;
    public event Action? UndoRequested;
    public event Action? ResetRequested;
    public event Action? CastRequested;

    public UiButton? FirstAvailableControl
    {
        get
        {
            if (_wordButtonsPanel.Children.FirstOrDefault()
                is UiButton wordButton)
            {
                return wordButton;
            }

            if (_castButton.Enabled)
                return _castButton;

            if (_undoButton.Enabled)
                return _undoButton;

            if (_resetButton.Enabled)
                return _resetButton;

            return null;
        }
    }


    private static readonly UiColor PrimaryText =
        new(235, 240, 248);

    private static readonly UiColor SecondaryText =
        new(155, 170, 190);

    public MagicHud()
    {
        LayoutMode = UiLayoutMode.Anchor;
        Anchor = UiAnchor.BottomCenter;

        Offset = new Vector2(0.0f, -16.0f);

        Width = 1120.0f;
        Height = 250.0f;

        Padding = new UiThickness(16.0f);

        Background = new UiColor(18, 22, 30, 235);

        var layout = new UiStackPanel
        {
            Orientation = UiOrientation.Vertical,
            Spacing = 5.0f
        };

        layout.AddChild(new UiLabel("МАГИЯ")
        {
            FontSize = 13.0f,
            Height = 18.0f,
            Color = SecondaryText
        });

        _spellLabel = new UiLabel("Выберите форму")
        {
            FontSize = 22.0f,
            Height = 30.0f,
            Color = PrimaryText
        };

        layout.AddChild(_spellLabel);

        _availableWordsLabel =
            new UiLabel("ДОСТУПНЫЕ СЛОВА")
            {
                FontSize = 13.0f,
                Height = 20.0f,
                Color = SecondaryText
            };

        layout.AddChild(_availableWordsLabel);

        _wordButtonsPanel = new UiStackPanel
        {
            Orientation = UiOrientation.Horizontal,
            Spacing = 8.0f,
            Height = 38.0f
        };

        layout.AddChild(_wordButtonsPanel);

        var manaRow = new UiStackPanel
        {
            Orientation = UiOrientation.Horizontal,
            Spacing = 10.0f
        };

        manaRow.AddChild(new UiLabel("МАНА")
        {
            Width = 65.0f,
            Height = 20.0f,
            FontSize = 14.0f,
            Color = SecondaryText
        });

        _manaBar = new UiProgressBar
        {
            Width = 260.0f,
            Height = 16.0f,
            Fill = new UiColor(75, 155, 215)
        };

        manaRow.AddChild(_manaBar);

        _manaLabel = new UiLabel("30 / 30")
        {
            Width = 90.0f,
            Height = 20.0f,
            FontSize = 14.0f,
            Color = PrimaryText
        };

        manaRow.AddChild(_manaLabel);

        _manaCostLabel = new UiLabel("Стоимость: —")
        {
            Width = 160.0f,
            Height = 20.0f,
            FontSize = 14.0f,
            Color = SecondaryText
        };

        manaRow.AddChild(_manaCostLabel);

        layout.AddChild(manaRow);

        _statusLabel = new UiLabel(
            "Составьте заклинание из слов")
        {
            FontSize = 13.0f,
            Height = 20.0f,
            Color = SecondaryText
        };

        layout.AddChild(_statusLabel);

        var actionsRow = new UiStackPanel
        {
            Orientation = UiOrientation.Horizontal,
            Spacing = 8.0f
        };

        _undoButton = new UiButton("Убрать слово")
        {
            Width = 120.0f,
            Height = 38.0f,
            FontSize = 14.0f
        };

        _undoButton.Clicked += () =>
            UndoRequested?.Invoke();

        _resetButton = new UiButton("Сбросить")
        {
            Width = 110.0f,
            Height = 38.0f,
            FontSize = 14.0f
        };

        _resetButton.Clicked += () =>
            ResetRequested?.Invoke();

        _castButton = new UiButton("Применить")
        {
            Width = 150.0f,
            Height = 38.0f,
            FontSize = 14.0f
        };

        _castButton.Clicked += () =>
            CastRequested?.Invoke();

        actionsRow.AddChild(_undoButton);
        actionsRow.AddChild(_resetButton);
        actionsRow.AddChild(_castButton);

        layout.AddChild(actionsRow);

        AddChild(layout);
    }

    public void SetAvailableWords(
    IReadOnlyList<MagicWordDefinition> words)
    {
        _wordButtonsPanel.ClearChildren();

        foreach (var word in words)
        {
            var button = new UiButton(word.DisplayName)
            {
                Width = 170.0f,
                Height = 38.0f,
                FontSize = 14.0f
            };

            button.Clicked += () =>
                WordSelected?.Invoke(word.Id);

            _wordButtonsPanel.AddChild(button);
        }
    }

    public void SetCommandState(
        bool canUndo,
        bool canCast)
    {
        _undoButton.Enabled = canUndo;
        _resetButton.Enabled = canUndo;
        _castButton.Enabled = canCast;
    }

    public void SetManaCost(int? cost)
    {
        _manaCostLabel.Text = cost.HasValue
            ? $"Стоимость: {cost.Value}"
            : "Стоимость: —";
    }

    public void SetSpellText(string text)
    {
        _spellLabel.Text = text;
    }

    public void SetMana(int current, int maximum)
    {
        _manaLabel.Text = $"{current} / {maximum}";

        _manaBar.Value = maximum > 0
            ? Math.Clamp(current / (float)maximum, 0.0f, 1.0f)
            : 0.0f;
    }

    public void SetStatus(string text)
    {
        _statusLabel.Text = text;
    }
}