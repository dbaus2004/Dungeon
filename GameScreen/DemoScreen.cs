using System;
using System.Collections.Generic;
using System.IO;
using Dungeon.AILogic;
using Dungeon.Collisions;
using Dungeon.DiceClasses;
using Dungeon.Input;
using Dungeon.Menu;
using Dungeon.Objects;
using Dungeon.ParticleSystem;
using Dungeon.Persistence;
using Dungeon.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;

namespace Dungeon;

public class DemoScreen : GameScreen
{
    private const float EvilWizardMovementSpeed = 360f;
    private const int CameraDragThresholdPixels = 5;
    private const float CameraFollowSpeed = 5f;
    private const float CameraSafeZoneFraction = 0.5f;

    private readonly Game _game;
    private readonly SpriteBatch _spriteBatch;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly IDiceRoller _diceRoller;
    private readonly CombatResolver _combatResolver;
    private readonly EvilWizardAI _evilWizardAI;
    private readonly IEntityFactory _entityFactory;
    private readonly Tilemap _tilemap;
    private readonly string _mapFilename;
    private readonly GameSaveData _initialSaveData;
    private readonly Action<DemoScreen> _openPauseMenu;
    private readonly Action _returnToMainMenu;
    private AttackLog _attackLog;
    private GameOverMenu _gameOverMenu;
    private SpriteFont _attackLogFont;
    private EntityDescription _entityDescription;
    private PlayerMenu _playerMenu;
    private AttackDescriptionMenu _attackDescriptionMenu;
    private PlayerChar _playerCharacter;
    private AttackStruct? _selectedAttack;
    private int? _selectedAttackIndex;
    private SoundEffect _fireballShoot;
    private SoundEffect _fireballHit;
    private SoundEffect _deathSound;
    private Song _backgroundMusic;
    private readonly IInputState _inputState;
    private readonly List<FireballSprite> _fireballs = new List<FireballSprite>();
    private readonly Texture2D[] _aimArrowTextures = new Texture2D[4];
    private ContentManager _content;
    private FireballExplosion _fireballExplosion;
    private GameTime _gameTime;
    private Vector2 _aimMousePosition;
    private Vector2 _cameraOffset;
    private bool _cameraFollowingEnemyTurn;
    private bool _leftMouseDown;
    private bool _leftMouseDragged;
    private bool _leftCameraDragAllowed;
    private Point _leftMouseDownPosition;
    private Point _leftMouseLastPosition;
    private bool _middleMouseDown;
    private bool _middleMouseDragged;
    private bool _middleCameraDragAllowed;
    private Point _middleMouseDownPosition;
    private Point _middleMouseLastPosition;

    private readonly List<Entity> _entities = new();
    private readonly List<Entity> _mobs = new();
    private readonly Dictionary<Point, double> _reachableMovementTiles = new();
    private Texture2D _movementHighlightPixel;
    private bool _movementMode;
    private bool _enemyTurnActive;
    private int _nextEnemyIndex;
    private EvilWizard _activeEnemy;
    private EvilWizardTurnPlan _activeEnemyPlan;
    private int _activeEnemyWaypointIndex;
    private Vector2 _activeEnemySegmentStart;
    private double _activeEnemySegmentElapsed;
    private FireballSprite _activeEnemyFireball;
    public Entity Player { get; private set; }
    public bool HasUnsavedChanges { get; private set; }
    public override Matrix SceneTransform =>
        Matrix.CreateTranslation(_cameraOffset.X, _cameraOffset.Y, 0f);

    private const string DefaultMapFilename = "DemoDungeon.tmj";
    private const string DefaultTilesetAssetName =
        "2D Pixel Dungeon Asset Pack/character and tileset/Dungeon_Tileset.png";

    public DemoScreen(
        IInputState inputState,
        SpriteBatch spriteBatch,
        GraphicsDevice graphicsDevice,
        Game game,
        IDiceRoller diceRoller = null,
        IEntityFactory entityFactory = null,
        string mapFilename = DefaultMapFilename,
        string tilesetAssetName = DefaultTilesetAssetName,
        GameSaveData saveData = null,
        Action<DemoScreen> openPauseMenu = null,
        Action returnToMainMenu = null
    )
    {
        _game = game;
        _inputState = inputState;
        _spriteBatch = spriteBatch;
        _graphicsDevice = graphicsDevice;
        _diceRoller = diceRoller ?? Dice.DefaultRoller;
        _combatResolver = new CombatResolver(_diceRoller);
        _evilWizardAI = new EvilWizardAI(_combatResolver);
        _entityFactory = entityFactory ?? new EntityFactory(_diceRoller);
        _mapFilename = mapFilename;
        _tilemap = new Tilemap(mapFilename, tilesetAssetName);
        _initialSaveData = saveData;
        _openPauseMenu = openPauseMenu;
        _returnToMainMenu = returnToMainMenu;
    }

