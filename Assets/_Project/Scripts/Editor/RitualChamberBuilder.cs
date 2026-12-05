using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the Ritual Chamber background with every fire wired up, using RitualChamber_Manifest.json.
/// </summary>
public static class RitualChamberBuilder
{
    private const int BaseOrder = -30;
    private const int GlowOrder = -20;
    private const int FlameOrder = -10;

    [Serializable] private class Layer { public int x, y, w, h, frames; }
    [Serializable] private class Fire { public string name; public string kind; public Layer flame; public Layer glow; }
    [Serializable] private class Manifest { public int width, height, ppu; public Fire[] fires; }

    /// <summary>
    /// Creates the chamber, its base layer and one FireFlicker per fire in the open scene.
    /// </summary>
    [MenuItem("Tools/Ritual Chamber/Build In Scene")]
    public static void Build()
    {
        string[] guids = AssetDatabase.FindAssets("RitualChamber_Manifest t:TextAsset");
        if (guids.Length == 0)
        {
            Debug.LogError("RitualChamber_Manifest.json not found in the project.");
            return;
        }

        string manifestPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        string root = Path.GetDirectoryName(manifestPath).Replace('\\', '/');
        var manifest = JsonUtility.FromJson<Manifest>(AssetDatabase.LoadAssetAtPath<TextAsset>(manifestPath).text);

        var chamber = new GameObject("RitualChamber");
        Undo.RegisterCreatedObjectUndo(chamber, "Build Ritual Chamber");
        CreateRenderer("Base", chamber.transform, LoadSprite($"{root}/RitualChamber_Base.png"), BaseOrder);

        var fires = new GameObject("Fires").transform;
        fires.SetParent(chamber.transform, false);

        foreach (var fire in manifest.fires)
        {
            BuildFire(fire, fires, root, manifest);
        }

        Selection.activeGameObject = chamber;
    }

    /// <summary>
    /// Creates one fire object at its flame, with Glow and Flame children and a configured FireFlicker.
    /// </summary>
    private static void BuildFire(Fire fire, Transform parent, string root, Manifest manifest)
    {
        bool hasGlow = fire.glow != null && fire.glow.frames > 0;
        Vector3 flameCenter = LayerCenter(fire.flame, manifest);

        var go = new GameObject(fire.name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = flameCenter;

        Sprite[] flameSprites = LoadFrames(root, fire.name, "flame", fire.flame.frames);
        var flame = CreateRenderer("Flame", go.transform, flameSprites[0], FlameOrder);

        Sprite[] glowSprites = Array.Empty<Sprite>();
        SpriteRenderer glow = null;
        if (hasGlow)
        {
            glowSprites = LoadFrames(root, fire.name, "glow", fire.glow.frames);
            glow = CreateRenderer("Glow", go.transform, glowSprites[glowSprites.Length - 1], GlowOrder);
            glow.transform.localPosition = LayerCenter(fire.glow, manifest) - flameCenter;
        }

        var flicker = go.AddComponent<FireFlicker>();
        var so = new SerializedObject(flicker);
        so.FindProperty("flameRenderer").objectReferenceValue = flame;
        SetSprites(so.FindProperty("flameFrames"), flameSprites);
        so.FindProperty("glowRenderer").objectReferenceValue = glow;
        SetSprites(so.FindProperty("glowFrames"), glowSprites);
        ApplyTiming(so, fire.kind);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Sets flame speed and glow step timing per kind of fire: braziers are lively, lanterns steady.
    /// </summary>
    private static void ApplyTiming(SerializedObject so, string kind)
    {
        (float fps, float min, float max) = kind switch
        {
            "brazier" => (10f, 0.08f, 0.16f),
            "altar" => (8f, 0.12f, 0.24f),
            "lantern" => (5f, 0.15f, 0.35f),
            _ => (6f, 0.12f, 0.28f),
        };

        so.FindProperty("flameFps").floatValue = fps;
        so.FindProperty("minGlowDelay").floatValue = min;
        so.FindProperty("maxGlowDelay").floatValue = max;
    }

    /// <summary>
    /// Converts a layer's pixel rect (top-left origin) to a world position for a centre-pivot sprite.
    /// </summary>
    private static Vector3 LayerCenter(Layer layer, Manifest manifest)
    {
        float x = layer.x + layer.w * 0.5f - manifest.width * 0.5f;
        float y = manifest.height * 0.5f - (layer.y + layer.h * 0.5f);
        return new Vector3(x, y, 0f) / manifest.ppu;
    }

    /// <summary>
    /// Creates a child with a SpriteRenderer at the given sorting order.
    /// </summary>
    private static SpriteRenderer CreateRenderer(string name, Transform parent, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>
    /// Loads a fire's numbered frames, e.g. Fires/BrazierLeft/BrazierLeft_glow_0.png.
    /// </summary>
    private static Sprite[] LoadFrames(string root, string fire, string layer, int count)
    {
        var sprites = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            sprites[i] = LoadSprite($"{root}/Fires/{fire}/{fire}_{layer}_{i}.png");
        }

        return sprites;
    }

    /// <summary>
    /// Loads a sprite asset and warns when it is missing or not imported as a sprite.
    /// </summary>
    private static Sprite LoadSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning($"Missing sprite: {path}");
        return sprite;
    }

    /// <summary>
    /// Writes a sprite array into a serialized array property.
    /// </summary>
    private static void SetSprites(SerializedProperty property, Sprite[] sprites)
    {
        property.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }
}
