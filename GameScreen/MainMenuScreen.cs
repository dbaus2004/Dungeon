using System;
using System.IO;
using System.Text.Json;
using Dungeon.Input;
using Dungeon.Persistence;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon;

public sealed class MainMenuScreen : GameScreen
{
    private const int ButtonHeight = 56;
    private const int ButtonSpacing = 14;

    private readonly IInputState _inputState;
    private readonly SpriteBatch _spriteBatch;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly GameSaveStore _saveStore;
    private readonly Action _startNewGame;
    private readonly Action<GameSaveData> _loadGame;
    private readonly Action _exitGame;

    private SpriteFont _font;
    private Texture2D _pixel;
    private bool _showLoadSlots;
    private string _message;
    private int? _deleteConfirmationSlot;

    public MainMenuScreen(
        IInputState inputState,
        SpriteBatch spriteBatch,
        GraphicsDevice graphicsDevice,
        GameSaveStore saveStore,
        Action startNewGame,
        Action<GameSaveData> loadGame,
        Action exitGame)
    {
        _inputState = inputState ?? throw new ArgumentNullException(nameof(inputState));
        _spriteBatch = spriteBatch ?? throw new ArgumentNullException(nameof(spriteBatch));
        _graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));
        _saveStore = saveStore ?? throw new ArgumentNullException(nameof(saveStore));
        _startNewGame = startNewGame ?? throw new ArgumentNullException(nameof(startNewGame));
        _loadGame = loadGame ?? throw new ArgumentNullException(nameof(loadGame));
        _exitGame = exitGame ?? throw new ArgumentNullException(nameof(exitGame));
    }

    public override void LoadContent(Microsoft.Xna.Framework.Content.ContentManager content)
    {
        _font = content.Load<SpriteFont>("arial");
        _pixel = new Texture2D(_graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public override void UnloadContent()
    {
        _pixel?.Dispose();
        _pixel = null;
    }

    public override bool HandleCancel()
    {
        if (_deleteConfirmationSlot.HasValue)
        {
            _deleteConfirmationSlot = null;
            _message = null;
            return true;
        }

        if (_showLoadSlots)
            _showLoadSlots = false;
        return true;
    }

    public override void Update(GameTime gameTime)
    {
        if (!_inputState.IsNewLeftMouseButtonPress())
            return;

        Point mouse = _inputState.MousePosition;
        if (_deleteConfirmationSlot.HasValue)
        {
            HandleDeleteConfirmationClick(mouse);
            return;
        }

        if (!_showLoadSlots)
        {
            if (GetButtonBounds(0, 3).Contains(mouse))
            {
                _startNewGame();
                return;
            }

            if (GetButtonBounds(1, 3).Contains(mouse))
            {
                _showLoadSlots = true;
                _message = null;
                return;
            }

            if (GetButtonBounds(2, 3).Contains(mouse))
            {
                _exitGame();
                return;
            }

            return;
        }

        for (int slot = 1; slot <= GameSaveStore.SlotCount; slot++)
        {
            if (GetDeleteButtonBounds(slot - 1, GameSaveStore.SlotCount + 1).Contains(mouse))
            {
                if (_saveStore.HasSave(slot))
                {
                    _deleteConfirmationSlot = slot;
                    _message = null;
                }

                return;
            }

            if (!GetSlotButtonBounds(slot - 1, GameSaveStore.SlotCount + 1).Contains(mouse))
                continue;
            if (!_saveStore.HasSave(slot))
                return;

            try
            {
                _loadGame(_saveStore.Load(slot));
            }
            catch (Exception exception) when (
                exception is IOException
                    or UnauthorizedAccessException
                    or InvalidDataException
                    or JsonException
                    or ArgumentException)
            {
                _message = exception.Message;
            }

            return;
        }

        if (GetButtonBounds(GameSaveStore.SlotCount, GameSaveStore.SlotCount + 1).Contains(mouse))
        {
            _showLoadSlots = false;
            _message = null;
        }
    }

    private void HandleDeleteConfirmationClick(Point mouse)
    {
        if (GetButtonBounds(0, 2).Contains(mouse))
        {
            int slot = _deleteConfirmationSlot.Value;
            try
            {
                _saveStore.Delete(slot);
                _deleteConfirmationSlot = null;
                _message = null;
            }
            catch (Exception exception) when (
                exception is IOException
                    or UnauthorizedAccessException
                    or ArgumentException)
            {
                _message = exception.Message;
            }

            return;
        }

        if (GetButtonBounds(1, 2).Contains(mouse))
        {
            _deleteConfirmationSlot = null;
            _message = null;
        }
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        Viewport viewport = _graphicsDevice.Viewport;
        spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), new Color(13, 17, 30));

        DrawCenteredText(
            spriteBatch,
            _deleteConfirmationSlot.HasValue
                ? $"Delete save in Slot {_deleteConfirmationSlot.Value}?"
                : _showLoadSlots ? "Load Game" : "Dungeon",
            viewport.Width / 2f,
            viewport.Height * 0.28f,
            Color.Gold,
            2f);

        if (_deleteConfirmationSlot.HasValue)
        {
            DrawCenteredText(
                spriteBatch,
                "This save will be permanently deleted.",
                viewport.Width / 2f,
                viewport.Height * 0.4f,
                Color.White,
                1f);
            DrawButton(spriteBatch, GetButtonBounds(0, 2), "Delete Save", true);
            DrawButton(spriteBatch, GetButtonBounds(1, 2), "Cancel", true);
        }
        else if (_showLoadSlots)
        {
            for (int slot = 1; slot <= GameSaveStore.SlotCount; slot++)
            {
                bool hasSave = _saveStore.HasSave(slot);
                DrawButton(
                    spriteBatch,
                    GetDeleteButtonBounds(slot - 1, GameSaveStore.SlotCount + 1),
                    "Delete",
                    hasSave);
                DrawButton(
                    spriteBatch,
                    GetSlotButtonBounds(slot - 1, GameSaveStore.SlotCount + 1),
                    hasSave ? $"Slot {slot} - Saved" : $"Slot {slot} - Empty",
                    hasSave);
            }

            DrawButton(
                spriteBatch,
                GetButtonBounds(GameSaveStore.SlotCount, GameSaveStore.SlotCount + 1),
                "Back",
                true);
        }
        else
        {
            DrawButton(spriteBatch, GetButtonBounds(0, 3), "New Game", true);
            DrawButton(spriteBatch, GetButtonBounds(1, 3), "Load Game", true);
            DrawButton(spriteBatch, GetButtonBounds(2, 3), "Exit Game", true);
        }

        if (!string.IsNullOrEmpty(_message))
            DrawCenteredText(spriteBatch, _message, viewport.Width / 2f, viewport.Height * 0.82f, Color.Red, 1f);
    }

    private Rectangle GetButtonBounds(int index, int count)
    {
        Viewport viewport = _graphicsDevice.Viewport;
        int width = Math.Min(380, Math.Max(180, viewport.Width - 48));
        int totalHeight = count * ButtonHeight + (count - 1) * ButtonSpacing;
        int top = (int)(viewport.Height * 0.53f - totalHeight / 2f);
        return new Rectangle(
            (viewport.Width - width) / 2,
            top + index * (ButtonHeight + ButtonSpacing),
            width,
            ButtonHeight);
    }

    private Rectangle GetDeleteButtonBounds(int index, int count)
    {
        Rectangle row = GetButtonBounds(index, count);
        int width = Math.Min(76, row.Width / 3);
        return new Rectangle(row.X, row.Y, width, row.Height);
    }

    private Rectangle GetSlotButtonBounds(int index, int count)
    {
        Rectangle row = GetButtonBounds(index, count);
        int deleteWidth = Math.Min(76, row.Width / 3);
        const int gap = 8;
        return new Rectangle(
            row.X + deleteWidth + gap,
            row.Y,
            row.Width - deleteWidth - gap,
            row.Height);
    }

    private void DrawButton(SpriteBatch spriteBatch, Rectangle bounds, string label, bool enabled)
    {
        Color background = enabled ? Color.DarkSlateGray : Color.DimGray;
        spriteBatch.Draw(_pixel, bounds, background);
        DrawBorder(spriteBatch, bounds, enabled ? Color.Gold : Color.Gray);
        DrawCenteredText(
            spriteBatch,
            label,
            bounds.Center.X,
            bounds.Center.Y,
            enabled ? Color.White : Color.LightGray,
            1f);
    }

    private void DrawBorder(SpriteBatch spriteBatch, Rectangle bounds, Color color)
    {
        spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), color);
        spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), color);
        spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), color);
        spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - 2, bounds.Y, 2, bounds.Height), color);
    }

    private void DrawCenteredText(
        SpriteBatch spriteBatch,
        string text,
        float centerX,
        float centerY,
        Color color,
        float scale)
    {
        Vector2 size = _font.MeasureString(text) * scale;
        Vector2 position = new(centerX - size.X / 2f, centerY - size.Y / 2f);
        spriteBatch.DrawString(_font, text, position + new Vector2(1f, 1f), Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        spriteBatch.DrawString(_font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }
}