    public override void LoadContent(ContentManager content)
    {
        _content = content;

        _attackLogFont = content.Load<SpriteFont>("arial");
        _attackLog = new AttackLog(_spriteBatch, _attackLogFont, _graphicsDevice);
        _attackLog.AddEntry("Choose an attack from the menu below.");
        _gameOverMenu = new GameOverMenu(_spriteBatch, _attackLogFont, _graphicsDevice);
        _movementHighlightPixel = new Texture2D(_graphicsDevice, 1, 1);
        _movementHighlightPixel.SetData(new[] { Color.White });
        for (int i = 0; i < _aimArrowTextures.Length; i++)
        {
            _aimArrowTextures[i] = content.Load<Texture2D>(
                $"2D Pixel Dungeon Asset Pack/interface/arrow_{i + 1}");
        }

        _fireballShoot = content.Load<SoundEffect>("DungeonSFX/10_human_special_atk_2");
        _fireballHit = content.Load<SoundEffect>("DungeonSFX/20_orc_special_atk");
        _deathSound = content.Load<SoundEffect>("DungeonSFX/24_orc_death_spin");
        _backgroundMusic = content.Load<Song>("DungeonMusic/Goblins_Dance_(Battle)");
        MediaPlayer.IsRepeating = true;
        _tilemap.LoadContent(content);
        _tilemap.FitToViewport(_graphicsDevice.Viewport.Width, _graphicsDevice.Viewport.Height);

        List<Vector2> playerSpawns = _tilemap.GetTilePositions(
            "Char/MobSpawn",
            _entityFactory.PlayerSpawnGid
        );

        if (playerSpawns.Count != 1)
            throw new InvalidDataException("Expected exactly one player spawn in Char/MobSpawn.");

        var mobSpawns = new List<(int SpawnGid, Vector2 Position)>();
        var enemySpawnGids = new HashSet<int>(_entityFactory.EnemySpawnGids);
        foreach (int spawnGid in _tilemap.GetTileGids("Char/MobSpawn"))
        {
            if (spawnGid == _entityFactory.PlayerSpawnGid)
                continue;
            if (!enemySpawnGids.Contains(spawnGid))
                throw new InvalidDataException(
                    $"No enemy factory is registered for spawn GID {spawnGid}."
                );

            foreach (Vector2 position in _tilemap.GetTilePositions("Char/MobSpawn", spawnGid))
                mobSpawns.Add((spawnGid, position));
        }

        if (mobSpawns.Count == 0)
            throw new InvalidDataException("Expected at least one enemy spawn in Char/MobSpawn.");

        Player = _entityFactory.CreatePlayer(playerSpawns[0]);
        _playerCharacter = Player as PlayerChar
            ?? throw new InvalidDataException("The player entity must implement PlayerChar.");
        _playerMenu = new PlayerMenu(
            _playerCharacter,
            _spriteBatch,
            _attackLogFont,
            _graphicsDevice,
            content
        );
        _attackDescriptionMenu = new AttackDescriptionMenu(
            _spriteBatch,
            _attackLogFont,
            _graphicsDevice
        );
        _entities.Add(Player);

        foreach ((int spawnGid, Vector2 position) in mobSpawns)
        {
            Entity mob = _entityFactory.CreateEnemy(spawnGid, position);
            _mobs.Add(mob);
            _entities.Add(mob);
        }

        if (_initialSaveData != null)
            RestoreGameSave(_initialSaveData);
        CheckForGameOver();

        foreach (Entity entity in _entities)
        {
            if (entity.Sprite is IScalableSprite scalableSprite)
                scalableSprite.DisplaySize = _tilemap.DisplayTileSize;

            entity.Sprite.LoadContent(content);
        }

        _fireballExplosion = new FireballExplosion(_game, 20, _spriteBatch, content);
        _fireballExplosion.EnsureContentLoaded();
        _game.Components.Add(_fireballExplosion);
    }

    public override void UnloadContent()
    {
        MediaPlayer.Stop();
        _attackLog?.Dispose();
        _gameOverMenu?.Dispose();
        _gameOverMenu = null;
        _entityDescription?.Dispose();
        _entityDescription = null;
        _playerMenu?.Dispose();
        _attackDescriptionMenu?.Dispose();
        _movementHighlightPixel?.Dispose();
        _movementHighlightPixel = null;
        if (_fireballExplosion != null)
        {
            _game.Components.Remove(_fireballExplosion);
            _fireballExplosion.Dispose();
            _fireballExplosion = null;
        }
    }

    public override void OnActivated()
    {
        if (_fireballExplosion != null)
        {
            _fireballExplosion.Enabled = true;
            _fireballExplosion.Visible = true;
        }

        if (_backgroundMusic != null)
            MediaPlayer.Play(_backgroundMusic);
    }

    public override void OnDeactivated()
    {
        _leftMouseDown = false;
        _middleMouseDown = false;

        if (_fireballExplosion != null)
        {
            _fireballExplosion.Enabled = false;
            _fireballExplosion.Visible = false;
        }

        MediaPlayer.Stop();
    }

    public override bool HandleCancel()
    {
        if (_gameOverMenu?.IsOpen == true)
            return true;

        if (_enemyTurnActive)
            return true;

        if (_attackDescriptionMenu.IsOpen || _entityDescription?.IsOpen == true)
        {
            _attackDescriptionMenu.Close();
            _entityDescription?.Close();
            return true;
        }

        if (_selectedAttack.HasValue || _selectedAttackIndex.HasValue)
        {
            ClearSelectedAttack();
            return true;
        }

        if (_movementMode)
        {
            CancelMovement();
            return true;
        }

        if (_openPauseMenu == null)
            return false;

        _openPauseMenu(this);
        return true;
    }

