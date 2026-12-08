using System;
using System.IO;
using System.Text.Json;
using Dungeon.Input;
using Dungeon.Persistence;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungeon;

public sealed class PauseMenuScreen : GameScreen
{
    private enum MenuState
    {
        Root,
        SaveSlots,
        LoadSlots,
        UnsavedPrompt,
        DeleteConfirmation
    }

    private enum PendingAction
    {
        None,
        ExitToMenu,
        ExitGame,
        LoadGame
    }

    private const int ButtonHeight = 52;
    private const int ButtonSpacing = 10;

    private readonly IInputState _inputState;
    private readonly SpriteBatch _spriteBatch;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly GameSaveStore _saveStore;
    private readonly DemoScreen _gameplay;
    private readonly Action _resume;
    private readonly Action<int> _save;
    private readonly Action<int> _load;
    private readonly Action _exitToMenu;
    private readonly Action _exitGame;
    private readonly Func<bool> _hasUnsavedChanges;

    private SpriteFont _font;
    private Texture2D _pixel;
    private MenuState _state;
    private MenuState _slotReturnState = MenuState.Root;
    private MenuState _deleteReturnState;
    private int? _deleteSlot;
    private PendingAction _pendingAction;
    private string _message;

    public PauseMenuScreen(
        IInputState inputState,
        SpriteBatch spriteBatch,
        GraphicsDevice graphicsDevice,
        GameSaveStore saveStore,
        DemoScreen gameplay,
        Action resume,
        Action<int> save,
        Action<int> load,
        Action exitToMenu,
        Action exitGame,
        Func<bool> hasUnsavedChanges)
    {
        _inputState = inputState ?? throw new ArgumentNullException(nameof(inputState));
        _spriteBatch = spriteBatch ?? throw new ArgumentNullException(nameof(spriteBatch));
        _graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));
        _saveStore = saveStore ?? throw new ArgumentNullException(nameof(saveStore));
        _gameplay = gameplay ?? throw new ArgumentNullException(nameof(gameplay));
        _resume = resume ?? throw new ArgumentNullException(nameof(resume));
        _save = save ?? throw new ArgumentNullException(nameof(save));
        _load = load ?? throw new ArgumentNullException(nameof(load));
        _exitToMenu = exitToMenu ?? throw new ArgumentNullException(nameof(exitToMenu));
        _exitGame = exitGame ?? throw new ArgumentNullException(nameof(exitGame));
        _hasUnsavedChanges = hasUnsavedChanges ?? throw new ArgumentNullException(nameof(hasUnsavedChanges));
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
        if (_state == MenuState.DeleteConfirmation)
        {
            _state = _deleteReturnState;
            _deleteSlot = null;
            _message = null;
            return true;
        }

        if (_state == MenuState.Root)
        {
            _resume();
            return true;
        }

        if (_state == MenuState.UnsavedPrompt)
        {
            _state = MenuState.Root;
            _pendingAction = PendingAction.None;
            _message = null;
            return true;
        }

        _state = _slotReturnState;
        _message = null;
        return true;
    }

    public override void Update(GameTime gameTime)
    {
        if (!_inputState.IsNewLeftMouseButtonPress())
            return;

        Point mouse = _inputState.MousePosition;
        switch (_state)
        {
            case MenuState.Root:
                HandleRootClick(mouse);
                break;
            case MenuState.SaveSlots:
                HandleSaveSlotClick(mouse);
                break;
            case MenuState.LoadSlots:
                HandleLoadSlotClick(mouse);
                break;
            case MenuState.UnsavedPrompt:
                HandlePromptClick(mouse);
                break;
            case MenuState.DeleteConfirmation:
                HandleDeleteConfirmationClick(mouse);
                break;
        }
    }

    private void HandleRootClick(Point mouse)
    {
        if (GetButtonBounds(0, 5).Contains(mouse))
        {
            _resume();
            return;
        }

        if (GetButtonBounds(1, 5).Contains(mouse))
        {
            _pendingAction = PendingAction.None;
            _slotReturnState = MenuState.Root;
            _message = null;
            _state = MenuState.SaveSlots;
            return;
        }

        if (GetButtonBounds(2, 5).Contains(mouse))
        {
            _pendingAction = PendingAction.LoadGame;
            if (_hasUnsavedChanges())
            {
                _state = MenuState.UnsavedPrompt;
            }
            else
            {
                _slotReturnState = MenuState.Root;
                _state = MenuState.LoadSlots;
            }

            _message = null;
            return;
        }

        if (GetButtonBounds(3, 5).Contains(mouse))
        {
            _pendingAction = PendingAction.ExitToMenu;
            if (_hasUnsavedChanges())
            {
                _state = MenuState.UnsavedPrompt;
            }
            else
            {
                _exitToMenu();
            }
        }

        if (GetButtonBounds(4, 5).Contains(mouse))
        {
            _pendingAction = PendingAction.ExitGame;
            if (_hasUnsavedChanges())
                _state = MenuState.UnsavedPrompt;
            else
                _exitGame();

            _message = null;
        }
    }

    private void HandleSaveSlotClick(Point mouse)
    {
        for (int slot = 1; slot <= GameSaveStore.SlotCount; slot++)
        {
            if (GetDeleteButtonBounds(slot - 1, GameSaveStore.SlotCount + 1).Contains(mouse))
            {
                BeginDelete(slot);
                return;
            }

            if (!GetSlotButtonBounds(slot - 1, GameSaveStore.SlotCount + 1).Contains(mouse))
                continue;

            try
            {
                _save(slot);
                _message = null;
                ContinueAfterSave();
            }
            catch (Exception exception) when (IsStorageException(exception))
            {
                _message = exception.Message;
            }

            return;
        }

        if (GetButtonBounds(GameSaveStore.SlotCount, GameSaveStore.SlotCount + 1).Contains(mouse))
        {
            _state = _slotReturnState;
            _message = null;
        }
    }

    private void HandleLoadSlotClick(Point mouse)
    {
        for (int slot = 1; slot <= GameSaveStore.SlotCount; slot++)
        {
            if (GetDeleteButtonBounds(slot - 1, GameSaveStore.SlotCount + 1).Contains(mouse))
            {
                BeginDelete(slot);
                return;
            }

            if (!GetSlotButtonBounds(slot - 1, GameSaveStore.SlotCount + 1).Contains(mouse))
                continue;
            if (!_saveStore.HasSave(slot))
                return;

            try
            {
                _load(slot);
            }
            catch (Exception exception) when (IsStorageException(exception))
            {
                _message = exception.Message;
            }

            return;
        }

        if (GetButtonBounds(GameSaveStore.SlotCount, GameSaveStore.SlotCount + 1).Contains(mouse))
        {
            _state = _slotReturnState;
            _message = null;
        }
    }

    private void BeginDelete(int slot)
    {
        if (!_saveStore.HasSave(slot))
            return;

        _deleteSlot = slot;
        _deleteReturnState = _state;
        _state = MenuState.DeleteConfirmation;
        _message = null;
    }

    private void HandleDeleteConfirmationClick(Point mouse)
    {
        if (GetButtonBounds(0, 2).Contains(mouse))
        {
            try
            {
                _saveStore.Delete(_deleteSlot.Value);
                _state = _deleteReturnState;
                _deleteSlot = null;
                _message = null;
            }
            catch (Exception exception) when (IsStorageException(exception))
            {
                _message = exception.Message;
            }

            return;
        }

        if (GetButtonBounds(1, 2).Contains(mouse))
        {
            _state = _deleteReturnState;
            _deleteSlot = null;
            _message = null;
        }
    }

    private void HandlePromptClick(Point mouse)
    {
        if (GetButtonBounds(0, 3).Contains(mouse))
        {
            _slotReturnState = MenuState.UnsavedPrompt;
            _state = MenuState.SaveSlots;
            _message = null;
            return;
        }

        if (GetButtonBounds(1, 3).Contains(mouse))
        {
            ContinueWithoutSaving();
            return;
        }

        if (GetButtonBounds(2, 3).Contains(mouse))
        {
            _state = MenuState.Root;
            _pendingAction = PendingAction.None;
            _message = null;
        }
    }

    private void ContinueAfterSave()
    {
        switch (_pendingAction)
        {
            case PendingAction.ExitToMenu:
                _pendingAction = PendingAction.None;
                _exitToMenu();
                break;
            case PendingAction.ExitGame:
                _pendingAction = PendingAction.None;
                _exitGame();
                break;
            case PendingAction.LoadGame:
                _slotReturnState = MenuState.UnsavedPrompt;
                _state = MenuState.LoadSlots;
                break;
            default:
                _state = MenuState.Root;
                break;
        }
    }

    private void ContinueWithoutSaving()
    {
        switch (_pendingAction)
        {
            case PendingAction.ExitToMenu:
                _pendingAction = PendingAction.None;
                _exitToMenu();
                break;
            case PendingAction.ExitGame:
                _pendingAction = PendingAction.None;
                _exitGame();
                break;
            case PendingAction.LoadGame:
                _slotReturnState = MenuState.UnsavedPrompt;
                _state = MenuState.LoadSlots;
                break;
            default:
                _state = MenuState.Root;
                break;
        }
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        _gameplay.Draw(spriteBatch);
    }

    public override void DrawOverlay(SpriteBatch spriteBatch)
    {
        Viewport viewport = _graphicsDevice.Viewport;
        _gameplay.DrawOverlay(spriteBatch);
        spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.Black * 0.66f);

        DrawCenteredText(
            spriteBatch,
            GetTitle(),
            viewport.Width / 2f,
            viewport.Height * 0.28f,
            Color.Gold,
            1.5f);

        if (_state == MenuState.Root)
        {
            DrawButton(spriteBatch, GetButtonBounds(0, 5), "Resume", true);
            DrawButton(spriteBatch, GetButtonBounds(1, 5), "Save Game", true);
            DrawButton(spriteBatch, GetButtonBounds(2, 5), "Load Game", true);
            DrawButton(spriteBatch, GetButtonBounds(3, 5), "Exit to Menu", true);
            DrawButton(spriteBatch, GetButtonBounds(4, 5), "Exit Game", true);
        }
        else if (_state == MenuState.SaveSlots)
        {
            DrawSlots(spriteBatch, true);
        }
        else if (_state == MenuState.LoadSlots)
        {
            DrawSlots(spriteBatch, false);
        }
        else if (_state == MenuState.UnsavedPrompt)
        {
            DrawButton(spriteBatch, GetButtonBounds(0, 3), "Save, then continue", true);
            DrawButton(spriteBatch, GetButtonBounds(1, 3), "Discard changes", true);
            DrawButton(spriteBatch, GetButtonBounds(2, 3), "Cancel", true);
        }
        else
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

        if (!string.IsNullOrEmpty(_message))
            DrawCenteredText(spriteBatch, _message, viewport.Width / 2f, viewport.Height * 0.83f, Color.Red, 1f);
    }

    private string GetTitle() =>
        _state switch
        {
            MenuState.Root => "Paused",
            MenuState.SaveSlots => "Save Game - Choose a Slot",
            MenuState.LoadSlots => "Load Game - Choose a Slot",
            MenuState.DeleteConfirmation => $"Delete save in Slot {_deleteSlot}?",
            _ => _pendingAction is PendingAction.ExitToMenu or PendingAction.ExitGame
                ? "Save changes before exiting?"
                : "Save changes before loading?"
        };

    private void DrawSlots(SpriteBatch spriteBatch, bool saving)
    {
        for (int slot = 1; slot <= GameSaveStore.SlotCount; slot++)
        {
            bool hasSave = _saveStore.HasSave(slot);
            bool enabled = saving || hasSave;
            string label = hasSave ? $"Slot {slot} - Saved" : $"Slot {slot} - Empty";
            DrawButton(
                spriteBatch,
                GetDeleteButtonBounds(slot - 1, GameSaveStore.SlotCount + 1),
                "Delete",
                hasSave);
            DrawButton(
                spriteBatch,
                GetSlotButtonBounds(slot - 1, GameSaveStore.SlotCount + 1),
                label,
                enabled);
        }

        DrawButton(
            spriteBatch,
            GetButtonBounds(GameSaveStore.SlotCount, GameSaveStore.SlotCount + 1),
            "Back",
            true);
    }

    private Rectangle GetButtonBounds(int index, int count)
    {
        Viewport viewport = _graphicsDevice.Viewport;
        int width = Math.Min(420, Math.Max(180, viewport.Width - 48));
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
        int width = Math.Min(84, row.Width / 3);
        return new Rectangle(row.X, row.Y, width, row.Height);
    }

    private Rectangle GetSlotButtonBounds(int index, int count)
    {
        Rectangle row = GetButtonBounds(index, count);
        int deleteWidth = Math.Min(84, row.Width / 3);
        const int gap = 8;
        return new Rectangle(
            row.X + deleteWidth + gap,
            row.Y,
            row.Width - deleteWidth - gap,
            row.Height);
    }

    private void DrawButton(SpriteBatch spriteBatch, Rectangle bounds, string label, bool enabled)
    {
        spriteBatch.Draw(_pixel, bounds, enabled ? Color.DarkSlateGray : Color.DimGray);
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

    private static bool IsStorageException(Exception exception) =>
        exception is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or JsonException
            or ArgumentException;
}
