using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon.Menu;

public sealed class AttackLog : IDisposable
{
    private readonly SpriteBatch _spriteBatch;
    private readonly SpriteFont _font;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _pixel;

    public AttackLog(SpriteBatch spriteBatch, SpriteFont font, GraphicsDevice graphicsDevice)
    {
        _spriteBatch = spriteBatch;
        _font = font;
        _graphicsDevice = graphicsDevice;

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public void Draw(string text, int bottomInset = 0, int topInset = 0)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        Viewport viewport = _graphicsDevice.Viewport;
        float padding = MenuPanelRenderer.Padding;
        float panelWidth = Math.Max(1f, Math.Min(500f, viewport.Width - padding * 2f));
        float lineHeight = _font.LineSpacing + 5f;
        float maxPanelHeight = viewport.Height - bottomInset - topInset - padding * 2f;
        int maxLines = Math.Max(1, (int)((maxPanelHeight - padding * 2f) / lineHeight) - 1);
        List<string> lines = MenuPanelRenderer.WrapText(
            _font,
            text,
            panelWidth - padding * 2f);
        if (lines.Count > maxLines)
            lines = lines.GetRange(lines.Count - maxLines, maxLines);

        float panelHeight = (lines.Count + 1) * lineHeight + padding * 2f;
        var bounds = new Rectangle(
            (int)(viewport.Width - panelWidth - padding),
            (int)(viewport.Height - panelHeight - padding - bottomInset),
            (int)panelWidth,
            (int)panelHeight);
        MenuPanelRenderer.DrawPanel(_spriteBatch, _pixel, bounds);

        float y = bounds.Y + padding;
        MenuPanelRenderer.DrawText(
            _spriteBatch,
            _font,
            "Combat Log",
            new Vector2(bounds.X + padding, y),
            Color.Gold);
        y += lineHeight;

        foreach (string line in lines)
        {
            MenuPanelRenderer.DrawText(
                _spriteBatch,
                _font,
                line,
                new Vector2(bounds.X + padding, y),
                Color.White);
            y += lineHeight;
        }
    }

    public void Dispose()
    {
        _pixel.Dispose();
    }
}