    public override void Update(GameTime gameTime)
    {
        _gameTime = gameTime;
        Point mousePosition = _inputState.MousePosition;
        _attackLog?.HandleMouseInput(
            mousePosition,
            _inputState.IsLeftMouseButtonPressed(),
            _inputState.IsNewLeftMouseButtonPress());
        Point? leftClickPosition = UpdateCameraInput(mousePosition);
        _attackLog?.Scroll(mousePosition, _inputState.ScrollWheelDelta);
        UpdateEnemyCamera(gameTime);
        _aimMousePosition = ScreenToWorld(mousePosition);
        if (_gameOverMenu.IsOpen)
        {
            if (leftClickPosition.HasValue
                && _gameOverMenu.HandlesBackToMainMenuClick(leftClickPosition.Value))
            {
                if (_returnToMainMenu == null)
                    throw new InvalidOperationException(
                        "A return-to-main-menu action is required to leave the game-over menu.");

                _returnToMainMenu();
            }

            return;
        }

        if (leftClickPosition.HasValue
            && (_attackLog?.Contains(leftClickPosition.Value) ?? false))
            leftClickPosition = null;

        if (_enemyTurnActive)
        {
            UpdateFireballs(gameTime);
            UpdateEnemyTurn(gameTime);
            return;
        }

        if (_inputState.IsNewKeyPress(Keys.Space))
        {
            EndTurn();
            return;
        }

        if (_inputState.IsNewKeyPress(Keys.C))
        {
            if (Player.IsAlive)
            {
                if (_movementMode)
                    CancelMovement();
                else
                    StartMovement();
            }

            return;
        }

        if (_inputState.IsNewKeyPress(Keys.D1)
            || _inputState.IsNewKeyPress(Keys.NumPad1))
        {
            SelectAttackIfAvailable(0);
            return;
        }

        if (_inputState.IsNewKeyPress(Keys.D2)
            || _inputState.IsNewKeyPress(Keys.NumPad2))
        {
            SelectAttackIfAvailable(1);
            return;
        }

        if (_inputState.IsNewRightMouseButtonPress())
        {
            Point mouse = _inputState.MousePosition;
            Vector2 worldMousePosition = ScreenToWorld(mouse);
            if (_entityDescription?.IsOpen == true)
            {
                if (_entityDescription.TryGetAttackAt(mouse, out AttackStruct describedAttack))
                {
                    _attackDescriptionMenu.Show(describedAttack);
                    return;
                }

                if (_entityDescription.Bounds.Contains(mouse))
                    return;
            }

            if (_playerMenu.Contains(mouse))
            {
                if (_playerMenu.TryGetAttackIndex(mouse, out int attackIndex))
                {
                    _attackDescriptionMenu.Show(_playerCharacter.Attacks[attackIndex]);
                }
                else
                {
                    CancelMovement();
                    ClearSelectedAttack();
                    _attackDescriptionMenu.Close();
                }

                return;
            }

            CancelMovement();
            ClearSelectedAttack();
            _attackDescriptionMenu.Close();
            var clickBounds = new BoundingRectangle(
                worldMousePosition.X,
                worldMousePosition.Y,
                1,
                1);

            // Check from last drawn to first, in case entities overlap.
            for (int i = _entities.Count - 1; i >= 0; i--)
            {
                Entity entity = _entities[i];
                if (!entity.IsAlive)
                    continue;
                if (
                    entity.Sprite.HitBox is BoundingRectangle hitBox
                    && hitBox.CollidesWith(clickBounds)
                )
                {
                    _entityDescription?.Dispose();
                    _entityDescription = new EntityDescription(
                        entity,
                        _spriteBatch,
                        _attackLogFont,
                        _graphicsDevice
                    );

                    _entityDescription.Open();
                    return;
                }
            }

            _entityDescription?.Close();
        }

        if (leftClickPosition.HasValue)
        {
            Point mouse = leftClickPosition.Value;
            if (_attackDescriptionMenu.IsOpen)
            {
                if (_attackDescriptionMenu.IsCloseButton(mouse))
                {
                    _attackDescriptionMenu.Close();
                    return;
                }

                if (_attackDescriptionMenu.Bounds.Contains(mouse))
                    return;
            }

            if (_entityDescription?.IsOpen == true)
            {
                if (_entityDescription.IsCloseButton(mouse))
                {
                    _entityDescription.Close();
                    return;
                }

                if (_entityDescription.IsOpen && _entityDescription.Bounds.Contains(mouse))
                    return;
            }
        }

        if (Player.IsAlive && leftClickPosition.HasValue)
        {
            Point mouse = leftClickPosition.Value;
            if (_playerMenu.Contains(mouse))
            {
                if (_playerMenu.IsEndTurnButton(mouse))
                {
                    EndTurn();
                }
                else if (_playerMenu.IsMoveButton(mouse))
                {
                    if (_movementMode)
                        CancelMovement();
                    else
                        StartMovement();
                }
                else if (_playerMenu.TryGetAttackIndex(mouse, out int attackIndex))
                {
                    SelectAttack(attackIndex);
                }

                return;
            }

            if (IsPlayerClicked(mouse))
            {
                if (_movementMode)
                    CancelMovement();
                else
                    StartMovement();
                return;
            }

            if (_movementMode)
            {
                TryMovePlayer(mouse);
                return;
            }

            if (_attackDescriptionMenu.IsOpen)
                _attackDescriptionMenu.Close();

            if (!_selectedAttack.HasValue)
                return;

            AttackStruct attack = _selectedAttack.Value;
            ClearSelectedAttack();
            Vector2 target = ScreenToWorld(mouse);

            if (Player.Sprite is WizardSprite wizardSprite
                && IsShotValid(wizardSprite, target, attack)
                && wizardSprite.TryShootAt(
                    _fireballExplosion,
                    target,
                    out FireballSprite fireball))
            {
                fireball.LoadContent(_content);
                _fireballs.Add(fireball);
                _fireballShoot.Play();
                _playerCharacter.ActionPointsCurrent -= attack.ActionPoints;
                string attackLog = $"{attack.name} launched.";
                HasUnsavedChanges = true;

                foreach (Entity mob in _mobs)
                {
                    if (!mob.IsAlive || !mob.Sprite.HitBox.CollidesWith(fireball.Destination))
                        continue;

                    CombatResult result = _combatResolver.Resolve(
                        Player,
                        mob,
                        attack
                    );
                    attackLog = result.Log;

                    if (!mob.IsAlive)
                        _deathSound.Play();

                    _fireballHit.Play();
                    break;
                }

                RecordCombatLog(attackLog);
                CheckForGameOver();
            }
            else
            {
                RecordCombatLog("The shot is out of range or blocked by impassable tiles.");
            }
        }
        UpdateFireballs(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        _tilemap.Draw(_gameTime, spriteBatch);
        DrawMovementRange(spriteBatch);
        if (Player.IsAlive)
            Player.Sprite.Draw(_gameTime, spriteBatch);
        foreach (Entity mob in _mobs)
        {
            if (mob.IsAlive)
                mob.Sprite.Draw(_gameTime, spriteBatch);
        }

        foreach (FireballSprite fireball in _fireballs)
            fireball.Draw(_gameTime, spriteBatch);
        DrawAttackPreview(spriteBatch);
    }

    public override void DrawOverlay(SpriteBatch spriteBatch)
    {
        int topInset = EntityDescription.GetMaximumPanelBottom(
            _graphicsDevice.Viewport.Height);
        if (_entityDescription?.IsOpen == true)
            topInset = Math.Max(topInset, _entityDescription.Bounds.Bottom);

        _attackLog.Draw(_playerMenu?.Height ?? 0, topInset);

        _entityDescription?.Draw(_gameTime);
        _playerMenu?.Draw(
            _gameTime,
            Player,
            _selectedAttackIndex,
            _selectedAttack,
            _movementMode);
        _attackDescriptionMenu?.Draw(_gameTime);
        _gameOverMenu?.Draw();
    }

    private bool IsPlayerClicked(Point mouse)
    {
        Vector2 worldPosition = ScreenToWorld(mouse);
        var clickBounds = new BoundingRectangle(worldPosition.X, worldPosition.Y, 1, 1);
        return Player.Sprite.HitBox is BoundingRectangle playerBounds
            && playerBounds.CollidesWith(clickBounds);
    }

    private Point? UpdateCameraInput(Point mousePosition)
    {
        if (_inputState.IsNewLeftMouseButtonPress())
        {
            _leftMouseDown = true;
            _leftMouseDragged = false;
            _leftMouseDownPosition = mousePosition;
            _leftMouseLastPosition = mousePosition;
            _leftCameraDragAllowed = CanStartCameraDrag(mousePosition);
        }

        if (_inputState.IsNewMiddleMouseButtonPress())
        {
            _middleMouseDown = true;
            _middleMouseDragged = false;
            _middleMouseDownPosition = mousePosition;
            _middleMouseLastPosition = mousePosition;
            _middleCameraDragAllowed = CanStartCameraDrag(mousePosition);
        }

        bool middlePressed = _inputState.IsMiddleMouseButtonPressed();
        if (_leftMouseDown && _inputState.IsLeftMouseButtonPressed())
        {
            UpdateCameraDrag(
                mousePosition,
                _leftMouseDownPosition,
                ref _leftMouseLastPosition,
                ref _leftMouseDragged,
                _leftCameraDragAllowed && !middlePressed);
        }

        if (_middleMouseDown && middlePressed)
        {
            UpdateCameraDrag(
                mousePosition,
                _middleMouseDownPosition,
                ref _middleMouseLastPosition,
                ref _middleMouseDragged,
                _middleCameraDragAllowed);
        }

        Point? clickPosition = null;
        if (_leftMouseDown && !_inputState.IsLeftMouseButtonPressed())
        {
            if (!_leftMouseDragged)
                clickPosition = _leftMouseDownPosition;

            _leftMouseDown = false;
        }

        if (_middleMouseDown && !middlePressed)
            _middleMouseDown = false;

        return clickPosition;
    }

    private void UpdateCameraDrag(
        Point mousePosition,
        Point dragStart,
        ref Point previousPosition,
        ref bool hasDragged,
        bool cameraDragAllowed)
    {
        int deltaX = mousePosition.X - dragStart.X;
        int deltaY = mousePosition.Y - dragStart.Y;
        if (!hasDragged
            && deltaX * deltaX + deltaY * deltaY
                < CameraDragThresholdPixels * CameraDragThresholdPixels)
        {
            previousPosition = mousePosition;
            return;
        }

        Vector2 delta = hasDragged
            ? new Vector2(
                mousePosition.X - previousPosition.X,
                mousePosition.Y - previousPosition.Y)
            : new Vector2(deltaX, deltaY);
        hasDragged = true;
        previousPosition = mousePosition;

        if (cameraDragAllowed)
            SetCameraOffset(_cameraOffset + delta);
    }

    private void UpdateEnemyCamera(GameTime gameTime)
    {
        if (!_cameraFollowingEnemyTurn)
            return;

        Vector2 entityCenter;
        if (_enemyTurnActive)
        {
            if (_activeEnemy == null)
                return;

            entityCenter =
                _activeEnemy.Sprite.Position + _tilemap.DisplayTileSize / 2f;
        }
        else
        {
            entityCenter = Player.Sprite.Position + _tilemap.DisplayTileSize / 2f;
        }

        Vector2 targetOffset = GetCameraOffsetForSafeZone(entityCenter);
        float elapsedSeconds = Math.Max(0f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        float amount = 1f - MathF.Exp(-CameraFollowSpeed * elapsedSeconds);
        Vector2 nextOffset = Vector2.Lerp(_cameraOffset, targetOffset, amount);
        if (Vector2.DistanceSquared(nextOffset, targetOffset) < 0.25f)
            nextOffset = targetOffset;

        SetCameraOffset(nextOffset);
        if (!_enemyTurnActive && nextOffset == targetOffset)
            _cameraFollowingEnemyTurn = false;
    }

    private Vector2 GetCameraOffsetForSafeZone(Vector2 entityCenter)
    {
        Viewport viewport = _graphicsDevice.Viewport;
        float halfZoneWidth = viewport.Width * CameraSafeZoneFraction / 2f;
        float halfZoneHeight = viewport.Height * CameraSafeZoneFraction / 2f;
        float centerX = viewport.Width / 2f;
        float centerY = viewport.Height / 2f;
        float left = centerX - halfZoneWidth;
        float right = centerX + halfZoneWidth;
        float top = centerY - halfZoneHeight;
        float bottom = centerY + halfZoneHeight;
        Vector2 screenPosition = entityCenter + _cameraOffset;
        Vector2 targetOffset = _cameraOffset;

        if (screenPosition.X < left)
            targetOffset.X += left - screenPosition.X;
        else if (screenPosition.X > right)
            targetOffset.X -= screenPosition.X - right;

        if (screenPosition.Y < top)
            targetOffset.Y += top - screenPosition.Y;
        else if (screenPosition.Y > bottom)
            targetOffset.Y -= screenPosition.Y - bottom;

        return targetOffset;
    }

    private void SetCameraOffset(Vector2 offset)
    {
        _cameraOffset = offset;
        if (_fireballExplosion != null)
            _fireballExplosion.DrawTransform = SceneTransform;
    }

    private bool CanStartCameraDrag(Point mousePosition) =>
        _gameOverMenu?.IsOpen != true
        && !_enemyTurnActive
        && !(_attackLog?.Contains(mousePosition) ?? false)
        && !(_playerMenu?.Contains(mousePosition) ?? false)
        && !(_attackDescriptionMenu?.IsOpen == true
            && _attackDescriptionMenu.Bounds.Contains(mousePosition))
        && !(_entityDescription?.IsOpen == true
            && _entityDescription.Bounds.Contains(mousePosition));

    private Vector2 ScreenToWorld(Point screenPosition) =>
        new(
            screenPosition.X - _cameraOffset.X,
            screenPosition.Y - _cameraOffset.Y);

    private void StartMovement()
    {
        if (!_tilemap.TryGetTileCoordinates(Player.Sprite.Position, out Point playerTile))
            throw new InvalidDataException("The player is not positioned on a map tile.");

        ClearSelectedAttack();
        _attackDescriptionMenu.Close();
        _entityDescription?.Close();
        _movementMode = true;
        _reachableMovementTiles.Clear();

        GridSearchResult reachableTiles = GridPathfinder.Search(
            playerTile,
            IsMovementTileAccessible,
            _playerCharacter.CurrentSpeed);
        foreach (KeyValuePair<Point, double> tile in reachableTiles.Distances)
            _reachableMovementTiles.Add(tile.Key, tile.Value);

    }

    private bool IsMovementTileAccessible(Point tile)
    {
        if (!_tilemap.IsPassable(tile))
            return false;

        foreach (Entity entity in _entities)
        {
            if (entity == Player || !entity.IsAlive)
                continue;

            if (_tilemap.TryGetTileCoordinates(entity.Sprite.Position, out Point occupiedTile)
                && occupiedTile == tile)
            {
                return false;
            }
        }

        return true;
    }

    private void TryMovePlayer(Point mouse)
    {
        Vector2 position = ScreenToWorld(mouse);
        if (!_tilemap.TryGetTileCoordinates(position, out Point destination)
            || !_reachableMovementTiles.TryGetValue(destination, out double movementCost))
        {
            RecordCombatLog("That tile is blocked or outside your movement range.");
            return;
        }

        Player.Sprite.Position = _tilemap.GetTilePosition(destination);
        _playerCharacter.CurrentSpeed = Math.Max(
            0d,
            _playerCharacter.CurrentSpeed - movementCost);
        HasUnsavedChanges = true;
        CancelMovement();
        RecordCombatLog($"Moved {movementCost:0.##} tiles.");
    }

    private void CancelMovement()
    {
        _movementMode = false;
        _reachableMovementTiles.Clear();
    }

    private void DrawMovementRange(SpriteBatch spriteBatch)
    {
        if (!_movementMode)
            return;

        if (!_tilemap.TryGetTileCoordinates(Player.Sprite.Position, out Point playerTile))
            return;

        foreach (Point tile in _reachableMovementTiles.Keys)
        {
            if (tile == playerTile)
                continue;

            spriteBatch.Draw(
                _movementHighlightPixel,
                _tilemap.GetTileBounds(tile),
                Color.LimeGreen * 0.3f);
        }
    }

    private void DrawAttackPreview(SpriteBatch spriteBatch)
    {
        if (!_selectedAttack.HasValue || Player.Sprite is not WizardSprite wizardSprite)
            return;

        AttackStruct attack = _selectedAttack.Value;
        Vector2 origin = wizardSprite.Center;
        Vector2 tileSize = _tilemap.DisplayTileSize;
        float radius = (float)(attack.Range * tileSize.X);
        const int circleSegments = 96;
        Vector2 previous = origin + new Vector2(radius, 0f);
        for (int i = 1; i <= circleSegments; i++)
        {
            float angle = MathHelper.TwoPi * i / circleSegments;
            Vector2 next = origin + new Vector2(
                MathF.Cos(angle) * radius,
                MathF.Sin(angle) * radius);
            DrawPixelLine(spriteBatch, previous, next, Color.Cyan * 0.65f, 2f);
            previous = next;
        }

        bool validShot = IsShotValid(wizardSprite, _aimMousePosition, attack);
        Color lineColor = validShot ? Color.White : Color.Red;
        Vector2 line = _aimMousePosition - origin;
        float lineLength = line.Length();
        if (lineLength <= 0f)
            return;

        Vector2 direction = line / lineLength;
        float arrowLength = Math.Max(12f, Math.Min(tileSize.X, tileSize.Y) * 0.35f);
        float arrowSpacing = arrowLength * 1.4f;
        float rotation = MathF.Atan2(direction.Y, direction.X) - MathHelper.PiOver2;
        int arrowIndex = 0;
        for (float distance = arrowSpacing * 0.5f;
            distance <= lineLength;
            distance += arrowSpacing)
        {
            Texture2D texture = _aimArrowTextures[arrowIndex++ % _aimArrowTextures.Length];
            float scale = arrowLength / Math.Max(texture.Width, texture.Height);
            spriteBatch.Draw(
                texture,
                origin + direction * distance,
                null,
                lineColor,
                rotation,
                new Vector2(texture.Width / 2f, texture.Height / 2f),
                scale,
                SpriteEffects.None,
                0f);
        }
    }

    private bool IsShotValid(WizardSprite wizardSprite, Vector2 target, AttackStruct attack)
    {
        if (attack.Range < 0d)
            return false;

        Vector2 tileSize = _tilemap.DisplayTileSize;
        Vector2 delta = target - wizardSprite.Center;
        double distanceInTiles = Math.Sqrt(
            Math.Pow(delta.X / tileSize.X, 2d)
            + Math.Pow(delta.Y / tileSize.Y, 2d));

        return delta.LengthSquared() > 0f
            && distanceInTiles <= attack.Range
            && _tilemap.HasClearPath(wizardSprite.Center, target, 16f);
    }

    private void DrawPixelLine(
        SpriteBatch spriteBatch,
        Vector2 start,
        Vector2 end,
        Color color,
        float thickness)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length <= 0f)
            return;

        float rotation = MathF.Atan2(delta.Y, delta.X);
        spriteBatch.Draw(
            _movementHighlightPixel,
            start,
            null,
            color,
            rotation,
            new Vector2(0f, 0.5f),
            new Vector2(length, thickness),
            SpriteEffects.None,
            0f);
    }

