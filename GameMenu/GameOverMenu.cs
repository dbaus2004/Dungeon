using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon.Menu;

public sealed class GameOverMenu : IDisposable
{
    private const int ButtonHeight = 52;

    private readonly SpriteBatch _spriteBatch;
    private readonly SpriteFont _font;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _pixel;
    private bool _hasWon;

    public bool IsOpen { get; private set; }

    public GameOverMenu(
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

    public void Show(bool hasWon)
    {
        _hasWon = hasWon;
        IsOpen = true;
    }

    public bool HandlesBackToMainMenuClick(Point point) =>
        IsOpen && GetBackButtonBounds().Contains(point);

    public void Draw()
    {
        if (!IsOpen)
            return;

        Viewport viewport = _graphicsDevice.Viewport;
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, viewport.Width, viewport.Height),
            Color.Black * 0.66f);

        DrawCenteredText(
            _hasWon ? "Victory!" : "Game Over",
            viewport.Width / 2f,
            viewport.Height * 0.28f,
            Color.Gold,
            1.5f);
        DrawCenteredText(
            _hasWon
                ? "All evil wizards defeated!"
                : "Your wizard was defeated.",
            viewport.Width / 2f,
            viewport.Height * 0.4f,
            Color.White,
            1f);

        DrawButton(GetBackButtonBounds(), "Back to Main Menu");
    }

    private Rectangle GetBackButtonBounds()
    {
        Viewport viewport = _graphicsDevice.Viewport;
        int width = Math.Min(420, Math.Max(180, viewport.Width - 48));
        int top = (int)(viewport.Height * 0.53f - ButtonHeight / 2f);
        return new Rectangle(
            (viewport.Width - width) / 2,
            top,
            width,
            ButtonHeight);
    }

    private void DrawButton(Rectangle bounds, string label)
    {
        _spriteBatch.Draw(_pixel, bounds, Color.DarkSlateGray);
        MenuPanelRenderer.DrawBorder(_spriteBatch, _pixel, bounds, Color.Gold);
        DrawCenteredText(
            label,
            bounds.Center.X,
            bounds.Center.Y,
            Color.White,
            1f);
    }

    private void DrawCenteredText(
        string text,
        float centerX,
        float centerY,
        Color color,
        float scale) =>
        MenuPanelRenderer.DrawCenteredText(
            _spriteBatch,
            _font,
            text,
            centerX,
            centerY,
            color,
            scale);

    public void Dispose() => _pixel.Dispose();
}
