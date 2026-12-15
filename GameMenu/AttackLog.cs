using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon.Menu;

public sealed class AttackLog : IDisposable
{
    private const int MaximumEntries = 100;
    private const int LinesPerWheelNotch = 3;
    private const int WheelUnitsPerNotch = 120;
    private const int ScrollbarWidth = 6;
    private const int ScrollbarGutter = 16;
    private const int MinimumThumbHeight = 18;

    private readonly SpriteBatch _spriteBatch;
    private readonly SpriteFont _font;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _pixel;
    private readonly List<string> _entries = new();
    private Rectangle _bounds;
    private Rectangle _scrollbarTrackBounds;
    private Rectangle _scrollbarThumbBounds;
    private int _scrollOffset;
    private int _maximumScrollOffset;
    private int _wheelRemainder;
    private bool _isDraggingScrollbar;
    private float _scrollbarDragOffset;

    private readonly record struct DisplayLine(string Text, Color Color);

    public AttackLog(SpriteBatch spriteBatch, SpriteFont font, GraphicsDevice graphicsDevice)
    {
        _spriteBatch = spriteBatch ?? throw new ArgumentNullException(nameof(spriteBatch));
        _font = font ?? throw new ArgumentNullException(nameof(font));
        _graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public void AddEntry(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        _entries.Add(text.Trim());
        if (_entries.Count > MaximumEntries)
            _entries.RemoveAt(0);

        _scrollOffset = 0;
        _wheelRemainder = 0;
    }

    public void Scroll(Point mousePosition, int wheelDelta)
    {
        if (wheelDelta == 0 || !_bounds.Contains(mousePosition))
            return;

        _wheelRemainder += wheelDelta;
        int notches = _wheelRemainder / WheelUnitsPerNotch;
        if (notches == 0)
            return;

        _wheelRemainder -= notches * WheelUnitsPerNotch;
        _scrollOffset = Math.Clamp(
            _scrollOffset + notches * LinesPerWheelNotch,
            0,
            _maximumScrollOffset);
    }

    public bool Contains(Point mousePosition) => _bounds.Contains(mousePosition);

    public void HandleMouseInput(
        Point mousePosition,
        bool leftButtonPressed,
        bool newLeftButtonPress)
    {
        if (newLeftButtonPress && _scrollbarTrackBounds.Contains(mousePosition))
        {
            _isDraggingScrollbar = true;
            _scrollbarDragOffset = _scrollbarThumbBounds.Contains(mousePosition)
                ? mousePosition.Y - _scrollbarThumbBounds.Y
                : _scrollbarThumbBounds.Height / 2f;
            UpdateScrollFromPointer(mousePosition.Y);
            return;
        }

        if (_isDraggingScrollbar)
        {
            if (leftButtonPressed)
                UpdateScrollFromPointer(mousePosition.Y);
            else
                _isDraggingScrollbar = false;
        }
    }

    public void Draw(int bottomInset = 0, int topInset = 0)
    {
        if (_entries.Count == 0)
            return;

        Viewport viewport = _graphicsDevice.Viewport;
        float padding = MenuPanelRenderer.Padding;
        float panelWidth = Math.Max(1f, Math.Min(500f, viewport.Width - padding * 2f));
        float lineHeight = _font.LineSpacing + 5f;
        int maxPanelHeight = Math.Max(
            1,
            viewport.Height - bottomInset - topInset - (int)(padding * 2f));
        int maxVisibleLines = Math.Max(
            1,
            (int)((maxPanelHeight - padding * 2f) / lineHeight) - 1);
        List<DisplayLine> lines = BuildLines(
            panelWidth - padding * 2f - ScrollbarGutter);

        _maximumScrollOffset = Math.Max(0, lines.Count - maxVisibleLines);
        _scrollOffset = Math.Clamp(_scrollOffset, 0, _maximumScrollOffset);
        int endIndex = lines.Count - _scrollOffset;
        int startIndex = Math.Max(0, endIndex - maxVisibleLines);

        int visibleLineCount = endIndex - startIndex;
        int panelHeight = Math.Min(
            maxPanelHeight,
            (int)Math.Ceiling((visibleLineCount + 1) * lineHeight + padding * 2f));
        _bounds = new Rectangle(
            (int)(viewport.Width - panelWidth - padding),
            viewport.Height - panelHeight - (int)padding - bottomInset,
            (int)panelWidth,
            panelHeight);
        _scrollbarTrackBounds = Rectangle.Empty;
        _scrollbarThumbBounds = Rectangle.Empty;
        MenuPanelRenderer.DrawPanel(_spriteBatch, _pixel, _bounds);

        float y = _bounds.Y + padding;
        MenuPanelRenderer.DrawText(
            _spriteBatch,
            _font,
            "Combat Log (wheel or scrollbar)",
            new Vector2(_bounds.X + padding, y),
            Color.Gold);
        y += lineHeight;

        for (int i = startIndex; i < endIndex; i++)
        {
            DisplayLine line = lines[i];
            if (line.Text.Length > 0)
            {
                MenuPanelRenderer.DrawText(
                    _spriteBatch,
                    _font,
                    line.Text,
                    new Vector2(_bounds.X + padding, y),
                    line.Color);
            }

            y += lineHeight;
        }

        DrawScrollbar(visibleLineCount, lines.Count, padding, lineHeight);
    }

    private void DrawScrollbar(
        int visibleLineCount,
        int totalLineCount,
        float padding,
        float lineHeight)
    {
        if (_maximumScrollOffset == 0)
            return;

        int trackTop = _bounds.Y + (int)Math.Ceiling(padding + lineHeight);
        int trackBottom = _bounds.Bottom - (int)padding;
        int trackHeight = trackBottom - trackTop;
        if (trackHeight <= 0)
            return;

        int trackX = _bounds.Right - (int)padding - ScrollbarWidth;
        _scrollbarTrackBounds = new Rectangle(
            trackX,
            trackTop,
            ScrollbarWidth,
            trackHeight);
        int thumbHeight = Math.Min(
            trackHeight,
            Math.Max(
                MinimumThumbHeight,
                (int)Math.Ceiling(trackHeight * (visibleLineCount / (double)totalLineCount))));
        int thumbTravel = trackHeight - thumbHeight;
        float scrollProgress = _maximumScrollOffset == 0
            ? 0f
            : _scrollOffset / (float)_maximumScrollOffset;
        int thumbTop = trackTop + (int)Math.Round(thumbTravel * scrollProgress);
        _scrollbarThumbBounds = new Rectangle(
            trackX,
            thumbTop,
            ScrollbarWidth,
            thumbHeight);

        _spriteBatch.Draw(_pixel, _scrollbarTrackBounds, Color.DarkSlateGray);
        _spriteBatch.Draw(_pixel, _scrollbarThumbBounds, Color.Gold);
    }

    private void UpdateScrollFromPointer(int pointerY)
    {
        int thumbTravel = _scrollbarTrackBounds.Height - _scrollbarThumbBounds.Height;
        if (_maximumScrollOffset == 0 || thumbTravel <= 0)
            return;

        float thumbTop = MathHelper.Clamp(
            pointerY - _scrollbarDragOffset - _scrollbarTrackBounds.Y,
            0f,
            thumbTravel);
        _scrollOffset = (int)Math.Round(
            thumbTop / thumbTravel * _maximumScrollOffset);
    }

    private List<DisplayLine> BuildLines(float maxWidth)
    {
        var lines = new List<DisplayLine>();
        for (int entryIndex = 0; entryIndex < _entries.Count; entryIndex++)
        {
            if (entryIndex > 0)
                lines.Add(new DisplayLine(string.Empty, Color.White));

            string[] paragraphs = _entries[entryIndex]
                .Replace("\r", string.Empty)
                .Split('\n');
            foreach (string paragraph in paragraphs)
            {
                if (string.IsNullOrWhiteSpace(paragraph))
                {
                    lines.Add(new DisplayLine(string.Empty, Color.White));
                    continue;
                }

                Color color = GetLineColor(paragraph);
                foreach (string wrappedLine in MenuPanelRenderer.WrapText(
                    _font,
                    paragraph.Trim(),
                    maxWidth))
                {
                    lines.Add(new DisplayLine(wrappedLine, color));
                }
            }
        }

        return lines;
    }

    private static Color GetLineColor(string line)
    {
        if (line.Contains(": CRITICAL HIT", StringComparison.Ordinal))
            return Color.Gold;
        if (line.Contains(": CRITICAL MISS", StringComparison.Ordinal)
            || line.EndsWith(": MISS", StringComparison.Ordinal))
        {
            return Color.OrangeRed;
        }
        if (line.EndsWith(": HIT", StringComparison.Ordinal))
            return Color.LimeGreen;
        if (line.StartsWith("Damage:", StringComparison.Ordinal))
            return Color.LightGoldenrodYellow;

        return Color.White;
    }

    public void Dispose()
    {
        _pixel.Dispose();
    }
}