    private void EndTurn()
    {
        ClearSelectedAttack();
        CancelMovement();
        _attackDescriptionMenu.Close();
        _entityDescription?.Close();

        _cameraFollowingEnemyTurn = true;
        _leftMouseDown = false;
        _middleMouseDown = false;
        _nextEnemyIndex = 0;
        _enemyTurnActive = true;
        RecordCombatLog("Enemy turn started.");
        StartNextEnemyTurn();
    }

    private void StartNextEnemyTurn()
    {
        while (Player.IsAlive && _nextEnemyIndex < _mobs.Count)
        {
            if (_mobs[_nextEnemyIndex++] is not EvilWizard wizard || !wizard.IsAlive)
                continue;

            EvilWizardTurnPlan plan = _evilWizardAI.PlanTurn(
                wizard,
                Player,
                _tilemap,
                _entities);
            if (plan.MovementPath.Count == 0 && !plan.ShouldAttack)
                continue;

            _activeEnemy = wizard;
            _activeEnemyPlan = plan;
            _activeEnemyWaypointIndex = 0;
            _activeEnemySegmentStart = wizard.Sprite.Position;
            _activeEnemySegmentElapsed = 0d;

            if (plan.MovementPath.Count == 0)
                FinishEnemyMovement();

            return;
        }

        CompleteEnemyTurn();
    }

