using System;
using System.Collections.Generic;
using System.Globalization;
using Dungeon.Objects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon.Menu;

public sealed class PlayerMenu : IDisposable
{
    private const float Margin = 12f;
    private const float Gap = 8f;
    private const float PreferredButtonSize = 64f;
    private const float ShortcutLabelGap = 2f;
    private const float EndTurnButtonWidth = 160f;
    private const float EndTurnButtonHeight = 44f;

    private readonly PlayerChar _playerCharacter;
    private readonly SpriteBatch _spriteBatch;
    private readonly SpriteFont _font;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _pixel;
    private readonly Texture2D _noTexture;

    public PlayerMenu(
        PlayerChar playerCharacter,
        SpriteBatch spriteBatch,
        SpriteFont font,
        GraphicsDevice graphicsDevice,
        ContentManager content)
    {
        _playerCharacter = playerCharacter ?? throw new ArgumentNullException(nameof(playerCharacter));
        _spriteBatch = spriteBatch ?? throw new ArgumentNullException(nameof(spriteBatch));
        _font = font ?? throw new ArgumentNullException(nameof(font));
        _graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));
        ArgumentNullException.ThrowIfNull(content);

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _noTexture = content.Load<Texture2D>("Textures/NoTexture");
    }

    public bool Contains(Point point)
    {
        Rectangle bounds = GetMenuBounds();
        return bounds.Contains(point);
    }

    public int Height => GetMenuBounds().Height;

    public bool IsEndTurnButton(Point point) => GetEndTurnBounds().Contains(point);

    public bool IsMoveButton(Point point) => GetActionBounds(0).Contains(point);

    public bool TryGetAttackIndex(Point point, out int attackIndex)
    {
        AttackStruct[] attacks = _playerCharacter.Attacks ?? Array.Empty<AttackStruct>();
        for (int i = 0; i < attacks.Length; i++)
        {
            if (GetActionBounds(i + 1).Contains(point))
            {
                attackIndex = i;
                return true;
            }
        }

        attackIndex = -1;
        return false;
    }

    public void Draw(
        GameTime gameTime,
        Entity player,
        int? selectedAttackIndex,
        AttackStruct? selectedAttack,
        bool movementMode)
    {
        ArgumentNullException.ThrowIfNull(player);

        Rectangle menuBounds = GetMenuBounds();
        _spriteBatch.Draw(_pixel, menuBounds, Color.Black * 0.88f);

        float x = Margin + 4f;
        float y = menuBounds.Top + 10f;
        DrawText($"Health: {player.HP}/{player.MaxHP}", x, y, Color.White);
        y += _font.LineSpacing + 4f;
        DrawText(
            $"Current action points: {_playerCharacter.ActionPointsCurrent}",
            x,
            y,
            Color.White);
        y += _font.LineSpacing + 4f;
        DrawText(
            $"Max action points: {_playerCharacter.ActionPointsTotal}",
            x,
            y,
            Color.White);
        y += _font.LineSpacing + 4f;
        DrawText(
            $"Current speed: {FormatSpeed(_playerCharacter.CurrentSpeed)}",
            x,
            y,
            Color.White);
        y += _font.LineSpacing + 4f;
        DrawText(
            $"Max speed: {FormatSpeed(_playerCharacter.MaxSpeed)}",
            x,
            y,
            Color.White);

        AttackStruct[] attacks = _playerCharacter.Attacks ?? Array.Empty<AttackStruct>();
        for (int actionIndex = 0; actionIndex < GetActionCount(); actionIndex++)
        {
            bool isMoveButton = actionIndex == 0;
            int attackIndex = actionIndex - 1;
            Rectangle bounds = GetActionBounds(actionIndex);
            AttackStruct attack = isMoveButton ? default : attacks[attackIndex];
            bool canAfford = isMoveButton
                || (attack.ActionPoints <= _playerCharacter.ActionPointsCurrent
                    && attack.ActionPoints >= 0);
            bool isSelected = isMoveButton
                ? movementMode
                : selectedAttackIndex == attackIndex;
            string label = isMoveButton ? "Move" : attack.name ?? "Attack";
            string shortcut = isMoveButton ? "C" : GetAttackShortcut(attackIndex);
            Color tint = canAfford ? Color.White : Color.Gray;

            _spriteBatch.Draw(_noTexture, bounds, tint);
            if (isSelected)
                _spriteBatch.Draw(_pixel, bounds, Color.LimeGreen * 0.3f);

            DrawBorder(bounds, isSelected ? Color.LimeGreen : Color.LightGray);
            DrawButtonLabel(label, bounds, canAfford, hasFooter: !isMoveButton);
            if (!isMoveButton)
            {
                DrawText(
                    $"AP {attack.ActionPoints}",
                    bounds.X + 2f,
                    bounds.Bottom - _font.LineSpacing - 3f,
                    canAfford ? Color.White : Color.Red);
            }

            float shortcutWidth = _font.MeasureString(shortcut).X;
            DrawText(
                shortcut,
                bounds.Center.X - shortcutWidth / 2f,
                bounds.Bottom + ShortcutLabelGap,
                Color.White);
        }

        Rectangle endTurnBounds = GetEndTurnBounds();
        _spriteBatch.Draw(_pixel, endTurnBounds, Color.DarkSlateGray);
        DrawBorder(endTurnBounds, Color.Gold);
        string endTurnLabel = "End Turn (Space)";
        Vector2 labelSize = _font.MeasureString(endTurnLabel);
        _spriteBatch.DrawString(
            _font,
            endTurnLabel,
            new Vector2(
                endTurnBounds.Center.X - labelSize.X / 2f + 1f,
                endTurnBounds.Center.Y - labelSize.Y / 2f + 1f),
            Color.Black);
        _spriteBatch.DrawString(
            _font,
            endTurnLabel,
            new Vector2(
                endTurnBounds.Center.X - labelSize.X / 2f,
                endTurnBounds.Center.Y - labelSize.Y / 2f),
            Color.White);

        if (selectedAttack.HasValue)
        {
            DrawText(
                $"Attack mode: {selectedAttack.Value.name} - left click target, right click cancel",
                x,
                menuBounds.Top - _font.LineSpacing - 4f,
                Color.LimeGreen);
        }
        else if (movementMode)
        {
            DrawText(
                "Movement mode: click a highlighted tile, right click cancel",
                x,
                menuBounds.Top - _font.LineSpacing - 4f,
                Color.LightGreen);
        }
    }

    private Rectangle GetMenuBounds()
    {
        Viewport viewport = _graphicsDevice.Viewport;
        int rows = GetActionRows(viewport.Width);
        int maxHeight = Math.Max(1, viewport.Height / 2);
        int rowHeight = (int)(PreferredButtonSize + _font.LineSpacing + ShortcutLabelGap + Gap);
        int height = Math.Min(
            maxHeight,
            Math.Max(132, (int)(rows * rowHeight + Margin * 2f)));
        return new Rectangle(0, viewport.Height - height, viewport.Width, height);
    }

    private Rectangle GetActionBounds(int actionIndex)
    {
        Viewport viewport = _graphicsDevice.Viewport;
        Rectangle menuBounds = GetMenuBounds();
        int statsWidth = GetStatsWidth(viewport.Width);
        int columns = GetActionColumns(viewport.Width);
        int rows = GetActionRows(viewport.Width);
        float buttonSize = Math.Min(
            PreferredButtonSize,
            Math.Max(
                24f,
                (menuBounds.Height - Margin * 2f - rows * Gap) / rows
                    - _font.LineSpacing
                    - ShortcutLabelGap));

        int column = actionIndex % columns;
        int row = actionIndex / columns;
        int x = statsWidth + (int)(Margin * 2f) + (int)(column * (buttonSize + Gap));
        float rowHeight = buttonSize + _font.LineSpacing + ShortcutLabelGap + Gap;
        int y = menuBounds.Top + (int)Margin + (int)(row * rowHeight);
        return new Rectangle(x, y, (int)buttonSize, (int)buttonSize);
    }

    private int GetActionCount() => (_playerCharacter.Attacks?.Length ?? 0) + 1;

    private int GetActionColumns(int viewportWidth)
    {
        int availableWidth = GetAttackAreaWidth(
            viewportWidth,
            GetStatsWidth(viewportWidth));
        return Math.Max(1, (int)((availableWidth + Gap) / (PreferredButtonSize + Gap)));
    }

    private int GetActionRows(int viewportWidth) =>
        Math.Max(
            1,
            (int)Math.Ceiling(GetActionCount() / (double)GetActionColumns(viewportWidth)));

    private int GetStatsWidth(int viewportWidth) =>
        Math.Min(260, Math.Max(170, viewportWidth / 4));

    private static string GetAttackShortcut(int attackIndex) =>
        attackIndex switch
        {
            0 => "1",
            1 => "2",
            _ => string.Empty
        };

    private Rectangle GetEndTurnBounds()
    {
        Viewport viewport = _graphicsDevice.Viewport;
        Rectangle menuBounds = GetMenuBounds();
        int width = Math.Min((int)EndTurnButtonWidth, viewport.Width);
        int height = Math.Min((int)EndTurnButtonHeight, menuBounds.Height);
        return new Rectangle(
            Math.Max(0, viewport.Width - (int)Margin - width),
            menuBounds.Top + (menuBounds.Height - height) / 2,
            width,
            height);
    }

    private static int GetAttackAreaWidth(int viewportWidth, int statsWidth) =>
        Math.Max(
            1,
            viewportWidth
                - statsWidth
                - (int)(Margin * 3f)
                - (int)EndTurnButtonWidth
                - (int)Gap);

    private void DrawButtonLabel(
        string text,
        Rectangle bounds,
        bool canAfford,
        bool hasFooter)
    {
        string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lines = new List<string>();
        string line = string.Empty;
        float maxWidth = bounds.Width - 8f;

        foreach (string word in words)
        {
            string candidate = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && _font.MeasureString(candidate).X > maxWidth)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = candidate;
            }
        }

        if (line.Length > 0)
            lines.Add(line);

        float lineHeight = _font.LineSpacing;
        float footerHeight = hasFooter ? lineHeight : 0f;
        int maxLines = Math.Max(
            1,
            (int)((bounds.Height - footerHeight - 8f) / lineHeight));
        if (lines.Count > maxLines)
        {
            lines.RemoveRange(maxLines, lines.Count - maxLines);
            lines[lines.Count - 1] += "...";
        }

        float availableLabelHeight = bounds.Height - footerHeight - 8f;
        float totalHeight = Math.Min(lines.Count * lineHeight, availableLabelHeight);
        float y = bounds.Y + (availableLabelHeight - totalHeight) / 2f + 4f;
        Color color = canAfford ? Color.White : Color.LightGray;
        foreach (string labelLine in lines)
        {
            float x = bounds.X + (bounds.Width - _font.MeasureString(labelLine).X) / 2f;
            _spriteBatch.DrawString(_font, labelLine, new Vector2(x + 1f, y + 1f), Color.Black);
            _spriteBatch.DrawString(_font, labelLine, new Vector2(x, y), color);
            y += lineHeight;
        }
    }

    private void DrawBorder(Rectangle bounds, Color color)
    {
        MenuPanelRenderer.DrawBorder(_spriteBatch, _pixel, bounds, color);
    }

    private void DrawText(string text, float x, float y, Color color)
    {
        MenuPanelRenderer.DrawText(_spriteBatch, _font, text, new Vector2(x, y), color);
    }

    private static string FormatSpeed(double speed) =>
        speed.ToString("0.##", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        _pixel.Dispose();
    }
}