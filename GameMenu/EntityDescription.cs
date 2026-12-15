
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Dungeon.Objects;

namespace Dungeon.Menu;

public sealed class EntityDescription : Menu, IDisposable
{
    private const float MaximumHeightFraction = 0.65f;

    private readonly record struct DescriptionLine(
        string Text,
        Color Color,
        AttackStruct? Attack = null);

    private readonly Entity _entity;
    private readonly Texture2D _pixel;

    public Rectangle Bounds => GetPanelBounds();

    internal static int GetMaximumPanelBottom(int viewportHeight) =>
        (int)MenuPanelRenderer.Padding
            + (int)Math.Ceiling(viewportHeight * MaximumHeightFraction);

    public bool IsCloseButton(Point point) =>
        IsOpen && MenuPanelRenderer.IsCloseButton(GetPanelBounds(), point);

    public bool TryGetAttackAt(Point point, out AttackStruct attack)
    {
        attack = default;
        if (!IsOpen)
            return false;

        Rectangle bounds = GetPanelBounds();
        List<DescriptionLine> lines = BuildLines(
            bounds.Width - MenuPanelRenderer.Padding * 2f);
        float lineHeight = Font.LineSpacing + 5f;
        float x = bounds.X + MenuPanelRenderer.Padding;
        float y = bounds.Y + MenuPanelRenderer.Padding;
        float maxTextWidth = bounds.Width - MenuPanelRenderer.Padding * 2f;

        foreach (DescriptionLine line in lines)
        {
            if (y + lineHeight > bounds.Bottom - MenuPanelRenderer.Padding)
                break;

            if (line.Attack.HasValue)
            {
                int textWidth = Math.Min(
                    (int)Math.Ceiling(Font.MeasureString(line.Text).X),
                    (int)Math.Ceiling(maxTextWidth));
                var attackBounds = new Rectangle(
                    (int)x,
                    (int)y,
                    Math.Max(1, textWidth),
                    (int)Math.Ceiling(lineHeight));
                if (attackBounds.Contains(point))
                {
                    attack = line.Attack.Value;
                    return true;
                }
            }

            y += lineHeight;
        }

        return false;
    }

    public EntityDescription(
        Entity entity,
        SpriteBatch spriteBatch,
        SpriteFont font,
        GraphicsDevice graphicsDevice)
        : base(spriteBatch, font, graphicsDevice)
    {
        _entity = entity;
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void HandleInput(
        GameTime gameTime,
        KeyboardState keyboard)
    {
    }

    protected override void DrawContent(GameTime gameTime)
    {
        Rectangle bounds = GetPanelBounds();
        float y = bounds.Y + MenuPanelRenderer.Padding;
        float lineHeight = Font.LineSpacing + 5f;
        List<DescriptionLine> lines = BuildLines(
            bounds.Width - MenuPanelRenderer.Padding * 2f);
        MenuPanelRenderer.DrawPanel(SpriteBatch, _pixel, bounds);

        foreach (DescriptionLine line in lines)
        {
            if (y + lineHeight > bounds.Bottom - MenuPanelRenderer.Padding)
                break;

            MenuPanelRenderer.DrawText(
                SpriteBatch,
                Font,
                line.Text,
                new Vector2(bounds.X + MenuPanelRenderer.Padding, y),
                line.Color);
            y += lineHeight;
        }

        MenuPanelRenderer.DrawCloseButton(SpriteBatch, _pixel, Font, bounds);
    }

    private Rectangle GetPanelBounds()
    {
        Viewport viewport = GraphicsDevice.Viewport;
        float width = Math.Max(
            1f,
            Math.Min(480f, viewport.Width - MenuPanelRenderer.Padding * 2f));
        float height = Math.Min(
            viewport.Height * MaximumHeightFraction,
            BuildLines(width - MenuPanelRenderer.Padding * 2f).Count
                * (Font.LineSpacing + 5f)
                + MenuPanelRenderer.Padding * 2f);
        return new Rectangle(
            (int)(viewport.Width - width - MenuPanelRenderer.Padding),
            (int)MenuPanelRenderer.Padding,
            (int)width,
            (int)height);
    }

    private List<DescriptionLine> BuildLines(float maxWidth)
    {
        var lines = new List<DescriptionLine>();
        AddWrappedLines(lines, _entity.Name, maxWidth, Color.Gold);
        if (!string.IsNullOrWhiteSpace(_entity.Description))
            AddWrappedLines(lines, _entity.Description, maxWidth, Color.White);
        AddWrappedLines(lines, $"HP: {_entity.HP}/{_entity.MaxHP}", maxWidth, Color.White);
        AddWrappedLines(lines, $"AC: {_entity.AC}", maxWidth, Color.White);

        if (_entity is IEntityCombatInfo combatInfo)
        {
            AddWrappedLines(lines, combatInfo.MovementDescription, maxWidth, Color.White);
            if (_entity is PlayerChar playerCharacter)
            {
                AddWrappedLines(
                    lines,
                    $"Action points: {playerCharacter.ActionPointsCurrent}/{playerCharacter.ActionPointsTotal}",
                    maxWidth,
                    Color.White);
            }

            AddWrappedLines(lines, "Attacks", maxWidth, Color.Gold);
            AddWrappedLines(
                lines,
                "Right-click an attack name for details.",
                maxWidth,
                Color.LightGray);

            AttackStruct[] attacks = combatInfo.Attacks ?? Array.Empty<AttackStruct>();
            if (attacks.Length == 0)
            {
                AddWrappedLines(lines, "None", maxWidth, Color.White);
            }
            else
            {
                foreach (AttackStruct attack in attacks)
                {
                    string attackName = string.IsNullOrWhiteSpace(attack.name)
                        ? "Unnamed attack"
                        : attack.name;
                    AddWrappedLines(
                        lines,
                        attackName,
                        maxWidth,
                        Color.LimeGreen,
                        attack);
                }
            }
        }

        AddWrappedLines(lines, "Resistances", maxWidth, Color.Gold);

        string[] resistances =
        {
            $"Physical: {_entity.PhysicalPercent}%",
            $"Magical: {_entity.MagicalPercent}%",
            $"Bludgeoning: {_entity.Bludgeoning} ({_entity.BludgeoningPercent}%)",
            $"Piercing: {_entity.Piercing} ({_entity.PiercingPercent}%)",
            $"Slashing: {_entity.Slashing} ({_entity.SlashingPercent}%)",
            $"Heat: {_entity.Heat} ({_entity.HeatPercent}%)",
            $"Cold: {_entity.Cold} ({_entity.ColdPercent}%)",
            $"Energy: {_entity.Energy} ({_entity.EnergyPercent}%)",
            $"Necrotic: {_entity.Necrotic} ({_entity.NecroticPercent}%)",
            $"Psychic: {_entity.Psychic} ({_entity.PsychicPercent}%)"
        };

        foreach (string resistance in resistances)
            AddWrappedLines(lines, resistance, maxWidth, Color.White);

        return lines;
    }

    private void AddWrappedLines(
        List<DescriptionLine> lines,
        string text,
        float maxWidth,
        Color color,
        AttackStruct? attack = null)
    {
        foreach (string line in MenuPanelRenderer.WrapText(Font, text, maxWidth))
        {
            lines.Add(new DescriptionLine(line, color, attack));
        }
    }

    public void Dispose() => _pixel.Dispose();
}