    private void UpdateEnemyTurn(GameTime gameTime)
    {
        if (_activeEnemyFireball != null)
        {
            if (!_activeEnemyFireball.Destroyed)
                return;

            _activeEnemyFireball = null;
            _fireballHit.Play();
            CompleteActiveEnemyTurn();
            return;
        }

        if (_activeEnemy == null)
        {
            StartNextEnemyTurn();
            return;
        }

        double remainingTime = gameTime.ElapsedGameTime.TotalSeconds;
        while (_activeEnemyWaypointIndex < _activeEnemyPlan.MovementPath.Count)
        {
            Vector2 destination = _activeEnemyPlan.MovementPath[_activeEnemyWaypointIndex];
            double segmentDuration = Vector2.Distance(_activeEnemySegmentStart, destination)
                / EvilWizardMovementSpeed;
            double segmentTimeRemaining = segmentDuration - _activeEnemySegmentElapsed;

            if (remainingTime >= segmentTimeRemaining)
            {
                _activeEnemy.Sprite.Position = destination;
                remainingTime -= segmentTimeRemaining;
                _activeEnemySegmentStart = destination;
                _activeEnemySegmentElapsed = 0d;
                _activeEnemyWaypointIndex++;
                continue;
            }

            _activeEnemySegmentElapsed += remainingTime;
            float progress = (float)(_activeEnemySegmentElapsed / segmentDuration);
            _activeEnemy.Sprite.Position = Vector2.Lerp(
                _activeEnemySegmentStart,
                destination,
                progress);
            return;
        }

        FinishEnemyMovement();
    }

