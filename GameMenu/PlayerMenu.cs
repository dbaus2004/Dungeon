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

    public bool TryGetAttackIndex(Point point, out int attackIndex)
    {
        AttackStruct[] attacks = _playerCharacter.Attacks ?? Array.Empty<AttackStruct>();
        for (int i = 0; i < attacks.Length; i++)
        {
            if (GetAttackBounds(i, attacks.Length).Contains(point))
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
        for (int i = 0; i < attacks.Length; i++)
        {
            Rectangle bounds = GetAttackBounds(i, attacks.Length);
            AttackStruct attack = attacks[i];
            bool canAfford = attack.ActionPoints <= _playerCharacter.ActionPointsCurrent
                && attack.ActionPoints >= 0;
            Color tint = canAfford ? Color.White : Color.Gray;

            _spriteBatch.Draw(_noTexture, bounds, tint);
            if (selectedAttackIndex == i)
                _spriteBatch.Draw(_pixel, bounds, Color.Gold * 0.28f);

            DrawBorder(bounds, selectedAttackIndex == i ? Color.Gold : Color.LightGray);
            DrawButtonLabel(attack.name ?? "Attack", bounds, canAfford);
            DrawText(
                $"AP {attack.ActionPoints}",
                bounds.X + 2f,
                bounds.Bottom - _font.LineSpacing - 3f,
                canAfford ? Color.White : Color.Red);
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
                Color.Gold);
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
        int attackCount = _playerCharacter.Attacks?.Length ?? 0;
        int statsWidth = Math.Min(260, Math.Max(170, viewport.Width / 4));
        int availableWidth = GetAttackAreaWidth(viewport.Width, statsWidth);
        int columns = Math.Max(1, (int)((availableWidth + Gap) / (PreferredButtonSize + Gap)));
        int rows = Math.Max(1, (int)Math.Ceiling(attackCount / (double)columns));
        int maxHeight = Math.Max(1, viewport.Height / 2);
        int height = Math.Min(maxHeight, Math.Max(132, (int)(rows * (PreferredButtonSize + Gap) + Margin * 2f)));
        return new Rectangle(0, viewport.Height - height, viewport.Width, height);
    }

    private Rectangle GetAttackBounds(int attackIndex, int attackCount)
    {
        Viewport viewport = _graphicsDevice.Viewport;
        Rectangle menuBounds = GetMenuBounds();
        int statsWidth = Math.Min(260, Math.Max(170, viewport.Width / 4));
        int availableWidth = GetAttackAreaWidth(viewport.Width, statsWidth);
        int columns = Math.Max(1, (int)((availableWidth + Gap) / (PreferredButtonSize + Gap)));
        int rows = Math.Max(1, (int)Math.Ceiling(attackCount / (double)columns));
        float buttonSize = Math.Min(
            PreferredButtonSize,
            Math.Max(24f, (menuBounds.Height - Margin * 2f - (rows - 1) * Gap) / rows));

        int column = attackIndex % columns;
        int row = attackIndex / columns;
        int x = statsWidth + (int)(Margin * 2f) + (int)(column * (buttonSize + Gap));
        int y = menuBounds.Top + (int)Margin + (int)(row * (buttonSize + Gap));
        return new Rectangle(x, y, (int)buttonSize, (int)buttonSize);
    }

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

    private void DrawButtonLabel(string text, Rectangle bounds, bool canAfford)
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
        int maxLines = Math.Max(1, (int)((bounds.Height - lineHeight - 8f) / lineHeight));
        if (lines.Count > maxLines)
        {
            lines.RemoveRange(maxLines, lines.Count - maxLines);
            lines[lines.Count - 1] += "...";
        }

        float availableLabelHeight = bounds.Height - lineHeight - 8f;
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
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - 2, bounds.Y, 2, bounds.Height), color);
    }

    private void DrawText(string text, float x, float y, Color color)
    {
        _spriteBatch.DrawString(_font, text, new Vector2(x + 1f, y + 1f), Color.Black);
        _spriteBatch.DrawString(_font, text, new Vector2(x, y), color);
    }

    private static string FormatSpeed(double speed) =>
        speed.ToString("0.##", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        _pixel.Dispose();
    }
}