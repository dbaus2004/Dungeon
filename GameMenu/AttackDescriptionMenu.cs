using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon.Menu;

public sealed class AttackDescriptionMenu : IDisposable
{
    private const float Padding = 16f;

    private readonly SpriteBatch _spriteBatch;
    private readonly SpriteFont _font;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _pixel;
    private AttackStruct _attack;

    public bool IsOpen { get; private set; }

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

    public void Draw(GameTime gameTime)
    {
        if (!IsOpen)
            return;

        Viewport viewport = _graphicsDevice.Viewport;
        float width = Math.Min(480f, viewport.Width - Padding * 2f);
        float x = Math.Max(Padding, viewport.Width - width - Padding);
        float y = Padding;
        float lineHeight = _font.LineSpacing + 5f;
        List<string> lines = BuildLines();
        float height = Math.Min(
            viewport.Height * 0.65f,
            lines.Count * lineHeight + Padding * 2f);
        var bounds = new Rectangle((int)x, (int)y, (int)width, (int)height);

        _spriteBatch.Draw(_pixel, bounds, Color.Black * 0.92f);
        DrawBorder(bounds, Color.Gold);

        float textY = y + Padding;
        foreach (string line in lines)
        {
            if (textY + lineHeight > y + height - Padding)
                break;

            Color color = line.StartsWith("Attack:", StringComparison.Ordinal)
                ? Color.Gold
                : Color.White;
            _spriteBatch.DrawString(_font, line, new Vector2(x + Padding + 1f, textY + 1f), Color.Black);
            _spriteBatch.DrawString(_font, line, new Vector2(x + Padding, textY), color);
            textY += lineHeight;
        }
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

    private void DrawBorder(Rectangle bounds, Color color)
    {
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - 2, bounds.Y, 2, bounds.Height), color);
    }

    public void Dispose()
    {
        _pixel.Dispose();
    }
}