    private void FinishEnemyMovement()
    {
        if (!string.IsNullOrEmpty(_activeEnemyPlan.MovementLog))
            AddEnemyTurnLog(_activeEnemyPlan.MovementLog);

        if (_activeEnemyPlan.ShouldAttack && Player.IsAlive)
        {
            StartEnemyFireballAttack();
            return;
        }

        CompleteActiveEnemyTurn();
    }

    private void StartEnemyFireballAttack()
    {
        Vector2 tileSize = _tilemap.DisplayTileSize;
        Vector2 origin = _activeEnemy.Sprite.Position + tileSize / 2f;
        Vector2 destination = Player.Sprite.Position + tileSize / 2f;

        var fireball = new FireballSprite(_fireballExplosion, origin, destination);
        fireball.LoadContent(_content);
        _fireballs.Add(fireball);
        _activeEnemyFireball = fireball;
        _fireballShoot.Play();

        CombatResult result = _evilWizardAI.ResolveMeleeAttack(_activeEnemy, Player);
        AddEnemyTurnLog(result.Log);
        HasUnsavedChanges = true;
    }

    private void CompleteActiveEnemyTurn()
    {
        _activeEnemy = null;
        _activeEnemyPlan = null;
        _activeEnemyWaypointIndex = 0;
        _activeEnemySegmentElapsed = 0d;

        if (!Player.IsAlive)
        {
            CompleteEnemyTurn();
            return;
        }

        StartNextEnemyTurn();
    }

