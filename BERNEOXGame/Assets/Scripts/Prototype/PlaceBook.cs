using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the art says about each structure besides its shape: walls that stop people, lamps, and
/// marked spots such as chimneys, perches and where to search. Written by art/blender/build.py.
/// </summary>
[Serializable]
public sealed class PlaceBook
{
    public PlaceFacts[] places = new PlaceFacts[0];
    private readonly Dictionary<string, PlaceFacts> byName = new Dictionary<string, PlaceFacts>();

    public static PlaceBook Load()
    {
        TextAsset file = Resources.Load<TextAsset>("BERNEOX/World/Places");
        if (file == null) Debug.LogError("Falta Resources/BERNEOX/World/Places.json: las estructuras no tendrán paredes ni luces.");
        PlaceBook book = file != null ? JsonUtility.FromJson<PlaceBook>(file.text) : new PlaceBook();
        // Sorted here and not when first asked, because several threads read it at the same time.
        foreach (PlaceFacts place in book.places) book.byName[place.name] = place;
        return book;
    }

    public PlaceFacts Find(string model) => byName.TryGetValue(model, out PlaceFacts facts) ? facts : null;
}

[Serializable]
public sealed class PlaceFacts
{
    public string name;
    public PlaceSolid[] solids = new PlaceSolid[0];
    public PlaceLamp[] lamps = new PlaceLamp[0];
    public PlaceMark[] marks = new PlaceMark[0];
}

[Serializable]
public sealed class PlaceSolid
{
    public float[] center;
    public float[] size;
    public float turn;

    public Vector3 Center => new Vector3(center[0], center[1], center[2]);
    public Vector3 Size => new Vector3(size[0], size[1], size[2]);
}

[Serializable]
public sealed class PlaceLamp
{
    public float[] position;
    public string tone;
    public float radius;
    public float power;

    public Vector3 Position => new Vector3(position[0], position[1], position[2]);
}

[Serializable]
public sealed class PlaceMark
{
    public string name;
    public float[] position;
    public float turn;

    public Vector3 Position => new Vector3(position[0], position[1], position[2]);
}
