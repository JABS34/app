using System;
using Berneox.Device;
using UnityEngine;

/// <summary>Small objects kept on this device as text.</summary>
public static class BerneoxStorage
{
    public static void Save(string key, object value)
    {
        Write(key, value);
        PlayerPrefs.Save();
    }

    /// <summary>Leaves it ready. It reaches the disk with the next <see cref="Save"/>, all of it or nothing.</summary>
    public static void Write(string key, object value) => PlayerPrefs.SetString(key, JsonUtility.ToJson(value));

    /// <summary>What was saved, or a new object when there is nothing or it cannot be read.</summary>
    public static T Load<T>(string key) where T : class, new()
    {
        string json = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(json)) return new T();
        try
        {
            T saved = JsonUtility.FromJson<T>(json) ?? new T();
            if (saved is ISaved data) data.Check();
            return saved;
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("Los datos guardados en " + key + " no se pudieron leer y se reinician.");
            return new T();
        }
    }
}