    private void CompleteEnemyTurn()
    {
        _enemyTurnActive = false;
        _activeEnemy = null;
        _activeEnemyPlan = null;
        _activeEnemyFireball = null;
        CheckForGameOver();

        foreach (Entity entity in _entities)
        {
            if (entity is not PlayerChar character)
                continue;

            character.ActionPointsCurrent = character.ActionPointsTotal;
            character.CurrentSpeed = character.MaxSpeed;
        }

        HasUnsavedChanges = true;
        RecordCombatLog("Enemy turn ended. Player movement and action points were refreshed.");
    }

    private void AddEnemyTurnLog(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        RecordCombatLog(message);
    }

    private void RecordCombatLog(string message) => _attackLog?.AddEntry(message);

    private void UpdateFireballs(GameTime gameTime)
    {
        for (int i = _fireballs.Count - 1; i >= 0; i--)
        {
            FireballSprite fireball = _fireballs[i];
            fireball.Update(gameTime);

            if (fireball.Destroyed)
                _fireballs.RemoveAt(i);
        }
    }

    private void CheckForGameOver()
    {
        if (_gameOverMenu == null || _gameOverMenu.IsOpen)
            return;

        if (!Player.IsAlive)
        {
            _gameOverMenu.Show(hasWon: false);
            return;
        }

        bool foundWizard = false;
        foreach (Entity mob in _mobs)
        {
            if (mob is not EvilWizard)
                continue;

            foundWizard = true;
            if (mob.IsAlive)
                return;
        }

        if (foundWizard)
            _gameOverMenu.Show(hasWon: true);
    }

    public GameSaveData CaptureSaveData()
    {
        var playerState = new PlayerSaveData
        {
            CurrentSpeed = _playerCharacter.CurrentSpeed,
            MaxSpeed = _playerCharacter.MaxSpeed,
            ActionPointsCurrent = _playerCharacter.ActionPointsCurrent,
            ActionPointsTotal = _playerCharacter.ActionPointsTotal
        };
        CopyEntityState(Player, playerState);

        var saveData = new GameSaveData
        {
            Version = GameSaveStore.CurrentVersion,
            MapFilename = _mapFilename,
            Player = playerState
        };

        foreach (Entity enemy in _mobs)
            saveData.Enemies.Add(CaptureEntityState(enemy));

        return saveData;
    }

    public void MarkSaved()
    {
        HasUnsavedChanges = false;
    }

