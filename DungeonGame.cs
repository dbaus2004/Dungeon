using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Dungeon.Collisions;
using Dungeon.Input;
using Dungeon.Persistence;
using System;
using System.IO;

namespace Dungeon;

public class DungeonGame : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private ScreenManager _screenManager;
    private InputState _inputState;
    private readonly GameSaveStore _saveStore = new();
    public DungeonGame()
    {
        _graphics = new GraphicsDeviceManager(this);

        var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        _graphics.PreferredBackBufferWidth = displayMode.Width;
        _graphics.PreferredBackBufferHeight = displayMode.Height;
        _graphics.IsFullScreen = true;

        Content.RootDirectory = Path.Combine(AppContext.BaseDirectory, "Content");
        IsMouseVisible = true;

        _inputState = new InputState(this);
        Components.Add(_inputState);
        Services.AddService<IInputState>(_inputState);
    }

    protected override void Initialize()
    {
        _screenManager = new ScreenManager();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _screenManager.ChangeScreen(CreateMainMenu(), Content);
    }

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);

        if (_inputState.IsNewKeyPress(Keys.Escape))
        {
            _screenManager.HandleCancel();
            return;
        }

        _screenManager.Update(gameTime);
    }

    private MainMenuScreen CreateMainMenu() =>
        new(
            _inputState,
            _spriteBatch,
            GraphicsDevice,
            _saveStore,
            StartNewGame,
            StartLoadedGame,
            Exit);

    private void StartNewGame() =>
        _screenManager.ChangeScreen(CreateDemoScreen(), Content);

    private void StartLoadedGame(GameSaveData saveData) =>
        _screenManager.ChangeScreen(CreateDemoScreen(saveData), Content);

    private DemoScreen CreateDemoScreen(GameSaveData saveData = null) =>
        new(
            _inputState,
            _spriteBatch,
            GraphicsDevice,
            this,
            saveData: saveData,
            openPauseMenu: OpenPauseMenu,
            returnToMainMenu: () => _screenManager.ChangeScreen(CreateMainMenu(), Content));

    private void OpenPauseMenu(DemoScreen gameplay)
    {
        _screenManager.PushScreen(
            new PauseMenuScreen(
                _inputState,
                _spriteBatch,
                GraphicsDevice,
                _saveStore,
                gameplay,
                _screenManager.PopScreen,
                slot =>
                {
                    _saveStore.Save(slot, gameplay.CaptureSaveData());
                    gameplay.MarkSaved();
                },
                slot => StartLoadedGame(_saveStore.Load(slot)),
                () => _screenManager.ChangeScreen(CreateMainMenu(), Content),
                Exit,
                () => gameplay.HasUnsavedChanges));
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            transformMatrix: _screenManager.SceneTransform);
        _screenManager.Draw(_spriteBatch);
        _spriteBatch.End();

        base.Draw(gameTime);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _screenManager.DrawOverlay(_spriteBatch);
        _spriteBatch.End();
    }
}