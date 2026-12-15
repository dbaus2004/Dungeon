using System;
using System.IO;
using System.Text.Json;

namespace Dungeon.Persistence;

public sealed class GameSaveStore
{
    public const int SlotCount = 3;
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _saveDirectory;

    public GameSaveStore(string saveDirectory = null)
    {
        _saveDirectory = saveDirectory
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Dungeon",
                "Saves");
    }

    public bool HasSave(int slot) => File.Exists(GetSlotPath(slot));

    public void Delete(int slot)
    {
        string path = GetSlotPath(slot);
        if (File.Exists(path))
            File.Delete(path);
    }

    public void Save(int slot, GameSaveData saveData)
    {
        ArgumentNullException.ThrowIfNull(saveData);
        ValidateSaveData(saveData);

        Directory.CreateDirectory(_saveDirectory);
        string destination = GetSlotPath(slot);
        string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        string json = JsonSerializer.Serialize(saveData, SerializerOptions);
        try
        {
            File.WriteAllText(temporary, json);
            File.Move(temporary, destination, true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    public GameSaveData Load(int slot)
    {
        string path = GetSlotPath(slot);
        if (!File.Exists(path))
            throw new FileNotFoundException($"Save slot {slot} is empty.", path);

        string json = File.ReadAllText(path);
        GameSaveData saveData = JsonSerializer.Deserialize<GameSaveData>(json)
            ?? throw new InvalidDataException("The save file is empty or invalid.");
        ValidateSaveData(saveData);
        return saveData;
    }

    private static void ValidateSaveData(GameSaveData saveData)
    {
        if (saveData.Version != CurrentVersion)
            throw new InvalidDataException($"Unsupported save version: {saveData.Version}.");
        if (saveData.Player is null || saveData.Enemies is null)
            throw new InvalidDataException("The save file is missing required game state.");

        foreach (EntitySaveData enemy in saveData.Enemies)
        {
            if (enemy is null)
                throw new InvalidDataException("The save file contains an empty enemy state.");
        }
    }

    private string GetSlotPath(int slot)
    {
        if (slot < 1 || slot > SlotCount)
            throw new ArgumentOutOfRangeException(nameof(slot));

        return Path.Combine(_saveDirectory, $"slot{slot}.json");
    }
}
