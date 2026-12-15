using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon.Menu;

public sealed class AttackDescriptionMenu : IDisposable
{
    private readonly SpriteBatch _spriteBatch;
    private readonly SpriteFont _font;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _pixel;
    private AttackStruct _attack;

    public bool IsOpen { get; private set; }
    public Rectangle Bounds => GetPanelBounds();

    public AttackDescriptionMenu(
        SpriteBatch spriteBatch,
        SpriteFont font,
        GraphicsDevice graphicsDevice)
    {
        _spriteBatch = spriteBatch ?? throw new ArgumentNullException(nameof(spriteBatch));
        _font = font ?? throw new ArgumentNullException(nameof(font));
        _graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public void Show(AttackStruct attack)
    {
        _attack = attack;
        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
    }

    public bool IsCloseButton(Point point) =>
        IsOpen && MenuPanelRenderer.IsCloseButton(GetPanelBounds(), point);

    public void Draw(GameTime gameTime)
    {
        if (!IsOpen)
            return;

        Rectangle bounds = GetPanelBounds();
        float lineHeight = _font.LineSpacing + 5f;
        List<string> lines = BuildLines();
        MenuPanelRenderer.DrawPanel(_spriteBatch, _pixel, bounds);

        float textY = bounds.Y + MenuPanelRenderer.Padding;
        foreach (string line in lines)
        {
            if (textY + lineHeight > bounds.Bottom - MenuPanelRenderer.Padding)
                break;

            Color color = line.StartsWith("Attack:", StringComparison.Ordinal)
                ? Color.Gold
                : Color.White;
            MenuPanelRenderer.DrawText(
                _spriteBatch,
                _font,
                line,
                new Vector2(bounds.X + MenuPanelRenderer.Padding, textY),
                color);
            textY += lineHeight;
        }

        MenuPanelRenderer.DrawCloseButton(_spriteBatch, _pixel, _font, bounds);
    }

    private Rectangle GetPanelBounds()
    {
        Viewport viewport = _graphicsDevice.Viewport;
        float width = Math.Max(1f, Math.Min(480f, viewport.Width - MenuPanelRenderer.Padding * 2f));
        float height = Math.Min(
            viewport.Height * 0.65f,
            BuildLines().Count * (_font.LineSpacing + 5f) + MenuPanelRenderer.Padding * 2f);
        return new Rectangle(
            (int)MenuPanelRenderer.Padding,
            (int)MenuPanelRenderer.Padding,
            (int)width,
            (int)height);
    }

    private List<string> BuildLines()
    {
        var lines = new List<string>
        {
            $"Attack: {_attack.name ?? "Unnamed"}",
            $"Action point cost: {_attack.ActionPoints}",
            $"Range: {_attack.Range:0.##} tiles",
            $"To-hit modifiers: {FormatModifiers(_attack.ToHitModifiers)}",
            $"Critical modifiers: {FormatModifiers(_attack.ToCritModifiers)}",
            $"Damage modifier: {_attack.DamageModifier:+#;-#;0} (once per attack)",
            "Damage:"
        };

        DamageStruct[] damage = _attack.Damage ?? Array.Empty<DamageStruct>();
        if (damage.Length == 0)
        {
            lines.Add("  None");
        }
        else
        {
            foreach (DamageStruct entry in damage)
            {
                string modifier = entry.modifier >= 0
                    ? $"+{entry.modifier}"
                    : entry.modifier.ToString();
                lines.Add($"  {entry.damageType} {entry.damage}: {entry.diceType} {modifier}");
            }
        }

        return lines;
    }

    private static string FormatModifiers((int Modifier, string Source)[] modifiers)
    {
        if (modifiers == null || modifiers.Length == 0)
            return "None";

        var values = new List<string>(modifiers.Length);
        foreach ((int modifier, string source) in modifiers)
            values.Add($"{modifier:+#;-#;0} ({source})");
        return string.Join(", ", values);
    }

    public void Dispose()
    {
        _pixel.Dispose();
    }
}
