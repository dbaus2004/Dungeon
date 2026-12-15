using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon.Menu;

internal static class MenuPanelRenderer
{
    public const float Padding = 16f;
    private const int CloseButtonSize = 28;

    public static void DrawPanel(SpriteBatch spriteBatch, Texture2D pixel, Rectangle bounds)
    {
        spriteBatch.Draw(pixel, bounds, Color.Black * 0.92f);
        DrawBorder(spriteBatch, pixel, bounds, Color.Gold);
    }

    public static void DrawBorder(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle bounds,
        Color color,
        int thickness = 2)
    {
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        spriteBatch.Draw(pixel, new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }

    public static void DrawText(
        SpriteBatch spriteBatch,
        SpriteFont font,
        string text,
        Vector2 position,
        Color color)
    {
        spriteBatch.DrawString(font, text, position + Vector2.One, Color.Black);
        spriteBatch.DrawString(font, text, position, color);
    }

    public static void DrawCenteredText(
        SpriteBatch spriteBatch,
        SpriteFont font,
        string text,
        float centerX,
        float centerY,
        Color color,
        float scale = 1f)
    {
        Vector2 size = font.MeasureString(text) * scale;
        Vector2 position = new(centerX - size.X / 2f, centerY - size.Y / 2f);
        spriteBatch.DrawString(
            font,
            text,
            position + Vector2.One,
            Color.Black,
            0f,
            Vector2.Zero,
            scale,
            SpriteEffects.None,
            0f);
        spriteBatch.DrawString(
            font,
            text,
            position,
            color,
            0f,
            Vector2.Zero,
            scale,
            SpriteEffects.None,
            0f);
    }

    public static bool IsCloseButton(Rectangle panelBounds, Point point) =>
        GetCloseButtonBounds(panelBounds).Contains(point);

    public static void DrawCloseButton(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle panelBounds)
    {
        Rectangle bounds = GetCloseButtonBounds(panelBounds);
        spriteBatch.Draw(pixel, bounds, Color.DarkSlateGray);
        DrawBorder(spriteBatch, pixel, bounds, Color.Gold);

        Vector2 labelSize = font.MeasureString("X");
        DrawText(
            spriteBatch,
            font,
            "X",
            new Vector2(
                bounds.Center.X - labelSize.X / 2f,
                bounds.Center.Y - labelSize.Y / 2f),
            Color.White);
    }

    private static Rectangle GetCloseButtonBounds(Rectangle panelBounds) =>
        new(
            panelBounds.Right - (int)Padding - CloseButtonSize,
            panelBounds.Y + (int)Padding,
            CloseButtonSize,
            CloseButtonSize);

    public static List<string> WrapText(SpriteFont font, string text, float maxWidth)
    {
        var lines = new List<string>();
        foreach (string paragraph in text.Replace("\r", string.Empty).Split('\n'))
        {
            string line = string.Empty;
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length > 0 && font.MeasureString(candidate).X > maxWidth)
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
            else if (paragraph.Length == 0)
                lines.Add(string.Empty);
        }

        return lines;
    }
}