    private void RestoreGameSave(GameSaveData saveData)
    {
        if (saveData.Enemies.Count != _mobs.Count)
            throw new InvalidDataException("The save does not match the current map's enemy list.");
        if (saveData.MapFilename != _mapFilename)
            throw new InvalidDataException("The save belongs to a different map.");

        PlayerSaveData playerState = saveData.Player;
        if (!double.IsFinite(playerState.CurrentSpeed)
            || !double.IsFinite(playerState.MaxSpeed)
            || playerState.CurrentSpeed < 0d
            || playerState.MaxSpeed < playerState.CurrentSpeed
            || playerState.ActionPointsTotal < 0
            || playerState.ActionPointsCurrent < 0
            || playerState.ActionPointsCurrent > playerState.ActionPointsTotal)
        {
            throw new InvalidDataException("The save contains invalid player resources.");
        }

        RestoreEntityState(Player, playerState);
        _playerCharacter.CurrentSpeed = playerState.CurrentSpeed;
        _playerCharacter.MaxSpeed = playerState.MaxSpeed;
        _playerCharacter.ActionPointsCurrent = playerState.ActionPointsCurrent;
        _playerCharacter.ActionPointsTotal = playerState.ActionPointsTotal;

        for (int i = 0; i < _mobs.Count; i++)
            RestoreEntityState(_mobs[i], saveData.Enemies[i]);

        HasUnsavedChanges = false;
    }

    private EntitySaveData CaptureEntityState(Entity entity)
    {
        var state = new EntitySaveData();
        CopyEntityState(entity, state);
        return state;
    }

    private static void CopyEntityState(Entity entity, EntitySaveData state)
    {
        state.X = entity.Sprite.Position.X;
        state.Y = entity.Sprite.Position.Y;
        state.HP = entity.HP;
        state.MaxHP = entity.MaxHP;
        state.AC = entity.AC;
        state.Normal = entity.Normal;
        state.Magical = entity.Magical;
        state.True = entity.True;
        state.Bludgeoning = entity.Bludgeoning;
        state.Piercing = entity.Piercing;
        state.Slashing = entity.Slashing;
        state.Heat = entity.Heat;
        state.Cold = entity.Cold;
        state.Energy = entity.Energy;
        state.Necrotic = entity.Necrotic;
        state.Psychic = entity.Psychic;
        state.PhysicalPercent = entity.PhysicalPercent;
        state.MagicalPercent = entity.MagicalPercent;
        state.BludgeoningPercent = entity.BludgeoningPercent;
        state.PiercingPercent = entity.PiercingPercent;
        state.SlashingPercent = entity.SlashingPercent;
        state.HeatPercent = entity.HeatPercent;
        state.ColdPercent = entity.ColdPercent;
        state.EnergyPercent = entity.EnergyPercent;
        state.NecroticPercent = entity.NecroticPercent;
        state.PsychicPercent = entity.PsychicPercent;
    }

    private void RestoreEntityState(Entity entity, EntitySaveData state)
    {
        if (!float.IsFinite(state.X) || !float.IsFinite(state.Y)
            || !_tilemap.TryGetTileCoordinates(new Vector2(state.X, state.Y), out Point tile)
            || !_tilemap.IsPassable(tile))
        {
            throw new InvalidDataException("The save contains an invalid entity position.");
        }

        entity.Sprite.Position = new Vector2(state.X, state.Y);
        entity.RestoreVitals(state.MaxHP, state.HP);
        entity.AC = state.AC;
        entity.Normal = state.Normal;
        entity.Magical = state.Magical;
        entity.True = state.True;
        entity.Bludgeoning = state.Bludgeoning;
        entity.Piercing = state.Piercing;
        entity.Slashing = state.Slashing;
        entity.Heat = state.Heat;
        entity.Cold = state.Cold;
        entity.Energy = state.Energy;
        entity.Necrotic = state.Necrotic;
        entity.Psychic = state.Psychic;
        entity.PhysicalPercent = state.PhysicalPercent;
        entity.MagicalPercent = state.MagicalPercent;
        entity.BludgeoningPercent = state.BludgeoningPercent;
        entity.PiercingPercent = state.PiercingPercent;
        entity.SlashingPercent = state.SlashingPercent;
        entity.HeatPercent = state.HeatPercent;
        entity.ColdPercent = state.ColdPercent;
        entity.EnergyPercent = state.EnergyPercent;
        entity.NecroticPercent = state.NecroticPercent;
        entity.PsychicPercent = state.PsychicPercent;
    }

    private void SelectAttack(int attackIndex)
    {
        CancelMovement();
        ClearSelectedAttack();
        AttackStruct attack = _playerCharacter.Attacks[attackIndex];
        if (attack.ActionPoints < 0)
            throw new InvalidDataException($"Attack '{attack.name}' has a negative action point cost.");

        _attackDescriptionMenu.Close();
        if (attack.ActionPoints > _playerCharacter.ActionPointsCurrent)
        {
            RecordCombatLog($"Not enough action points to use {attack.name}.");
            return;
        }

        _selectedAttack = attack;
        _selectedAttackIndex = attackIndex;
    }

    private void SelectAttackIfAvailable(int attackIndex)
    {
        if (attackIndex < (_playerCharacter.Attacks?.Length ?? 0))
            SelectAttack(attackIndex);
    }

    private void ClearSelectedAttack()
    {
        _selectedAttack = null;
        _selectedAttackIndex = null;
    }
}
