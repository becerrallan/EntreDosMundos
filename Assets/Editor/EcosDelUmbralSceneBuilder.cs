using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Constructor automático completo de "Ecos del Umbral" (Edición Pulida).
/// Genera arte estilizado 128x128, UI redondeada 9-slice, íconos Sol/Luna, props decorativos,
/// sistemas de partículas ambientales, ondas expansivas, conductos de energía,
/// fondo animado Día/Noche en el menú y las 3 escenas completamente conectadas.
/// </summary>
public static class EcosDelUmbralSceneBuilder
{
    private const string SpritesFolder = "Assets/Art/Generated";
    private const string TilesFolder = "Assets/Art/Tiles";
    private const string ScenesFolder = "Assets/Scenes";
    private const string SettingsFolder = "Assets/Settings";
    private const string BloomProfilePath = "Assets/Settings/EcosBloomVolume.asset";
    private const string SpriteLitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
    private const string ParticleMatPath = "Assets/Art/Generated/ParticleAdditive.mat";

    private static Material _spriteLitMat;
    private static Material _particleMat;
    private static TMP_FontAsset _defaultFont;
    private static VolumeProfile _bloomProfile;

    private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
    private static readonly Dictionary<string, Tile> _tiles = new Dictionary<string, Tile>();

    [MenuItem("Ecos del Umbral/Construir Juego Completo (3 Escenas + Assets)")]
    public static void BuildAll()
    {
        try
        {
            Debug.Log("[EcosDelUmbralBuilder] Construyendo edición pulida de Ecos del Umbral...");

            EnsureFolders();
            EnsureLayers();
            LoadSharedAssets();
            GenerateAllSpritesAndTiles();
            CreateParticleMaterial();
            CreateBloomVolumeProfile();

            BuildMainMenuScene();
            BuildLevel1JardinScene();
            BuildLevel2RelojScene();
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[EcosDelUmbralBuilder] ¡EDICIÓN PULIDA CONSTRUIDA CON ÉXITO!");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[EcosDelUmbralBuilder] Error durante la construcción: {ex}");
            throw;
        }
    }

    private static void EnsureFolders()
    {
        CreateFolderIfMissing("Assets/Art");
        CreateFolderIfMissing(SpritesFolder);
        CreateFolderIfMissing(TilesFolder);
        CreateFolderIfMissing(ScenesFolder);
        CreateFolderIfMissing(SettingsFolder);
    }

    private static void CreateFolderIfMissing(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                CreateFolderIfMissing(parent);
            }

            AssetDatabase.CreateFolder(parent, name);
        }
    }

    private static void EnsureLayers()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layersProp = tagManager.FindProperty("layers");
        SetLayerName(layersProp, 6, "Player");
        SetLayerName(layersProp, 7, "Walls_Real");
        SetLayerName(layersProp, 8, "Walls_Echo");
        SetLayerName(layersProp, 9, "Interactable");
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetLayerName(SerializedProperty layersProp, int index, string name)
    {
        SerializedProperty element = layersProp.GetArrayElementAtIndex(index);
        if (element != null && element.stringValue != name)
        {
            element.stringValue = name;
        }
    }

    private static void LoadSharedAssets()
    {
        _spriteLitMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitMatPath);

        _defaultFont = TMP_Settings.defaultFontAsset;
        if (_defaultFont == null)
        {
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                _defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }
    }

    private static void CreateParticleMaterial()
    {
        _particleMat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        if (_particleMat == null)
        {
            _particleMat = new Material(shader);
            AssetDatabase.CreateAsset(_particleMat, ParticleMatPath);
        }
        else
        {
            _particleMat.shader = shader;
        }

        Texture2D dotTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SpritesFolder}/Sprite_ParticleSoft.png");
        if (dotTex != null)
        {
            _particleMat.mainTexture = dotTex;
            if (_particleMat.HasProperty("_BaseMap"))
            {
                _particleMat.SetTexture("_BaseMap", dotTex);
            }
        }

        if (_particleMat.HasProperty("_Surface")) _particleMat.SetFloat("_Surface", 1f);
        if (_particleMat.HasProperty("_Blend")) _particleMat.SetFloat("_Blend", 0f);
        _particleMat.renderQueue = 3000;
        EditorUtility.SetDirty(_particleMat);
    }

    private static Material GetOrCreateLineMaterial()
    {
        const string lineMatPath = "Assets/Art/Generated/ConduitLine.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(lineMatPath);
        if (mat == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            mat = new Material(s);
            AssetDatabase.CreateAsset(mat, lineMatPath);
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static void CreateBloomVolumeProfile()
    {
        _bloomProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BloomProfilePath);
        if (_bloomProfile == null)
        {
            _bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(_bloomProfile, BloomProfilePath);
        }

        if (!_bloomProfile.TryGet(out Bloom bloom)) bloom = _bloomProfile.Add<Bloom>(overrides: true);
        bloom.active = true;
        bloom.threshold.Override(0.86f);
        bloom.intensity.Override(0.72f);
        bloom.scatter.Override(0.70f);

        if (!_bloomProfile.TryGet(out Vignette vignette)) vignette = _bloomProfile.Add<Vignette>(overrides: true);
        vignette.active = true;
        vignette.intensity.Override(0.28f);
        vignette.smoothness.Override(0.5f);

        EditorUtility.SetDirty(_bloomProfile);
    }

    // =========================================================================
    // ARTE ESTILIZADO 128x128 + UI 9-SLICE + TILES
    // =========================================================================

    private static void GenerateAllSpritesAndTiles()
    {
        _sprites.Clear();
        _tiles.Clear();

        // Tiles de terreno y arquitectura (128x128)
        CreateSprite("Tile_Floor_GardenReal", MakeOrganicGrassTile(new Color(0.46f, 0.34f, 0.19f), new Color(0.59f, 0.42f, 0.21f), new Color(0.75f, 0.48f, 0.20f), 11));
        CreateSprite("Tile_Path_GardenReal", MakeCobblestoneTile(new Color(0.62f, 0.54f, 0.42f), new Color(0.44f, 0.36f, 0.26f), new Color(0.74f, 0.66f, 0.52f)));
        CreateSprite("Tile_Floor_GardenEcho", MakeOrganicGrassTile(new Color(0.06f, 0.13f, 0.22f), new Color(0.11f, 0.26f, 0.38f), new Color(0.22f, 0.78f, 0.92f), 22));
        CreateSprite("Tile_Wall_GardenReal", MakeDepthWallTile(new Color(0.32f, 0.22f, 0.13f), new Color(0.49f, 0.34f, 0.19f), new Color(0.18f, 0.12f, 0.08f), new Color(0.66f, 0.44f, 0.22f)));
        CreateSprite("Tile_River_Real", MakePainterlyRiverTile(new Color(0.09f, 0.34f, 0.58f), new Color(0.24f, 0.62f, 0.85f), new Color(0.78f, 0.95f, 1f)));
        CreateSprite("Tile_Bridge_Echo", MakeSpectralBridgeTile(new Color(0.12f, 0.66f, 0.86f), new Color(0.55f, 0.98f, 1f)));
        CreateSprite("Tile_Wall_GardenEcho", MakeDepthWallTile(new Color(0.10f, 0.30f, 0.48f), new Color(0.22f, 0.62f, 0.82f), new Color(0.05f, 0.15f, 0.28f), new Color(0.52f, 0.95f, 1f)));

        CreateSprite("Tile_Floor_ClockReal", MakeMarbleFloorTile(new Color(0.46f, 0.39f, 0.30f), new Color(0.38f, 0.31f, 0.23f), new Color(0.78f, 0.64f, 0.36f)));
        CreateSprite("Tile_Carpet_ClockReal", MakeCarpetTile(new Color(0.48f, 0.15f, 0.20f), new Color(0.88f, 0.68f, 0.28f)));
        CreateSprite("Tile_Floor_ClockEcho", MakeCosmicFloorTile(new Color(0.09f, 0.04f, 0.16f), new Color(0.78f, 0.38f, 1f), new Color(0.45f, 0.82f, 1f), 33));
        CreateSprite("Tile_Wall_ClockReal", MakeDepthWallTile(new Color(0.26f, 0.17f, 0.12f), new Color(0.44f, 0.29f, 0.19f), new Color(0.14f, 0.09f, 0.06f), new Color(0.92f, 0.72f, 0.32f)));
        CreateSprite("Tile_Wall_ClockEcho", MakeDepthWallTile(new Color(0.34f, 0.07f, 0.42f), new Color(0.68f, 0.18f, 0.76f), new Color(0.16f, 0.03f, 0.22f), new Color(1f, 0.45f, 0.95f)));

        // Entidades y props (128x128)
        CreateSprite("Sprite_Player", MakeDetailedPlayerSprite());
        CreateSprite("Sprite_Seed", MakeGlowingSeedSprite());
        CreateSprite("Sprite_RuneStone", MakeDetailedRuneStoneSprite());
        CreateSprite("Sprite_Gear", MakeDetailedGearSprite(new Color(1f, 0.80f, 0.28f), new Color(0.72f, 0.48f, 0.14f)));
        CreateSprite("Sprite_MoonCrystal", MakeDetailedCrystalSprite(new Color(0.42f, 0.88f, 1f), new Color(0.92f, 0.99f, 1f)));
        CreateSprite("Sprite_Pendulum", MakeDetailedPendulumSprite(new Color(1f, 0.78f, 0.30f), new Color(0.90f, 0.40f, 1f)));
        CreateSprite("Sprite_Key", MakeDetailedKeySprite(new Color(1f, 0.86f, 0.35f)));
        CreateSprite("Sprite_Pedestal", MakeDetailedPedestalSprite());
        CreateSprite("Sprite_PressurePlate", MakeDetailedPlateSprite());
        CreateSprite("Sprite_Door", MakeDetailedGateSprite());
        CreateSprite("Sprite_TreeTrunk", MakeDetailedTrunkSprite());
        CreateSprite("Sprite_TreeCanopy", MakeDetailedCanopySprite());
        CreateSprite("Sprite_ClockFace", MakeDetailedClockFaceSprite());
        CreateSprite("Sprite_ClockHand", MakeDetailedClockHandSprite());
        CreateSprite("Sprite_ClockRing", MakeDetailedGearSprite(new Color(0.94f, 0.76f, 0.34f), new Color(0.58f, 0.40f, 0.14f)));
        CreateSprite("Sprite_ShadowOrb", MakeDetailedShadowOrbSprite());
        CreateSprite("Sprite_Mirror", MakeDetailedMirrorSprite());
        CreateSprite("Sprite_Portal", MakeDetailedPortalSprite());
        CreateSprite("Sprite_SoftAura", MakeNoShiftAuraSprite());
        CreateSprite("Sprite_ShockwaveRing", MakeHollowGlowRingSprite());
        CreateSprite("Sprite_ShadowOval", MakeSoftShadowOvalSprite());
        CreateSprite("Sprite_ParticleSoft", MakeSoftGlowDotSprite());
        CreateSprite("Sprite_Lantern", MakeLanternSprite());
        CreateSprite("Sprite_MushroomEcho", MakeMushroomSprite());
        CreateSprite("Sprite_AutumnBush", MakeAutumnBushSprite());
        CreateSprite("Sprite_Candelabra", MakeCandelabraSprite());
        CreateSprite("Sprite_FloorRune", MakeFloorRuneSprite());

        // UI sprites (redondeados 9-slice + Sol/Luna)
        CreateSprite("Sprite_PanelRounded", MakeRoundedBoxSprite(128, 22, 3, new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0.35f)));
        CreateSprite("Sprite_ButtonRounded", MakeRoundedBoxSprite(128, 18, 3, new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0.55f)));
        CreateSprite("Sprite_SunIcon", MakeSunIconSprite());
        CreateSprite("Sprite_MoonIcon", MakeMoonIconSprite());
        CreateSprite("Sprite_White", MakeSolidSprite(Color.white));

        AssetDatabase.Refresh();

        HashSet<string> slicedUI = new HashSet<string> { "Sprite_PanelRounded", "Sprite_ButtonRounded" };
        HashSet<string> tileSet = new HashSet<string>
        {
            "Tile_Floor_GardenReal", "Tile_Path_GardenReal", "Tile_Floor_GardenEcho",
            "Tile_Wall_GardenReal", "Tile_River_Real", "Tile_Bridge_Echo", "Tile_Wall_GardenEcho",
            "Tile_Floor_ClockReal", "Tile_Carpet_ClockReal", "Tile_Floor_ClockEcho",
            "Tile_Wall_ClockReal", "Tile_Wall_ClockEcho"
        };

        foreach (string key in new List<string>(_sprites.Keys))
        {
            string path = $"{SpritesFolder}/{key}.png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = key == "Sprite_White" ? 32f : 128f;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (slicedUI.Contains(key))
                {
                    importer.spriteBorder = new Vector4(26, 26, 26, 26);
                }
                importer.SaveAndReimport();
            }

            _sprites[key] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        foreach (string name in tileSet)
        {
            string tilePath = $"{TilesFolder}/{name}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, tilePath);
            }

            tile.sprite = _sprites[name];
            tile.color = Color.white;
            tile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(tile);
            _tiles[name] = tile;
        }
    }

    private static void CreateSprite(string name, Texture2D tex)
    {
        byte[] png = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);
        File.WriteAllBytes($"{SpritesFolder}/{name}.png", png);
        _sprites[name] = null;
    }

    private static Texture2D NewTex(int size = 128)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(new Color[size * size]);
        return tex;
    }

    private static Texture2D MakeSolidSprite(Color c)
    {
        Texture2D tex = NewTex(32);
        Color[] cols = new Color[32 * 32];
        for (int i = 0; i < cols.Length; i++) cols[i] = c;
        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeOrganicGrassTile(Color baseCol, Color midCol, Color accentCol, int seed)
    {
        Texture2D tex = NewTex(128);
        System.Random rng = new System.Random(seed);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float n = Mathf.PerlinNoise((x + seed * 17) * 0.08f, (y + seed * 31) * 0.08f);
                Color c = Color.Lerp(baseCol, midCol, n);
                float tuft = Mathf.PerlinNoise((x + seed * 5) * 0.25f, (y + seed * 9) * 0.25f);
                if (tuft > 0.78f) c = Color.Lerp(c, accentCol, 0.32f);
                if (rng.Next(260) == 0) c = Color.Lerp(c, accentCol, 0.65f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCobblestoneTile(Color stone, Color mortar, Color hi)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                int row = y / 32;
                int sx = (x + (row % 2) * 32) % 64;
                int sy = y % 32;
                bool isMortar = sx < 4 || sy < 4 || sx > 60 || sy > 28;
                float n = Mathf.PerlinNoise(x * 0.1f, y * 0.1f);
                Color c = isMortar ? mortar : Color.Lerp(stone, hi, n * 0.45f);
                if (!isMortar && sy > 24) c = Color.Lerp(c, hi, 0.3f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDepthWallTile(Color mid, Color topFace, Color shadow, Color trim)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                Color c;
                if (y >= 34)
                {
                    // Parte superior iluminada con borde ornamental
                    c = Color.Lerp(topFace, mid, 0.25f + n * 0.2f);
                    if (x < 6 || x > 121 || y > 121 || y < 40) c = trim;
                    if (x < 3 || x > 124 || y > 124) c = shadow;
                }
                else
                {
                    // Cara frontal sombreada para sensación 2.5D top-down
                    c = Color.Lerp(shadow, mid, ((float)y / 34f) * 0.7f + n * 0.15f);
                    if (x % 32 < 3) c = Color.Lerp(c, shadow, 0.5f);
                    if (y < 4) c = shadow * 0.75f;
                }
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakePainterlyRiverTile(Color deep, Color mid, Color foam)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float bankDist = Mathf.Min(x, 127 - x) / 18f;
                float wave = Mathf.Sin(y * 0.16f + Mathf.Sin(x * 0.1f) * 2.4f);
                float shimmer = Mathf.PerlinNoise(x * 0.14f, y * 0.08f);
                Color c = Color.Lerp(deep, mid, shimmer * 0.75f);
                if (wave > 0.78f) c = Color.Lerp(c, foam, 0.55f);
                if (bankDist < 1f) c = Color.Lerp(foam, c, bankDist);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSpectralBridgeTile(Color plank, Color glow)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                bool isRail = x < 10 || x > 117;
                bool isGap = (y % 22) < 4;
                float centerGlow = 1f - Mathf.Abs(x - 64f) / 64f;
                if (isRail)
                {
                    tex.SetPixel(x, y, glow);
                }
                else if (isGap)
                {
                    tex.SetPixel(x, y, new Color(glow.r, glow.g, glow.b, 0.18f));
                }
                else
                {
                    Color c = Color.Lerp(plank, glow, centerGlow * 0.45f);
                    c.a = 0.92f;
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeMarbleFloorTile(Color a, Color b, Color goldVein)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                bool alt = ((x / 64) + (y / 64)) % 2 == 0;
                float vein = Mathf.PerlinNoise(x * 0.07f + 4f, y * 0.07f + 2f);
                Color c = alt ? a : b;
                if (Mathf.Abs(vein - 0.5f) < 0.025f) c = Color.Lerp(c, goldVein, 0.35f);
                if (x % 64 < 2 || y % 64 < 2) c = Color.Lerp(c, goldVein, 0.42f);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCarpetTile(Color crimson, Color gold)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 127 - y));
                Color c = crimson;
                if (edge >= 6 && edge <= 13) c = gold;
                else if ((x + y) % 24 < 3 && edge > 18) c = Color.Lerp(crimson, gold, 0.25f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCosmicFloorTile(Color bg, Color nebula, Color star, int seed)
    {
        Texture2D tex = NewTex(128);
        System.Random rng = new System.Random(seed);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float n = Mathf.PerlinNoise((x + seed) * 0.045f, (y + seed) * 0.045f);
                Color c = Color.Lerp(bg, nebula * 0.35f, Mathf.Clamp01((n - 0.42f) * 2.2f));
                int r = rng.Next(450);
                if (r == 0) c = Color.white;
                else if (r < 4) c = Color.Lerp(c, star, 0.6f);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedPlayerSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                // Capa/túnica fluida con brillo en los bordes
                float bx = (x - 64f) / 38f;
                float by = (y - 54f) / 44f;
                float bodyD = Mathf.Sqrt(bx * bx + by * by);
                if (bodyD <= 1f)
                {
                    Color cloak = Color.Lerp(new Color(0.14f, 0.22f, 0.42f), new Color(0.32f, 0.50f, 0.78f), (float)y / 128f);
                    if (bodyD > 0.84f) cloak = new Color(0.98f, 0.86f, 0.48f); // Ribete dorado
                    tex.SetPixel(x, y, cloak);
                }

                // Bufanda dorada cálida
                float scy = (y - 66f) / 10f;
                float scx = (x - 64f) / 32f;
                if (scx * scx + scy * scy <= 1f)
                {
                    tex.SetPixel(x, y, Color.Lerp(new Color(0.95f, 0.62f, 0.18f), new Color(1f, 0.86f, 0.42f), (y - 56f) / 20f));
                }

                // Capucha redondeada
                float hx = (x - 64f) / 26f;
                float hy = (y - 86f) / 26f;
                float headD = Mathf.Sqrt(hx * hx + hy * hy);
                if (headD <= 1f)
                {
                    Color hood = headD > 0.80f
                        ? new Color(0.28f, 0.44f, 0.72f)
                        : new Color(0.08f, 0.10f, 0.18f);
                    tex.SetPixel(x, y, hood);
                }

                // Ojos luminosos cian con halo
                float e1 = Vector2.Distance(new Vector2(x, y), new Vector2(54, 86));
                float e2 = Vector2.Distance(new Vector2(x, y), new Vector2(74, 86));
                float eyeD = Mathf.Min(e1, e2);
                if (eyeD < 6.5f)
                {
                    Color eyeCol = eyeD < 3.6f ? Color.white : new Color(0.35f, 0.96f, 1f);
                    tex.SetPixel(x, y, eyeCol);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeGlowingSeedSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = (x - 64f) / 32f;
                float dy = (y - 64f) / 44f;
                float taper = 1f - Mathf.Clamp01((y - 64f) / 60f) * 0.45f;
                float d = Mathf.Sqrt((dx / taper) * (dx / taper) + dy * dy);
                if (d <= 1.25f)
                {
                    if (d <= 0.85f)
                    {
                        Color c = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.35f), d / 0.85f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        float halo = 1f - (d - 0.85f) / 0.4f;
                        tex.SetPixel(x, y, new Color(0.45f, 1f, 0.82f, halo * 0.65f));
                    }
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedRuneStoneSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = Mathf.Abs(x - 64f);
                float dy = Mathf.Abs(y - 64f);
                if (dx <= 40 && dy <= 44 && dx + dy <= 68)
                {
                    Color c = Color.Lerp(new Color(0.36f, 0.40f, 0.48f), new Color(0.56f, 0.60f, 0.68f), (float)y / 128f);
                    if (dx > 34 || dy > 38 || dx + dy > 62) c = new Color(0.22f, 0.25f, 0.32f);
                    if ((dx < 5 && dy < 24) || (Mathf.Abs(dx - dy) < 4f && dy < 20) || (Mathf.Abs(dy - 14) < 3.5f && dx < 16))
                    {
                        c = new Color(0.32f, 0.96f, 1f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedGearSprite(Color bright, Color dark)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = x - 64f;
                float dy = y - 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);
                float tooth = Mathf.Sin(angle * 8f) > 0.2f ? 52f : 40f;
                if (r <= tooth && r >= 16f)
                {
                    Color c = Color.Lerp(dark, bright, (r - 16f) / 36f);
                    if (r < 22f || r > tooth - 4f) c = Color.Lerp(c, Color.white, 0.25f);
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedCrystalSprite(Color outer, Color inner)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = Mathf.Abs(x - 64f) / 28f;
                float dy = Mathf.Abs(y - 64f) / 50f;
                float d = dx * 1.15f + dy;
                if (d <= 1.18f)
                {
                    if (d <= 1f)
                    {
                        Color c = Color.Lerp(inner, outer, d);
                        if (x < 64) c = Color.Lerp(c, Color.white, 0.22f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(outer.r, outer.g, outer.b, (1.18f - d) * 3f));
                    }
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedPendulumSprite(Color gold, Color gem)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (Mathf.Abs(x - 64) <= 4 && y >= 48 && y <= 112)
                {
                    tex.SetPixel(x, y, gold);
                }

                float r = Vector2.Distance(new Vector2(x, y), new Vector2(64, 42));
                if (r <= 26f)
                {
                    Color c = r <= 15f ? Color.Lerp(Color.white, gem, r / 15f) : gold;
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedKeySprite(Color gold)
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(40, 64));
                if (r <= 24f && r >= 12f) tex.SetPixel(x, y, Color.Lerp(gold, Color.white, (r - 12f) / 24f));
                if (x >= 56 && x <= 108 && y >= 58 && y <= 70) tex.SetPixel(x, y, gold);
                if ((x >= 86 && x <= 94 && y >= 38 && y <= 58) || (x >= 98 && x <= 106 && y >= 44 && y <= 58))
                    tex.SetPixel(x, y, gold);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedPedestalSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
                if (r <= 56f)
                {
                    Color c = new Color(0.42f, 0.44f, 0.50f);
                    if (r > 44f) c = new Color(0.86f, 0.86f, 0.92f);
                    else if (r > 32f && r <= 38f) c = Color.white;
                    else if (r < 22f) c = new Color(0.24f, 0.25f, 0.30f);
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedPlateSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (x >= 14 && x <= 113 && y >= 14 && y <= 113)
                {
                    bool outer = x < 24 || x > 103 || y < 24 || y > 103;
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
                    Color c = outer ? Color.white : new Color(0.62f, 0.68f, 0.78f);
                    if (Mathf.Abs(r - 24f) < 4f) c = Color.white;
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedGateSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                bool frame = x < 14 || x > 113 || y < 14 || y > 113;
                bool crossBar = Mathf.Abs(y - 64) < 6;
                bool verticalBar = (x % 24) < 8;
                if (frame || crossBar || verticalBar)
                {
                    Color c = frame ? Color.white : new Color(0.82f, 0.84f, 0.90f);
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedTrunkSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
                if (r <= 42f)
                {
                    float bark = Mathf.PerlinNoise(x * 0.2f, y * 0.08f);
                    Color c = Color.Lerp(new Color(0.28f, 0.16f, 0.08f), new Color(0.48f, 0.30f, 0.16f), bark);
                    if (r > 35f) c *= 0.75f;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedCanopySprite()
    {
        Texture2D tex = NewTex(128);
        Vector3[] lobes =
        {
            new Vector3(64, 68, 32), new Vector3(38, 58, 26), new Vector3(90, 58, 26),
            new Vector3(48, 88, 26), new Vector3(80, 88, 26), new Vector3(64, 44, 24)
        };
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float bestShade = -1f;
                for (int i = 0; i < lobes.Length; i++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(lobes[i].x, lobes[i].y));
                    if (d <= lobes[i].z)
                    {
                        float shade = Mathf.Lerp(1f, 0.65f, d / lobes[i].z) * Mathf.Lerp(0.8f, 1.05f, (float)y / 128f);
                        if (shade > bestShade) bestShade = shade;
                    }
                }
                if (bestShade > 0f)
                {
                    float s = Mathf.Clamp01(bestShade);
                    tex.SetPixel(x, y, new Color(s, s, s, 1f));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedClockFaceSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = x - 64f;
                float dy = y - 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r <= 58f)
                {
                    Color c = Color.Lerp(new Color(0.96f, 0.92f, 0.80f), new Color(0.84f, 0.78f, 0.64f), r / 58f);
                    if (r > 50f) c = new Color(0.96f, 0.78f, 0.30f);
                    else if (r > 40f && r < 47f)
                    {
                        float a = Mathf.Atan2(dy, dx);
                        if (Mathf.Abs(Mathf.Sin(a * 6f)) < 0.13f) c = new Color(0.24f, 0.18f, 0.14f);
                    }
                    else if (r < 6f) c = new Color(0.95f, 0.75f, 0.25f);
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedClockHandSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 60; y < 114; y++)
        {
            float halfW = Mathf.Lerp(5f, 1.5f, (y - 60f) / 54f);
            for (int x = 58; x <= 70; x++)
            {
                if (Mathf.Abs(x - 64f) <= halfW)
                {
                    tex.SetPixel(x, y, new Color(0.18f, 0.12f, 0.10f));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedShadowOrbSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
                if (r <= 52f)
                {
                    Color c;
                    if (r < 12f) c = Color.Lerp(Color.white, new Color(1f, 0.22f, 0.55f), r / 12f);
                    else if (r < 34f) c = new Color(0.10f, 0.02f, 0.16f, 1f);
                    else
                    {
                        float edge = 1f - (r - 34f) / 18f;
                        c = new Color(0.95f, 0.16f, 0.75f, edge * 0.9f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedMirrorSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = (x - 64f) / 36f;
                float dy = (y - 64f) / 52f;
                float d = dx * dx + dy * dy;
                if (d <= 1f)
                {
                    Color c = d > 0.74f
                        ? new Color(0.98f, 0.80f, 0.34f)
                        : Color.Lerp(new Color(0.45f, 0.96f, 1f), new Color(0.76f, 0.28f, 1f), (float)y / 128f);
                    if (d < 0.7f && Mathf.Abs((x - 52) - (y - 64) * 0.5f) < 6)
                        c = Color.Lerp(c, Color.white, 0.45f);
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeDetailedPortalSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = x - 64f;
                float dy = y - 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r <= 56f)
                {
                    float a = Mathf.Atan2(dy, dx);
                    float swirl = 0.5f + 0.5f * Mathf.Sin(r * 0.25f - a * 3f);
                    float alpha = Mathf.Clamp01(1f - (r / 56f) * 0.85f);
                    Color c = Color.Lerp(new Color(0.25f, 0.95f, 1f), Color.white, swirl * 0.65f);
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeNoShiftAuraSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 127 - y));
                bool hatch = ((x + y) % 24) < 3;
                float a = edge < 8 ? 0.92f : (hatch ? 0.36f : 0.20f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeHollowGlowRingSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
                float distToRing = Mathf.Abs(r - 48f);
                if (distToRing < 12f)
                {
                    float a = Mathf.Pow(1f - distToRing / 12f, 2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSoftShadowOvalSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = (x - 64f) / 48f;
                float dy = (y - 64f) / 26f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < 1f)
                {
                    float a = Mathf.Pow(1f - d, 1.8f) * 0.52f;
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSoftGlowDotSprite()
    {
        Texture2D tex = NewTex(64);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)) / 30f;
                if (r < 1f)
                {
                    float a = Mathf.Pow(1f - r, 2.2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeLanternSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (Mathf.Abs(x - 64) <= 6 && y >= 18 && y <= 82)
                    tex.SetPixel(x, y, new Color(0.28f, 0.20f, 0.14f));
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(64, 86));
                if (r <= 18f)
                    tex.SetPixel(x, y, Color.Lerp(Color.white, new Color(1f, 0.78f, 0.28f), r / 18f));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeMushroomSprite()
    {
        Texture2D tex = NewTex(128);
        Vector3[] caps = { new Vector3(54, 68, 22), new Vector3(80, 56, 16) };
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if ((Mathf.Abs(x - 54) < 6 && y >= 34 && y <= 66) || (Mathf.Abs(x - 80) < 4 && y >= 32 && y <= 54))
                    tex.SetPixel(x, y, new Color(0.75f, 0.92f, 0.98f));

                foreach (Vector3 cap in caps)
                {
                    float dx = (x - cap.x) / cap.z;
                    float dy = (y - cap.y) / (cap.z * 0.7f);
                    if (dy >= -0.15f && dx * dx + dy * dy <= 1f)
                    {
                        tex.SetPixel(x, y, Color.Lerp(new Color(0.18f, 0.76f, 0.95f), new Color(0.65f, 1f, 1f), dy + 0.2f));
                    }
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeAutumnBushSprite()
    {
        Texture2D tex = NewTex(128);
        Vector3[] puffs = { new Vector3(64, 64, 30), new Vector3(44, 58, 22), new Vector3(84, 58, 22), new Vector3(64, 78, 20) };
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                foreach (Vector3 p in puffs)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(p.x, p.y));
                    if (d <= p.z)
                    {
                        Color c = Color.Lerp(new Color(0.88f, 0.48f, 0.16f), new Color(0.55f, 0.24f, 0.10f), d / p.z);
                        tex.SetPixel(x, y, c);
                        break;
                    }
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeCandelabraSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                if (Mathf.Abs(x - 64) <= 5 && y >= 22 && y <= 84)
                    tex.SetPixel(x, y, new Color(0.90f, 0.72f, 0.28f));
                if (Mathf.Abs(y - 70) <= 4 && x >= 42 && x <= 86)
                    tex.SetPixel(x, y, new Color(0.90f, 0.72f, 0.28f));
                float f1 = Vector2.Distance(new Vector2(x, y), new Vector2(64, 92));
                float f2 = Vector2.Distance(new Vector2(x, y), new Vector2(44, 82));
                float f3 = Vector2.Distance(new Vector2(x, y), new Vector2(84, 82));
                float fm = Mathf.Min(f1, Mathf.Min(f2, f3));
                if (fm <= 10f) tex.SetPixel(x, y, Color.Lerp(Color.white, new Color(1f, 0.72f, 0.22f), fm / 10f));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeFloorRuneSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = x - 64f;
                float dy = y - 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool ring = Mathf.Abs(r - 48f) < 3f || Mathf.Abs(r - 30f) < 2.2f;
                bool cross = r < 48f && (Mathf.Abs(dx) < 2f || Mathf.Abs(dy) < 2f);
                if (ring || cross)
                {
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.55f));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeRoundedBoxSprite(int size, int radius, int borderThickness, Color fill, Color border)
    {
        Texture2D tex = NewTex(size);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - (size - 1) * 0.5f) - (size * 0.5f - radius));
                float dy = Mathf.Max(0f, Mathf.Abs(y - (size - 1) * 0.5f) - (size * 0.5f - radius));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist <= radius)
                {
                    bool isBorder = dist >= radius - borderThickness;
                    tex.SetPixel(x, y, isBorder ? border : fill);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeSunIconSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = x - 64f;
                float dy = y - 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                bool ray = r >= 34f && r <= 54f && Mathf.Sin(a * 8f) > 0.62f;
                if (r <= 28f || ray)
                {
                    tex.SetPixel(x, y, Color.white);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeMoonIconSprite()
    {
        Texture2D tex = NewTex(128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float rMain = Vector2.Distance(new Vector2(x, y), new Vector2(60, 64));
                float rCut = Vector2.Distance(new Vector2(x, y), new Vector2(78, 72));
                if (rMain <= 42f && rCut >= 34f)
                {
                    tex.SetPixel(x, y, Color.white);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    // =========================================================================
    // ESCENA 0: 00_MainMenu (FONDO VIVO DÍA / NOCHE + UI REDONDEADA PULIDA)
    // =========================================================================

    private static void BuildMainMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateMainCamera(new Color(0.05f, 0.06f, 0.12f, 1f), 5.6f, addFollow: false);
        CreateGlobalPostVolume();
        CreateAudioAndFadeManagers();
        CreateEventSystem();

        // Luz Global suave para el fondo animado 2D
        GameObject bgLight = new GameObject("Global Light 2D");
        Light2D globalLight = bgLight.AddComponent<Light2D>();
        globalLight.lightType = Light2D.LightType.Global;
        globalLight.color = new Color(0.85f, 0.88f, 0.96f, 1f);
        globalLight.intensity = 0.72f;

        // Fondo vivo 2D dividido: Izquierda = Jardín Otoñal, Derecha = Observatorio de Ecos
        GameObject backdrop = new GameObject("LiveMenuBackdrop");
        Tilemap bgTiles = CreateTilemapLayer(backdrop.transform, "MenuFloor", 0, -10, addCollider: false);
        for (int x = -11; x <= 11; x++)
        {
            for (int y = -7; y <= 7; y++)
            {
                bgTiles.SetTile(new Vector3Int(x, y, 0), x < 0 ? _tiles["Tile_Floor_GardenReal"] : _tiles["Tile_Floor_ClockEcho"]);
            }
        }

        // Decoración lado Día (Izquierda)
        CreateProp(backdrop.transform, "MenuTree", new Vector3(-6.2f, -0.5f, 0f), "Sprite_TreeCanopy", new Color(0.88f, 0.62f, 0.28f, 0.95f), 2.8f, 2);
        CreateProp(backdrop.transform, "MenuLantern", new Vector3(-4.2f, -2.4f, 0f), "Sprite_Lantern", Color.white, 1.0f, 3);
        CreatePointLight(backdrop.transform, "MenuWarmLight", new Vector3(-4.8f, 0.2f, 0f), new Color(1f, 0.72f, 0.30f), 1.6f, 9f);
        CreateAmbientParticles(backdrop.transform, "MenuPetals", new Vector3(-5f, 0f, 0f), new Vector2(9f, 10f), new Color(1f, 0.80f, 0.35f, 0.75f), 14f);

        // Decoración lado Noche / Ecos (Derecha)
        CreateProp(backdrop.transform, "MenuClockBg", new Vector3(6.2f, 0.2f, 0f), "Sprite_ClockRing", new Color(0.75f, 0.45f, 1f, 0.55f), 2.8f, 2);
        CreateProp(backdrop.transform, "MenuMushroom", new Vector3(4.5f, -2.4f, 0f), "Sprite_MushroomEcho", Color.white, 1.05f, 3);
        CreatePointLight(backdrop.transform, "MenuEchoLight", new Vector3(4.8f, 0.2f, 0f), new Color(0.32f, 0.85f, 1f), 1.65f, 9f);
        CreateAmbientParticles(backdrop.transform, "MenuSpores", new Vector3(5f, 0f, 0f), new Vector2(9f, 10f), new Color(0.45f, 0.92f, 1f, 0.78f), 16f);

        // Canvas Menú Principal
        GameObject canvasObj = CreateUICanvas("MainMenuCanvas");
        MainMenuUI menuUI = canvasObj.AddComponent<MainMenuUI>();

        // Velo sutil para máxima legibilidad de textos sobre el fondo vivo
        Image dimOverlay = CreateUIImage(canvasObj.transform, "DimOverlay", "Sprite_White", new Color(0.03f, 0.04f, 0.09f, 0.48f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dimOverlay.raycastTarget = false;

        // Título flotante con FloatingEffect
        TMP_Text title = CreateTMPText(canvasObj.transform, "Title", "ECOS DEL UMBRAL", 72, FontStyles.Bold, new Color(1f, 0.95f, 0.80f, 1f),
            new Vector2(0.5f, 0.83f), new Vector2(0.5f, 0.83f), Vector2.zero, new Vector2(1050, 100));
        FloatingEffect titleFloat = title.gameObject.AddComponent<FloatingEffect>();
        SetSerializedField(titleFloat, "amplitude", 9f);
        SetSerializedField(titleFloat, "frequency", 1.8f);
        SetSerializedField(titleFloat, "useUnscaledTime", true);

        CreateTMPText(canvasObj.transform, "Subtitle", "Dos mundos superpuestos. Un solo camino hacia la luz.", 24, FontStyles.Italic, new Color(0.76f, 0.91f, 1f, 0.94f),
            new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(960, 48));

        // Panel Principal (tarjeta redondeada estilo cristal oscuro)
        GameObject mainPanel = CreateRoundedPanel(canvasObj.transform, "MainButtonsPanel", new Color(0.07f, 0.09f, 0.16f, 0.86f), new Vector2(460, 360), new Vector2(0, -55));
        Button btnPlay = CreateRoundedButton(mainPanel.transform, "BtnJugar", "JUGAR", new Vector2(0, 108), new Vector2(340, 60), new Color(0.88f, 0.56f, 0.20f, 1f));
        Button btnLevels = CreateRoundedButton(mainPanel.transform, "BtnNiveles", "SELECCIONAR NIVEL", new Vector2(0, 34), new Vector2(340, 54), new Color(0.18f, 0.56f, 0.80f, 1f));
        Button btnControls = CreateRoundedButton(mainPanel.transform, "BtnControles", "CONTROLES", new Vector2(0, -38), new Vector2(340, 54), new Color(0.30f, 0.35f, 0.52f, 1f));
        Button btnQuit = CreateRoundedButton(mainPanel.transform, "BtnSalir", "SALIR", new Vector2(0, -110), new Vector2(340, 52), new Color(0.58f, 0.22f, 0.28f, 1f));

        UnityEventTools.AddPersistentListener(btnPlay.onClick, menuUI.PlayFromStart);
        UnityEventTools.AddPersistentListener(btnLevels.onClick, menuUI.ShowLevelSelectPanel);
        UnityEventTools.AddPersistentListener(btnControls.onClick, menuUI.ShowControlsPanel);
        UnityEventTools.AddPersistentListener(btnQuit.onClick, menuUI.QuitGame);

        // Panel Selector de Nivel
        GameObject levelPanel = CreateRoundedPanel(canvasObj.transform, "LevelSelectPanel", new Color(0.07f, 0.09f, 0.16f, 0.92f), new Vector2(560, 380), new Vector2(0, -55));
        CreateTMPText(levelPanel.transform, "Heading", "SELECCIONAR NIVEL", 30, FontStyles.Bold, new Color(1f, 0.92f, 0.72f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 132), new Vector2(480, 46));
        Button btnL1 = CreateRoundedButton(levelPanel.transform, "BtnNivel1", "Nivel 1: El Jardín Olvidado", new Vector2(0, 48), new Vector2(440, 66), new Color(0.80f, 0.50f, 0.20f, 1f));
        Button btnL2 = CreateRoundedButton(levelPanel.transform, "BtnNivel2", "Nivel 2: El Observatorio Astral", new Vector2(0, -36), new Vector2(440, 66), new Color(0.56f, 0.26f, 0.80f, 1f));
        Button btnBackLevels = CreateRoundedButton(levelPanel.transform, "BtnVolverNiveles", "VOLVER", new Vector2(0, -126), new Vector2(250, 50), new Color(0.30f, 0.35f, 0.48f, 1f));

        UnityEventTools.AddPersistentListener(btnL1.onClick, menuUI.LoadLevel1);
        UnityEventTools.AddPersistentListener(btnL2.onClick, menuUI.LoadLevel2);
        UnityEventTools.AddPersistentListener(btnBackLevels.onClick, menuUI.ShowMainPanel);

        // Panel Controles
        GameObject controlsPanel = CreateRoundedPanel(canvasObj.transform, "ControlsPanel", new Color(0.07f, 0.09f, 0.16f, 0.92f), new Vector2(660, 400), new Vector2(0, -55));
        CreateTMPText(controlsPanel.transform, "Heading", "CONTROLES", 30, FontStyles.Bold, new Color(1f, 0.92f, 0.72f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 148), new Vector2(520, 45));
        CreateTMPText(controlsPanel.transform, "Body",
            "WASD / Flechas  —  Moverse en 8 direcciones\n" +
            "ESPACIO  —  Cambiar entre Mundo Real y Mundo de los Ecos\n" +
            "E  —  Recoger, soltar, colocar en pedestal o abrir puertas\n" +
            "R  —  Reiniciar nivel actual\n" +
            "ESC  —  Pausar / Reanudar\n\n" +
            "Consejo: El objeto en tu mano viaja contigo entre dimensiones.",
            22, FontStyles.Normal, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(590, 220));
        Button btnBackControls = CreateRoundedButton(controlsPanel.transform, "BtnVolverControles", "VOLVER", new Vector2(0, -142), new Vector2(250, 50), new Color(0.30f, 0.35f, 0.48f, 1f));
        UnityEventTools.AddPersistentListener(btnBackControls.onClick, menuUI.ShowMainPanel);

        levelPanel.SetActive(false);
        controlsPanel.SetActive(false);

        SetSerializedField(menuUI, "mainButtonsPanel", mainPanel);
        SetSerializedField(menuUI, "levelSelectPanel", levelPanel);
        SetSerializedField(menuUI, "controlsPanel", controlsPanel);

        EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/00_MainMenu.unity");
    }

    // =========================================================================
    // ESCENA 1: 01_Nivel_Jardin ("El Jardín Olvidado") — EXPANDIDO + MINI-PUZZLES
    // =========================================================================

    private static void BuildLevel1JardinScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = CreateMainCamera(new Color(0.05f, 0.08f, 0.14f, 1f), 6.5f, addFollow: true);
        CreateGlobalPostVolume();
        CreateAudioAndFadeManagers();
        CreateEventSystem();

        GameObject globalLightObj = new GameObject("Global Light 2D");
        Light2D globalLight = globalLightObj.AddComponent<Light2D>();
        globalLight.lightType = Light2D.LightType.Global;
        globalLight.color = new Color(1f, 0.92f, 0.78f, 1f);
        globalLight.intensity = 0.88f;

        GameObject realRoot = new GameObject("RealWorldRoot");
        GameObject echoRoot = new GameObject("EchoWorldRoot");

        Tilemap realFloor = CreateTilemapLayer(realRoot.transform, "Real_Floor", 0, -10, addCollider: false);
        Tilemap realWalls = CreateTilemapLayer(realRoot.transform, "Real_Walls", 7, 0, addCollider: false);
        Tilemap echoFloor = CreateTilemapLayer(echoRoot.transform, "Echo_Floor", 0, -9, addCollider: false);
        Tilemap echoWalls = CreateTilemapLayer(echoRoot.transform, "Echo_Walls", 8, 0, addCollider: false);

        // Mapa amplio en cruz (47x27): Centro + Ala Oeste (ríos+llave+puerta) + Ala Norte (laberinto+placa) + Ala Este (llave+puerta+piedra+placa+bóveda)
        for (int x = -23; x <= 23; x++)
        {
            for (int y = -7; y <= 19; y++)
            {
                bool hub = x >= -5 && x <= 5 && y >= -4 && y <= 4;
                bool west = x >= -22 && x <= -6 && y >= -5 && y <= 5;
                bool north = x >= -7 && x <= 7 && y >= 5 && y <= 17;
                bool east = x >= 6 && x <= 22 && y >= -5 && y <= 5;

                bool walkable = hub || west || north || east;

                bool isStonePath = (hub && (Mathf.Abs(x) <= 1 || Mathf.Abs(y) <= 1)) ||
                                   (west && (y == 0 || y == 3 || y == -3)) ||
                                   (east && (y == 0 || y == 4 || y == -4)) ||
                                   (north && (x == 0 || x == -1 || y == 11));

                realFloor.SetTile(new Vector3Int(x, y, 0), isStonePath ? _tiles["Tile_Path_GardenReal"] : _tiles["Tile_Floor_GardenReal"]);
                echoFloor.SetTile(new Vector3Int(x, y, 0), _tiles["Tile_Floor_GardenEcho"]);

                if (!walkable)
                {
                    realWalls.SetTile(new Vector3Int(x, y, 0), _tiles["Tile_Wall_GardenReal"]);
                    echoWalls.SetTile(new Vector3Int(x, y, 0), _tiles["Tile_Wall_GardenEcho"]);
                }
            }
        }

        // Separadores Hub <-> Alas
        for (int y = -5; y <= 5; y++)
        {
            if (y == 0 || y == 1) continue;
            realWalls.SetTile(new Vector3Int(-6, y, 0), _tiles["Tile_Wall_GardenReal"]);
            echoWalls.SetTile(new Vector3Int(-6, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            realWalls.SetTile(new Vector3Int(6, y, 0), _tiles["Tile_Wall_GardenReal"]);
            echoWalls.SetTile(new Vector3Int(6, y, 0), _tiles["Tile_Wall_GardenEcho"]);
        }

        for (int x = -7; x <= 7; x++)
        {
            if (x == 0 || x == -1) continue;
            realWalls.SetTile(new Vector3Int(x, 5, 0), _tiles["Tile_Wall_GardenReal"]);
            echoWalls.SetTile(new Vector3Int(x, 5, 0), _tiles["Tile_Wall_GardenEcho"]);
        }

        // =====================================================================
        // ALA OESTE: Ríos/Puentes + Isla con Obstáculos + LlaveJardin + LockedDoor + Laberinto final
        // =====================================================================
        for (int y = -5; y <= 5; y++)
        {
            // Río 1 en x = -8 (puentes fantasma en y = 3 y y = -3)
            realWalls.SetTile(new Vector3Int(-8, y, 0), _tiles["Tile_River_Real"]);
            if (y == 3 || y == -3) echoFloor.SetTile(new Vector3Int(-8, y, 0), _tiles["Tile_Bridge_Echo"]);
            else echoWalls.SetTile(new Vector3Int(-8, y, 0), _tiles["Tile_Wall_GardenEcho"]);

            // Barrera Echo en isla central x = -11 (abierta en Real y paso en Echo en y = -3)
            if (y != -3) echoWalls.SetTile(new Vector3Int(-11, y, 0), _tiles["Tile_Wall_GardenEcho"]);

            // Río 2 en x = -13 (puente fantasma superior en y = 3 y y = 4)
            realWalls.SetTile(new Vector3Int(-13, y, 0), _tiles["Tile_River_Real"]);
            if (y == 3 || y == 4) echoFloor.SetTile(new Vector3Int(-13, y, 0), _tiles["Tile_Bridge_Echo"]);
            else echoWalls.SetTile(new Vector3Int(-13, y, 0), _tiles["Tile_Wall_GardenEcho"]);

            // Muro del santuario oeste en x = -16 (puerta con llave en y = 3 en Real, bloqueada en Echo)
            if (y == 3)
            {
                echoWalls.SetTile(new Vector3Int(-16, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            }
            else
            {
                realWalls.SetTile(new Vector3Int(-16, y, 0), _tiles["Tile_Wall_GardenReal"]);
                echoWalls.SetTile(new Vector3Int(-16, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            }

            // Obstáculo alternado final dentro del santuario (x = -18 Real, x = -19 libre, x = -20 Echo)
            realWalls.SetTile(new Vector3Int(-18, y, 0), _tiles["Tile_Wall_GardenReal"]);
            if (y != 0 && y != 1) echoWalls.SetTile(new Vector3Int(-18, y, 0), _tiles["Tile_Wall_GardenEcho"]);

            echoWalls.SetTile(new Vector3Int(-20, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            if (y != -2 && y != -1) realWalls.SetTile(new Vector3Int(-20, y, 0), _tiles["Tile_Wall_GardenReal"]);
        }

        // Seto horizontal Real en la isla central (y = 0, x = -12..-9) + pilares decorativos sólidos
        for (int x = -12; x <= -9; x++)
        {
            realWalls.SetTile(new Vector3Int(x, 0, 0), _tiles["Tile_Wall_GardenReal"]);
        }
        realWalls.SetTile(new Vector3Int(-10, 2, 0), _tiles["Tile_Wall_GardenReal"]);
        echoWalls.SetTile(new Vector3Int(-10, -2, 0), _tiles["Tile_Wall_GardenEcho"]);

        // =====================================================================
        // ALA NORTE: Laberinto Alternado 5 capas + Mini-Puzzle Piedra de Musgo + Placa + Reja
        // =====================================================================
        for (int x = -7; x <= 7; x++)
        {
            // y = 7: Muro en Real, paso en Echo (x = -1, 0)
            realWalls.SetTile(new Vector3Int(x, 7, 0), _tiles["Tile_Wall_GardenReal"]);
            if (x != -1 && x != 0) echoWalls.SetTile(new Vector3Int(x, 7, 0), _tiles["Tile_Wall_GardenEcho"]);

            // y = 9: Muro en Echo, pasos laterales en Real (x = -5,-4 y x = 4,5)
            echoWalls.SetTile(new Vector3Int(x, 9, 0), _tiles["Tile_Wall_GardenEcho"]);
            bool realGapY9 = (x == -5 || x == -4 || x == 4 || x == 5);
            if (!realGapY9) realWalls.SetTile(new Vector3Int(x, 9, 0), _tiles["Tile_Wall_GardenReal"]);

            // y = 13: Muro sólido de la cámara final con LinkedDoor en x = 0 (Real) y bloqueado en Echo
            if (x == 0)
            {
                echoWalls.SetTile(new Vector3Int(x, 13, 0), _tiles["Tile_Wall_GardenEcho"]);
            }
            else
            {
                realWalls.SetTile(new Vector3Int(x, 13, 0), _tiles["Tile_Wall_GardenReal"]);
                echoWalls.SetTile(new Vector3Int(x, 13, 0), _tiles["Tile_Wall_GardenEcho"]);
            }

            // y = 15: Última barrera Real (cruzar en Echo en x = -1, 0)
            realWalls.SetTile(new Vector3Int(x, 15, 0), _tiles["Tile_Wall_GardenReal"]);
            if (x != -1 && x != 0) echoWalls.SetTile(new Vector3Int(x, 15, 0), _tiles["Tile_Wall_GardenEcho"]);
        }

        // Obstáculos intermedios en la cámara del laberinto (y = 10..12)
        for (int y = 10; y <= 12; y++)
        {
            echoWalls.SetTile(new Vector3Int(-2, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            echoWalls.SetTile(new Vector3Int(2, y, 0), _tiles["Tile_Wall_GardenEcho"]);
        }
        realWalls.SetTile(new Vector3Int(0, 11, 0), _tiles["Tile_Wall_GardenReal"]);

        // =====================================================================
        // ALA ESTE: Río interior + Llave de Hierro + Puerta + Piedra Rúnica + Placa Ecos + Reja + Obstáculo
        // =====================================================================
        // Río interior en x = 9 (y = 2..5) con puente Echo en (9, 4)
        for (int y = 2; y <= 5; y++)
        {
            realWalls.SetTile(new Vector3Int(9, y, 0), _tiles["Tile_River_Real"]);
            if (y == 4) echoFloor.SetTile(new Vector3Int(9, y, 0), _tiles["Tile_Bridge_Echo"]);
            else echoWalls.SetTile(new Vector3Int(9, y, 0), _tiles["Tile_Wall_GardenEcho"]);
        }

        // Mini-bóveda Noreste que guarda la PiedraRunica (x = 13..15, y = 2..5) cerrada por LockedDoor en (12, 4)
        for (int y = 2; y <= 5; y++)
        {
            if (y == 4)
            {
                echoWalls.SetTile(new Vector3Int(12, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            }
            else
            {
                realWalls.SetTile(new Vector3Int(12, y, 0), _tiles["Tile_Wall_GardenReal"]);
                echoWalls.SetTile(new Vector3Int(12, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            }
        }
        for (int x = 12; x <= 15; x++)
        {
            realWalls.SetTile(new Vector3Int(x, 1, 0), _tiles["Tile_Wall_GardenReal"]);
            echoWalls.SetTile(new Vector3Int(x, 1, 0), _tiles["Tile_Wall_GardenEcho"]);
        }

        // Barrera Echo horizontal separando el sur (y = -1, x = 7..15) con pasos Real en x = 8,9 y x = 13,14
        for (int x = 7; x <= 15; x++)
        {
            echoWalls.SetTile(new Vector3Int(x, -1, 0), _tiles["Tile_Wall_GardenEcho"]);
            if (x != 8 && x != 9 && x != 13 && x != 14)
            {
                realWalls.SetTile(new Vector3Int(x, -1, 0), _tiles["Tile_Wall_GardenReal"]);
            }
        }

        // Gran muro de bóveda Este en x = 16 (LinkedDoor en y = 0) + último obstáculo alternado en x = 18 / x = 20
        for (int y = -5; y <= 5; y++)
        {
            if (y == 0)
            {
                echoWalls.SetTile(new Vector3Int(16, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            }
            else
            {
                realWalls.SetTile(new Vector3Int(16, y, 0), _tiles["Tile_Wall_GardenReal"]);
                echoWalls.SetTile(new Vector3Int(16, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            }

            realWalls.SetTile(new Vector3Int(18, y, 0), _tiles["Tile_Wall_GardenReal"]);
            if (y != -2 && y != -1) echoWalls.SetTile(new Vector3Int(18, y, 0), _tiles["Tile_Wall_GardenEcho"]);

            echoWalls.SetTile(new Vector3Int(20, y, 0), _tiles["Tile_Wall_GardenEcho"]);
            if (y != 2 && y != 3) realWalls.SetTile(new Vector3Int(20, y, 0), _tiles["Tile_Wall_GardenReal"]);
        }

        // Hornear colisiones sólidas (Polygons) DESPUÉS de pintar todos los tiles
        BakeTilemapWallCollider(realWalls);
        BakeTilemapWallCollider(echoWalls);

        // Jugador
        GameObject player = CreatePlayer(TileCenter(0, -3));

        // WorldManager
        GameObject wmObj = new GameObject("WorldManager");
        WorldManager wm = wmObj.AddComponent<WorldManager>();
        SetSerializedField(wm, "realWorldRoot", realRoot.transform);
        SetSerializedField(wm, "echoWorldRoot", echoRoot.transform);
        SetSerializedField(wm, "playerTransform", player.transform);
        SetSerializedField(wm, "globalLight2D", globalLight);
        SetSerializedField(wm, "realGlobalLightColor", new Color(1f, 0.90f, 0.74f, 1f));
        SetSerializedField(wm, "realGlobalLightIntensity", 0.88f);
        SetSerializedField(wm, "echoGlobalLightColor", new Color(0.42f, 0.78f, 1f, 1f));
        SetSerializedField(wm, "echoGlobalLightIntensity", 0.54f);

        // Centro: Gran Árbol + 3 Pedestales + Portal
        CreateGreatTree(realRoot.transform, TileCenter(0, 1));

        List<GoalPedestal> pedestals = new List<GoalPedestal>
        {
            CreateGoalPedestal(realRoot.transform, "Pedestal_Oeste", TileCenter(-3, 0), "SemillaLuz", "Semilla de Luz", new Color(1f, 0.88f, 0.35f)),
            CreateGoalPedestal(realRoot.transform, "Pedestal_Sur", TileCenter(0, -1), "SemillaLuz", "Semilla de Luz", new Color(1f, 0.88f, 0.35f)),
            CreateGoalPedestal(realRoot.transform, "Pedestal_Este", TileCenter(3, 0), "SemillaLuz", "Semilla de Luz", new Color(1f, 0.88f, 0.35f))
        };

        GameObject goalMgrObj = new GameObject("LevelGoalManager");
        LevelGoalManager goalMgr = goalMgrObj.AddComponent<LevelGoalManager>();
        SetSerializedField(goalMgr, "levelTitle", "Nivel 1 — El Jardín Olvidado");
        SetSerializedField(goalMgr, "objectiveLabel", "Semillas de Luz");
        SetSerializedField(goalMgr, "isFinalLevel", false);
        SetSerializedList(goalMgr, "pedestals", pedestals);

        CreateExitPortal(realRoot.transform, TileCenter(3, 3), "02_Nivel_Reloj");

        // --- MINI-PUZZLES Y SEMILLAS NIVEL 1 ---
        // Ala Oeste: LlaveJardin (Echo) -> Puerta del Sauce (Real) -> Semilla 1
        CreateCarryableItem(echoRoot.transform, "LlaveJardin", TileCenter(-10, -4), WorldType.Echo,
            "LlaveJardin", "Llave del Jardín", "Sprite_Key", new Color(0.55f, 1f, 0.85f), new Color(0.35f, 1f, 0.85f));
        CreateLockedDoor(realRoot.transform, "Puerta_SauceOeste", TileCenter(-16, 3), "LlaveJardin", "Llave del Jardín");
        CreateCarryableItem(realRoot.transform, "SemillaLuz_1_Oeste", TileCenter(-21, 0), WorldType.Real,
            "SemillaLuz", "Semilla de Luz", "Sprite_Seed", Color.white, new Color(1f, 0.88f, 0.38f));

        // Ala Norte: Piedra de Musgo (Real) -> Placa Norte (Echo) -> Reja Norte (Real) -> Semilla 2
        CreateCarryableItem(realRoot.transform, "PiedraRunicaNorte", TileCenter(-6, 11), WorldType.Real,
            "PiedraRunicaNorte", "Piedra de Musgo", "Sprite_RuneStone", new Color(0.85f, 1f, 0.85f), new Color(0.45f, 1f, 0.65f));
        LinkedDoor northDoor = CreateLinkedDoor(realRoot.transform, "Reja_SantuarioNorte", TileCenter(0, 13), WorldType.Real);
        CreatePressurePlate(echoRoot.transform, "PlacaPresion_Norte", TileCenter(6, 11), WorldType.Echo, "PiedraRunicaNorte", northDoor);
        CreateCarryableItem(realRoot.transform, "SemillaLuz_2_Norte", TileCenter(0, 17), WorldType.Real,
            "SemillaLuz", "Semilla de Luz", "Sprite_Seed", Color.white, new Color(1f, 0.88f, 0.38f));

        // Ala Este: Llave de Hierro (Echo) -> Puerta Mini-Bóveda (Real) -> Piedra Rúnica (Real) -> Placa Este (Echo) -> Reja Este (Real) -> Semilla 3
        CreateCarryableItem(echoRoot.transform, "LlaveBoveda", TileCenter(11, 4), WorldType.Echo,
            "LlaveBoveda", "Llave de Hierro", "Sprite_Key", new Color(1f, 0.88f, 0.35f), new Color(1f, 0.85f, 0.3f));
        CreateLockedDoor(realRoot.transform, "Puerta_BovedaPiedra", TileCenter(12, 4), "LlaveBoveda", "Llave de Hierro");
        CreateCarryableItem(realRoot.transform, "PiedraRunica", TileCenter(14, 4), WorldType.Real,
            "PiedraRunica", "Piedra Rúnica", "Sprite_RuneStone", Color.white, new Color(0.35f, 0.95f, 1f));
        LinkedDoor eastDoor = CreateLinkedDoor(realRoot.transform, "Reja_BovedaEste", TileCenter(16, 0), WorldType.Real);
        CreatePressurePlate(echoRoot.transform, "PlacaPresion_Ecos", TileCenter(12, -4), WorldType.Echo, "PiedraRunica", eastDoor);
        CreateCarryableItem(realRoot.transform, "SemillaLuz_3_Este", TileCenter(21, 0), WorldType.Real,
            "SemillaLuz", "Semilla de Luz", "Sprite_Seed", Color.white, new Color(1f, 0.88f, 0.38f));

        // Props decorativos y luces
        CreatePropWithLight(realRoot.transform, "Lantern_HubSW", TileCenter(-4, -3), "Sprite_Lantern", new Color(1f, 0.78f, 0.32f), 1.3f, 5.2f);
        CreatePropWithLight(realRoot.transform, "Lantern_HubSE", TileCenter(4, -3), "Sprite_Lantern", new Color(1f, 0.78f, 0.32f), 1.3f, 5.2f);
        CreatePropWithLight(realRoot.transform, "Lantern_HubNW", TileCenter(-4, 3), "Sprite_Lantern", new Color(1f, 0.78f, 0.32f), 1.2f, 4.8f);
        CreatePropWithLight(realRoot.transform, "Lantern_WestIsland", TileCenter(-14, -2), "Sprite_Lantern", new Color(1f, 0.78f, 0.32f), 1.2f, 4.8f);
        CreatePropWithLight(realRoot.transform, "Lantern_NorthMaze", TileCenter(-4, 11), "Sprite_Lantern", new Color(1f, 0.78f, 0.32f), 1.2f, 4.8f);
        CreatePropWithLight(realRoot.transform, "Lantern_EastHall", TileCenter(8, -3), "Sprite_Lantern", new Color(1f, 0.78f, 0.32f), 1.2f, 4.8f);

        CreateProp(realRoot.transform, "Bush_1", TileCenter(-4, -1), "Sprite_AutumnBush", Color.white, 0.9f, 3);
        CreateProp(realRoot.transform, "Bush_2", TileCenter(4, 2), "Sprite_AutumnBush", Color.white, 0.85f, 3);
        CreateProp(realRoot.transform, "Bush_3", TileCenter(-15, -4), "Sprite_AutumnBush", Color.white, 0.9f, 3);

        CreatePropWithLight(echoRoot.transform, "Mushroom_W1", TileCenter(-7, 4), "Sprite_MushroomEcho", new Color(0.25f, 0.95f, 1f), 1.45f, 5f);
        CreatePropWithLight(echoRoot.transform, "Mushroom_W2", TileCenter(-12, 4), "Sprite_MushroomEcho", new Color(0.25f, 0.95f, 1f), 1.45f, 5f);
        CreatePropWithLight(echoRoot.transform, "Mushroom_N1", TileCenter(4, 11), "Sprite_MushroomEcho", new Color(0.25f, 0.95f, 1f), 1.4f, 4.8f);
        CreatePropWithLight(echoRoot.transform, "Mushroom_E1", TileCenter(10, -4), "Sprite_MushroomEcho", new Color(0.25f, 0.95f, 1f), 1.45f, 5f);
        CreateProp(echoRoot.transform, "EchoRune_Hub", TileCenter(0, -1), "Sprite_FloorRune", new Color(0.3f, 0.9f, 1f, 0.5f), 2.4f, -3);

        CreateAmbientParticles(realRoot.transform, "RealAutumnPetals", Vector3.zero, new Vector2(46f, 26f), new Color(1f, 0.74f, 0.30f, 0.72f), 24f);
        CreateAmbientParticles(echoRoot.transform, "EchoBiolumSpores", Vector3.zero, new Vector2(46f, 26f), new Color(0.32f, 0.95f, 1f, 0.82f), 28f);

        CreateGameplayUICanvas(includeVictoryPanel: false);
        SetSerializedField(camObj.GetComponent<CameraFollowAndShake>(), "target", player.transform);

        EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/01_Nivel_Jardin.unity");
    }

    // =========================================================================
    // ESCENA 2: 02_Nivel_Reloj ("El Observatorio Astral") — EXPANDIDO + MINI-PUZZLES
    // =========================================================================

    private static void BuildLevel2RelojScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = CreateMainCamera(new Color(0.05f, 0.03f, 0.11f, 1f), 6.6f, addFollow: true);
        CreateGlobalPostVolume();
        CreateAudioAndFadeManagers();
        CreateEventSystem();

        GameObject globalLightObj = new GameObject("Global Light 2D");
        Light2D globalLight = globalLightObj.AddComponent<Light2D>();
        globalLight.lightType = Light2D.LightType.Global;
        globalLight.color = new Color(1f, 0.89f, 0.72f, 1f);
        globalLight.intensity = 0.84f;

        GameObject realRoot = new GameObject("RealWorldRoot");
        GameObject echoRoot = new GameObject("EchoWorldRoot");

        Tilemap realFloor = CreateTilemapLayer(realRoot.transform, "Real_Floor", 0, -10, addCollider: false);
        Tilemap realWalls = CreateTilemapLayer(realRoot.transform, "Real_Walls", 7, 0, addCollider: false);
        Tilemap echoFloor = CreateTilemapLayer(echoRoot.transform, "Echo_Floor", 0, -9, addCollider: false);
        Tilemap echoWalls = CreateTilemapLayer(echoRoot.transform, "Echo_Walls", 8, 0, addCollider: false);

        // Mapa amplio (47x27): Hub + Oeste (2 NoShiftZones + LlaveBronce + Puerta) + Este (3 Patrols + Nucleo + Placa + Puerta) + Norte (2 Espejos + Patrol + LlaveAstral + Puerta)
        for (int x = -23; x <= 23; x++)
        {
            for (int y = -7; y <= 19; y++)
            {
                bool hub = x >= -5 && x <= 5 && y >= -4 && y <= 4;
                bool west = x >= -22 && x <= -6 && y >= -5 && y <= 5;
                bool east = x >= 6 && x <= 22 && y >= -5 && y <= 5;
                bool northHall = x >= -8 && x <= 8 && y >= 5 && y <= 8;
                bool northSealedWest = x >= -9 && x <= -3 && y >= 10 && y <= 16;
                bool northMiddleEast = x >= 1 && x <= 8 && y >= 9 && y <= 12;
                bool northSealedTop = x >= 1 && x <= 8 && y >= 14 && y <= 17;

                bool walkable = hub || west || east || northHall || northSealedWest || northMiddleEast || northSealedTop;

                bool isCarpet = (hub && (x == 0 || y == 0)) ||
                                (east && y == 0) ||
                                (west && y == 0) ||
                                (northHall && y == 7);

                realFloor.SetTile(new Vector3Int(x, y, 0), isCarpet ? _tiles["Tile_Carpet_ClockReal"] : _tiles["Tile_Floor_ClockReal"]);
                echoFloor.SetTile(new Vector3Int(x, y, 0), _tiles["Tile_Floor_ClockEcho"]);

                if (!walkable)
                {
                    realWalls.SetTile(new Vector3Int(x, y, 0), _tiles["Tile_Wall_ClockReal"]);
                    echoWalls.SetTile(new Vector3Int(x, y, 0), _tiles["Tile_Wall_ClockEcho"]);
                }
            }
        }

        // Separadores Hub <-> Alas
        for (int y = -5; y <= 5; y++)
        {
            if (y == 0 || y == 1) continue;
            realWalls.SetTile(new Vector3Int(-6, y, 0), _tiles["Tile_Wall_ClockReal"]);
            echoWalls.SetTile(new Vector3Int(-6, y, 0), _tiles["Tile_Wall_ClockEcho"]);
            realWalls.SetTile(new Vector3Int(6, y, 0), _tiles["Tile_Wall_ClockReal"]);
            echoWalls.SetTile(new Vector3Int(6, y, 0), _tiles["Tile_Wall_ClockEcho"]);
        }

        for (int x = -8; x <= 8; x++)
        {
            if (x == 0 || x == -1) continue;
            realWalls.SetTile(new Vector3Int(x, 5, 0), _tiles["Tile_Wall_ClockReal"]);
            echoWalls.SetTile(new Vector3Int(x, 5, 0), _tiles["Tile_Wall_ClockEcho"]);
        }

        // =====================================================================
        // ALA OESTE: Doble NoShiftZone + Barreras alternadas + Llave de Bronce + LockedDoor
        // =====================================================================
        for (int y = -5; y <= 5; y++)
        {
            // Barrera Real 1 dentro de NoShiftZone 1 (x = -9)
            realWalls.SetTile(new Vector3Int(-9, y, 0), _tiles["Tile_Wall_ClockReal"]);

            // Muro con LockedDoor en x = -16 (vano en y = 3)
            if (y == 3)
            {
                echoWalls.SetTile(new Vector3Int(-16, y, 0), _tiles["Tile_Wall_ClockEcho"]);
            }
            else
            {
                realWalls.SetTile(new Vector3Int(-16, y, 0), _tiles["Tile_Wall_ClockReal"]);
                echoWalls.SetTile(new Vector3Int(-16, y, 0), _tiles["Tile_Wall_ClockEcho"]);
            }

            // Barrera Real 2 dentro de NoShiftZone 2 (x = -19)
            realWalls.SetTile(new Vector3Int(-19, y, 0), _tiles["Tile_Wall_ClockReal"]);
        }

        // Separadores horizontales en la cámara media oeste (x = -15..-11)
        for (int x = -15; x <= -11; x++)
        {
            // Echo wall en y = 0 (abierto en Real en x = -13, -12)
            echoWalls.SetTile(new Vector3Int(x, 0, 0), _tiles["Tile_Wall_ClockEcho"]);
            if (x != -13 && x != -12) realWalls.SetTile(new Vector3Int(x, 0, 0), _tiles["Tile_Wall_ClockReal"]);

            // Real wall en y = -2 (abierto en Echo para recoger la Llave de Bronce al sur)
            realWalls.SetTile(new Vector3Int(x, -2, 0), _tiles["Tile_Wall_ClockReal"]);
        }

        // =====================================================================
        // ALA ESTE: 3 ShadowPatrols + Núcleo de Peso + Placa de Presión + Bóveda con Reja
        // =====================================================================
        for (int y = -5; y <= 5; y++)
        {
            realWalls.SetTile(new Vector3Int(10, y, 0), _tiles["Tile_Wall_ClockReal"]);
            realWalls.SetTile(new Vector3Int(14, y, 0), _tiles["Tile_Wall_ClockReal"]);

            if (y == 0)
            {
                echoWalls.SetTile(new Vector3Int(18, y, 0), _tiles["Tile_Wall_ClockEcho"]);
            }
            else
            {
                realWalls.SetTile(new Vector3Int(18, y, 0), _tiles["Tile_Wall_ClockReal"]);
                echoWalls.SetTile(new Vector3Int(18, y, 0), _tiles["Tile_Wall_ClockEcho"]);
            }
        }

        // =====================================================================
        // ALA NORTE: Antecámara + Espejo 1 -> Cámara Sellada con Patrol y LlaveAstral -> LockedDoor -> Espejo 2 -> Santuario Péndulo
        // =====================================================================
        for (int y = 6; y <= 8; y++)
        {
            realWalls.SetTile(new Vector3Int(-3, y, 0), _tiles["Tile_Wall_ClockReal"]);
        }

        for (int x = 1; x <= 8; x++)
        {
            if (x == 5)
            {
                echoWalls.SetTile(new Vector3Int(x, 9, 0), _tiles["Tile_Wall_ClockEcho"]);
            }
            else
            {
                realWalls.SetTile(new Vector3Int(x, 9, 0), _tiles["Tile_Wall_ClockReal"]);
                echoWalls.SetTile(new Vector3Int(x, 9, 0), _tiles["Tile_Wall_ClockEcho"]);
            }
        }

        // Hornear colisiones sólidas (Polygons) DESPUÉS de pintar todos los tiles
        BakeTilemapWallCollider(realWalls);
        BakeTilemapWallCollider(echoWalls);

        GameObject player = CreatePlayer(TileCenter(0, -3));

        GameObject wmObj = new GameObject("WorldManager");
        WorldManager wm = wmObj.AddComponent<WorldManager>();
        SetSerializedField(wm, "realWorldRoot", realRoot.transform);
        SetSerializedField(wm, "echoWorldRoot", echoRoot.transform);
        SetSerializedField(wm, "playerTransform", player.transform);
        SetSerializedField(wm, "globalLight2D", globalLight);
        SetSerializedField(wm, "realGlobalLightColor", new Color(1f, 0.89f, 0.72f, 1f));
        SetSerializedField(wm, "realGlobalLightIntensity", 0.84f);
        SetSerializedField(wm, "echoGlobalLightColor", new Color(0.84f, 0.36f, 1f, 1f));
        SetSerializedField(wm, "echoGlobalLightIntensity", 0.52f);

        // Reloj Astral gigante + 3 ranuras específicas
        CreateAstralClock(realRoot.transform, TileCenter(0, 1));

        List<GoalPedestal> pedestals = new List<GoalPedestal>
        {
            CreateGoalPedestal(realRoot.transform, "Ranura_Engranaje", TileCenter(-3, 0), "Engranaje", "Engranaje", new Color(1f, 0.82f, 0.28f)),
            CreateGoalPedestal(realRoot.transform, "Ranura_CristalLunar", TileCenter(0, -1), "CristalLunar", "Cristal Lunar", new Color(0.42f, 0.92f, 1f)),
            CreateGoalPedestal(realRoot.transform, "Ranura_PenduloEstelar", TileCenter(3, 0), "PenduloEstelar", "Péndulo Estelar", new Color(0.95f, 0.45f, 1f))
        };

        GameObject goalMgrObj = new GameObject("LevelGoalManager");
        LevelGoalManager goalMgr = goalMgrObj.AddComponent<LevelGoalManager>();
        SetSerializedField(goalMgr, "levelTitle", "Nivel 2 — El Observatorio Astral");
        SetSerializedField(goalMgr, "objectiveLabel", "Piezas del Reloj Astral");
        SetSerializedField(goalMgr, "isFinalLevel", true);
        SetSerializedList(goalMgr, "pedestals", pedestals);

        // --- ELEMENTOS ALA OESTE ---
        CreateNoShiftZone("NoShiftZone_Oeste_1", TileCenter(-9, 0), new Vector2(2.6f, 10.2f));
        CreateNoShiftZone("NoShiftZone_Oeste_2", TileCenter(-19, 0), new Vector2(2.6f, 10.2f));
        CreateCarryableItem(echoRoot.transform, "LlaveBronce", TileCenter(-13, -4), WorldType.Echo,
            "LlaveBronce", "Llave de Bronce", "Sprite_Key", new Color(0.95f, 0.65f, 0.30f), new Color(1f, 0.72f, 0.32f));
        CreateLockedDoor(realRoot.transform, "Puerta_Engranaje", TileCenter(-16, 3), "LlaveBronce", "Llave de Bronce");
        CreateCarryableItem(echoRoot.transform, "Pieza_Engranaje", TileCenter(-21, 0), WorldType.Echo,
            "Engranaje", "Engranaje", "Sprite_Gear", Color.white, new Color(1f, 0.80f, 0.28f));

        // --- ELEMENTOS ALA ESTE ---
        GameObject eastRespawn = new GameObject("Respawn_AlaEste");
        eastRespawn.transform.position = TileCenter(5, 0);

        CreateShadowPatrol(echoRoot.transform, "ShadowPatrol_1", TileCenter(8, -4), TileCenter(8, 4), eastRespawn.transform, 3.2f);
        CreateShadowPatrol(echoRoot.transform, "ShadowPatrol_2", TileCenter(12, 4), TileCenter(12, -4), eastRespawn.transform, 3.6f);
        CreateShadowPatrol(echoRoot.transform, "ShadowPatrol_3", TileCenter(16, -4), TileCenter(16, 4), eastRespawn.transform, 4.0f);
        CreateProp(echoRoot.transform, "PatrolTrack_1", TileCenter(8, 0), "Sprite_FloorRune", new Color(1f, 0.2f, 0.72f, 0.35f), 1.3f, -3);
        CreateProp(echoRoot.transform, "PatrolTrack_2", TileCenter(12, 0), "Sprite_FloorRune", new Color(1f, 0.2f, 0.72f, 0.35f), 1.3f, -3);
        CreateProp(echoRoot.transform, "PatrolTrack_3", TileCenter(16, 0), "Sprite_FloorRune", new Color(1f, 0.2f, 0.72f, 0.35f), 1.3f, -3);

        CreateCarryableItem(echoRoot.transform, "NucleoLunar", TileCenter(11, -4), WorldType.Echo,
            "NucleoLunar", "Núcleo de Peso", "Sprite_RuneStone", new Color(0.65f, 0.92f, 1f), new Color(0.45f, 0.92f, 1f));
        LinkedDoor eastVaultDoor = CreateLinkedDoor(realRoot.transform, "Reja_BovedaLunar", TileCenter(18, 0), WorldType.Real);
        CreatePressurePlate(echoRoot.transform, "PlacaPresion_Lunar", TileCenter(15, 4), WorldType.Echo, "NucleoLunar", eastVaultDoor);
        CreateCarryableItem(realRoot.transform, "Pieza_CristalLunar", TileCenter(21, 0), WorldType.Real,
            "CristalLunar", "Cristal Lunar", "Sprite_MoonCrystal", Color.white, new Color(0.45f, 0.92f, 1f));

        // --- ELEMENTOS ALA NORTE ---
        CreateNoShiftZone("NoShiftZone_NorteCentro", TileCenter(0, 7), new Vector2(2.6f, 2.6f));
        CreateNoShiftZone("NoShiftZone_SantuarioSuperior", TileCenter(5, 15) + new Vector3(0f, 0.5f, 0f), new Vector2(2.6f, 3.2f));

        WarpMirror mirrorA1 = CreateWarpMirror(echoRoot.transform, "WarpMirror_A1", TileCenter(-7, 7), TileCenter(-6, 7));
        WarpMirror mirrorB1 = CreateWarpMirror(echoRoot.transform, "WarpMirror_B1", TileCenter(-8, 11), TileCenter(-7, 11));
        SetSerializedField(mirrorA1, "destinationMirror", mirrorB1);
        SetSerializedField(mirrorB1, "destinationMirror", mirrorA1);

        GameObject northRespawn = new GameObject("Respawn_CamaraEspejo");
        northRespawn.transform.position = TileCenter(-7, 11);
        CreateShadowPatrol(echoRoot.transform, "ShadowPatrol_Norte", TileCenter(-8, 13), TileCenter(-4, 13), northRespawn.transform, 3.0f);

        CreateCarryableItem(echoRoot.transform, "LlaveAstral", TileCenter(-6, 15), WorldType.Echo,
            "LlaveAstral", "Llave Astral", "Sprite_Key", Color.white, new Color(1f, 0.88f, 0.35f));

        CreateLockedDoor(realRoot.transform, "PuertaAstral_Cerrada", TileCenter(5, 9), "LlaveAstral", "Llave Astral");

        WarpMirror mirrorA2 = CreateWarpMirror(echoRoot.transform, "WarpMirror_A2", TileCenter(7, 11), TileCenter(6, 11));
        WarpMirror mirrorB2 = CreateWarpMirror(echoRoot.transform, "WarpMirror_B2", TileCenter(2, 15), TileCenter(3, 15));
        SetSerializedField(mirrorA2, "destinationMirror", mirrorB2);
        SetSerializedField(mirrorB2, "destinationMirror", mirrorA2);

        CreateCarryableItem(echoRoot.transform, "Pieza_PenduloEstelar", TileCenter(7, 16), WorldType.Echo,
            "PenduloEstelar", "Péndulo Estelar", "Sprite_Pendulum", Color.white, new Color(0.95f, 0.48f, 1f));

        // Props y luces del Observatorio
        CreatePropWithLight(realRoot.transform, "Candelabra_SW", TileCenter(-4, -3), "Sprite_Candelabra", new Color(1f, 0.78f, 0.32f), 1.35f, 5.5f);
        CreatePropWithLight(realRoot.transform, "Candelabra_SE", TileCenter(4, -3), "Sprite_Candelabra", new Color(1f, 0.78f, 0.32f), 1.35f, 5.5f);
        CreatePropWithLight(realRoot.transform, "Candelabra_NW", TileCenter(-4, 3), "Sprite_Candelabra", new Color(1f, 0.78f, 0.32f), 1.25f, 5f);
        CreatePropWithLight(realRoot.transform, "Candelabra_NE", TileCenter(4, 3), "Sprite_Candelabra", new Color(1f, 0.78f, 0.32f), 1.25f, 5f);
        CreatePropWithLight(realRoot.transform, "Candelabra_West", TileCenter(-14, 3), "Sprite_Candelabra", new Color(1f, 0.78f, 0.32f), 1.2f, 5f);
        CreatePropWithLight(realRoot.transform, "Candelabra_East", TileCenter(20, 3), "Sprite_Candelabra", new Color(1f, 0.78f, 0.32f), 1.2f, 5f);

        CreateProp(echoRoot.transform, "EchoAstralCircle", TileCenter(0, 1), "Sprite_FloorRune", new Color(0.82f, 0.38f, 1f, 0.45f), 3.4f, -3);
        CreatePointLight(echoRoot.transform, "MirrorLightA1", TileCenter(-7, 7), new Color(0.82f, 0.32f, 1f), 1.8f, 4.5f);
        CreatePointLight(echoRoot.transform, "MirrorLightB1", TileCenter(-8, 11), new Color(0.82f, 0.32f, 1f), 1.8f, 4.5f);
        CreatePointLight(echoRoot.transform, "MirrorLightA2", TileCenter(7, 11), new Color(0.82f, 0.32f, 1f), 1.8f, 4.5f);
        CreatePointLight(echoRoot.transform, "MirrorLightB2", TileCenter(2, 15), new Color(0.82f, 0.32f, 1f), 1.8f, 4.5f);

        CreateAmbientParticles(realRoot.transform, "RealGoldDust", Vector3.zero, new Vector2(46f, 26f), new Color(1f, 0.85f, 0.45f, 0.65f), 22f);
        CreateAmbientParticles(echoRoot.transform, "EchoAstralStars", Vector3.zero, new Vector2(46f, 26f), new Color(0.86f, 0.42f, 1f, 0.82f), 28f);

        CreateGameplayUICanvas(includeVictoryPanel: true);
        SetSerializedField(camObj.GetComponent<CameraFollowAndShake>(), "target", player.transform);

        EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/02_Nivel_Reloj.unity");
    }

    private static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene($"{ScenesFolder}/00_MainMenu.unity", true),
            new EditorBuildSettingsScene($"{ScenesFolder}/01_Nivel_Jardin.unity", true),
            new EditorBuildSettingsScene($"{ScenesFolder}/02_Nivel_Reloj.unity", true)
        };
    }

    // =========================================================================
    // HELPERS DE ENTIDADES, PARTÍCULAS Y PROPS
    // =========================================================================

    private static Vector3 TileCenter(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0f);

    private static GameObject CreateMainCamera(Color bgColor, float orthoSize, bool addFollow)
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(0f, 0f, -10f);

        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.backgroundColor = bgColor;
        cam.clearFlags = CameraClearFlags.SolidColor;
        camObj.AddComponent<AudioListener>();

        UniversalAdditionalCameraData urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
        urpCam.renderPostProcessing = true;

        if (addFollow) camObj.AddComponent<CameraFollowAndShake>();
        return camObj;
    }

    private static void CreateGlobalPostVolume()
    {
        GameObject volObj = new GameObject("Global PostProcess Volume");
        Volume vol = volObj.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = _bloomProfile;
    }

    private static void CreateAudioAndFadeManagers()
    {
        new GameObject("AudioManager").AddComponent<AudioManager>();
        new GameObject("SceneFadeTransition").AddComponent<SceneFadeTransition>();
    }

    private static void CreateEventSystem()
    {
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private static Tilemap CreateTilemapLayer(Transform parent, string name, int layer, int sortingOrder, bool addCollider)
    {
        GameObject gridObj = new GameObject(name + "_Grid");
        gridObj.transform.SetParent(parent, false);
        gridObj.AddComponent<Grid>().cellSize = Vector3.one;

        GameObject tmObj = new GameObject(name);
        tmObj.transform.SetParent(gridObj.transform, false);
        tmObj.layer = layer;

        Tilemap tm = tmObj.AddComponent<Tilemap>();
        TilemapRenderer tmr = tmObj.AddComponent<TilemapRenderer>();
        tmr.sortingOrder = sortingOrder;
        if (_spriteLitMat != null) tmr.sharedMaterial = _spriteLitMat;

        if (addCollider)
        {
            BakeTilemapWallCollider(tm);
        }

        return tm;
    }

    /// <summary>
    /// Crea y hornea un CompositeCollider2D sólido (Polygons) DESPUÉS de haber pintado todos los tiles
    /// para garantizar que ninguna pared o río pueda atravesarse jamás.
    /// </summary>
    private static void BakeTilemapWallCollider(Tilemap tm)
    {
        if (tm == null) return;

        tm.RefreshAllTiles();
        GameObject tmObj = tm.gameObject;

        Rigidbody2D rb = tmObj.GetComponent<Rigidbody2D>();
        if (rb == null) rb = tmObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        TilemapCollider2D tmc = tmObj.GetComponent<TilemapCollider2D>();
        if (tmc == null) tmc = tmObj.AddComponent<TilemapCollider2D>();
        tmc.compositeOperation = Collider2D.CompositeOperation.Merge;

        CompositeCollider2D comp = tmObj.GetComponent<CompositeCollider2D>();
        if (comp == null) comp = tmObj.AddComponent<CompositeCollider2D>();
        comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
        comp.generationType = CompositeCollider2D.GenerationType.Synchronous;

        tmc.ProcessTilemapChanges();
        comp.GenerateGeometry();

        Debug.Log($"[EcosDelUmbralBuilder] Colisiones horneadas en {tm.name}: {comp.pathCount} paths, {comp.shapeCount} shapes (Polygons).");
    }

    private static void AddDropShadow(Transform parent, float scale = 0.85f, float yOffset = -0.34f)
    {
        GameObject shadow = new GameObject("DropShadow");
        shadow.transform.SetParent(parent, false);
        shadow.transform.localPosition = new Vector3(0f, yOffset, 0f);
        shadow.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer sr = shadow.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_ShadowOval"];
        sr.sortingOrder = 1;
    }

    private static GameObject CreatePlayer(Vector3 position)
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.layer = 6;
        player.transform.position = position;

        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = player.AddComponent<CircleCollider2D>();
        col.radius = 0.34f;

        AddDropShadow(player.transform, 0.8f, -0.34f);

        GameObject visual = new GameObject("BodyVisual");
        visual.transform.SetParent(player.transform, false);
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_Player"];
        sr.sortingOrder = 10;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        GameObject holdPoint = new GameObject("HoldPoint");
        holdPoint.transform.SetParent(player.transform, false);
        holdPoint.transform.localPosition = new Vector3(0f, 0.62f, 0f);

        // Polvo de pasos
        ParticleSystem footstepPs = CreateBurstParticleSystem(player.transform, "FootstepDust", new Vector3(0f, -0.32f, 0f),
            new Color(0.95f, 0.90f, 0.78f, 0.55f), 0.14f, 0.45f, 0.7f);

        // Onda expansiva + partículas de cambio de mundo (WorldShiftVFX)
        GameObject vfxObj = new GameObject("WorldShiftVFX");
        vfxObj.transform.SetParent(player.transform, false);
        GameObject ringObj = new GameObject("ShockwaveRing");
        ringObj.transform.SetParent(vfxObj.transform, false);
        SpriteRenderer ringSr = ringObj.AddComponent<SpriteRenderer>();
        ringSr.sprite = _sprites["Sprite_ShockwaveRing"];
        ringSr.sortingOrder = 16;

        ParticleSystem shiftBurst = CreateBurstParticleSystem(vfxObj.transform, "ShiftBurst", Vector3.zero, Color.white, 0.20f, 0.5f, 2.8f);

        WorldShiftVFX shiftVfx = vfxObj.AddComponent<WorldShiftVFX>();
        SetSerializedField(shiftVfx, "ringRenderer", ringSr);
        SetSerializedField(shiftVfx, "burstParticles", shiftBurst);

        // Anillo de selección sobre interactuable cercano (en raíz de escena)
        GameObject highlight = new GameObject("InteractionHighlightRing");
        SpriteRenderer hlSr = highlight.AddComponent<SpriteRenderer>();
        hlSr.sprite = _sprites["Sprite_ShockwaveRing"];
        hlSr.color = new Color(1f, 0.90f, 0.42f, 0.85f);
        hlSr.sortingOrder = 9;
        highlight.SetActive(false);

        PlayerInventory inv = player.AddComponent<PlayerInventory>();
        SetSerializedField(inv, "holdPoint", holdPoint.transform);

        PlayerController ctrl = player.AddComponent<PlayerController>();
        SetSerializedField(ctrl, "bodyRenderer", sr);
        SetSerializedField(ctrl, "visualRoot", visual.transform);
        SetSerializedField(ctrl, "footstepParticles", footstepPs);
        SetSerializedField(ctrl, "interactionHighlightRing", highlight.transform);
        SetSerializedField(ctrl, "interactableMask", (LayerMask)(1 << 9));

        CreatePointLight(player.transform, "PlayerLight", Vector3.zero, new Color(1f, 0.94f, 0.82f), 0.85f, 4.8f);
        return player;
    }

    private static ParticleSystem CreateBurstParticleSystem(Transform parent, string name, Vector3 localPos, Color color, float size, float lifetime, float speed)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = _particleMat;
        psr.sortingOrder = 15;
        return ps;
    }

    private static void CreateAmbientParticles(Transform parent, string name, Vector3 pos, Vector2 boxSize, Color color, float rate)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startColor = color;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(boxSize.x, boxSize.y, 0.1f);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = _particleMat;
        psr.sortingOrder = 13;
    }

    private static void CreateCarryableItem(Transform parent, string name, Vector3 pos, WorldType world,
        string itemId, string displayName, string spriteKey, Color tint, Color lightColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = 9;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.46f;

        AddDropShadow(go.transform, 0.55f, -0.30f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(go.transform, false);
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites[spriteKey];
        sr.color = tint;
        sr.sortingOrder = 8;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        WorldObject wo = go.AddComponent<WorldObject>();
        SetSerializedField(wo, "belongsToWorld", world);

        CarryableItem item = go.AddComponent<CarryableItem>();
        SetSerializedField(item, "itemId", itemId);
        SetSerializedField(item, "displayName", displayName);
        SetSerializedField(item, "iconSprite", _sprites[spriteKey]);

        FloatingEffect floater = go.AddComponent<FloatingEffect>();
        SetSerializedField(floater, "visualChild", visual.transform);
        SetSerializedField(floater, "amplitude", 0.09f);

        CreatePointLight(go.transform, "ItemGlow", Vector3.zero, lightColor, 1.45f, 3.6f);
    }

    private static GoalPedestal CreateGoalPedestal(Transform parent, string name, Vector3 pos, string reqId, string reqDisplay, Color filledColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = 9;

        AddDropShadow(go.transform, 0.95f, -0.22f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_Pedestal"];
        sr.sortingOrder = 4;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.62f;

        GameObject socket = new GameObject("ItemSocket");
        socket.transform.SetParent(go.transform, false);
        socket.transform.localPosition = new Vector3(0f, 0.1f, 0f);

        Light2D light = CreatePointLight(go.transform, "PedestalLight", Vector3.zero, filledColor, 0.45f, 3.0f);

        WorldObject wo = go.AddComponent<WorldObject>();
        SetSerializedField(wo, "belongsToWorld", WorldType.Real);

        GoalPedestal pedestal = go.AddComponent<GoalPedestal>();
        SetSerializedField(pedestal, "requiredItemId", reqId);
        SetSerializedField(pedestal, "requiredDisplayName", reqDisplay);
        SetSerializedField(pedestal, "itemSocket", socket.transform);
        SetSerializedField(pedestal, "pedestalRenderer", sr);
        SetSerializedField(pedestal, "pedestalLight", light);
        SetSerializedField(pedestal, "filledColor", filledColor);
        return pedestal;
    }

    private static void CreateGreatTree(Transform parent, Vector3 pos)
    {
        GameObject tree = new GameObject("GranArbol_Centro");
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;

        AddDropShadow(tree.transform, 2.5f, -0.35f);

        GameObject trunkObj = new GameObject("Tronco");
        trunkObj.transform.SetParent(tree.transform, false);
        trunkObj.layer = 7;
        SpriteRenderer trunkSr = trunkObj.AddComponent<SpriteRenderer>();
        trunkSr.sprite = _sprites["Sprite_TreeTrunk"];
        trunkSr.sortingOrder = 5;
        if (_spriteLitMat != null) trunkSr.sharedMaterial = _spriteLitMat;
        trunkObj.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        trunkObj.AddComponent<CircleCollider2D>().radius = 0.30f;

        GameObject canopyObj = new GameObject("Copa");
        canopyObj.transform.SetParent(tree.transform, false);
        canopyObj.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        canopyObj.transform.localScale = new Vector3(3.1f, 3.1f, 1f);
        SpriteRenderer canopySr = canopyObj.AddComponent<SpriteRenderer>();
        canopySr.sprite = _sprites["Sprite_TreeCanopy"];
        canopySr.color = new Color(0.58f, 0.40f, 0.28f, 1f);
        canopySr.sortingOrder = 14;
        if (_spriteLitMat != null) canopySr.sharedMaterial = _spriteLitMat;

        Light2D treeLight = CreatePointLight(tree.transform, "TreeLight", new Vector3(0f, 0.3f, 0f), new Color(1f, 0.78f, 0.40f), 0.65f, 5.5f);

        TreeBloomVisual bloom = tree.AddComponent<TreeBloomVisual>();
        SetSerializedField(bloom, "canopyRenderer", canopySr);
        SetSerializedField(bloom, "trunkRenderer", trunkSr);
        SetSerializedField(bloom, "treeLight", treeLight);
    }

    private static void CreateAstralClock(Transform parent, Vector3 pos)
    {
        GameObject clock = new GameObject("RelojAstral_Centro");
        clock.transform.SetParent(parent, false);
        clock.transform.position = pos;

        GameObject ringObj = new GameObject("OuterGearRing");
        ringObj.transform.SetParent(clock.transform, false);
        ringObj.transform.localScale = new Vector3(3.0f, 3.0f, 1f);
        SpriteRenderer ringSr = ringObj.AddComponent<SpriteRenderer>();
        ringSr.sprite = _sprites["Sprite_ClockRing"];
        ringSr.sortingOrder = 2;
        if (_spriteLitMat != null) ringSr.sharedMaterial = _spriteLitMat;

        GameObject faceObj = new GameObject("ClockFace");
        faceObj.transform.SetParent(clock.transform, false);
        faceObj.transform.localScale = new Vector3(2.3f, 2.3f, 1f);
        SpriteRenderer faceSr = faceObj.AddComponent<SpriteRenderer>();
        faceSr.sprite = _sprites["Sprite_ClockFace"];
        faceSr.sortingOrder = 3;
        if (_spriteLitMat != null) faceSr.sharedMaterial = _spriteLitMat;

        GameObject minuteHand = new GameObject("MinuteHand");
        minuteHand.transform.SetParent(clock.transform, false);
        minuteHand.transform.localScale = new Vector3(1.85f, 1.85f, 1f);
        minuteHand.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        SpriteRenderer minSr = minuteHand.AddComponent<SpriteRenderer>();
        minSr.sprite = _sprites["Sprite_ClockHand"];
        minSr.sortingOrder = 4;
        if (_spriteLitMat != null) minSr.sharedMaterial = _spriteLitMat;

        GameObject hourHand = new GameObject("HourHand");
        hourHand.transform.SetParent(clock.transform, false);
        hourHand.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
        hourHand.transform.localRotation = Quaternion.Euler(0f, 0f, 55f);
        SpriteRenderer hrSr = hourHand.AddComponent<SpriteRenderer>();
        hrSr.sprite = _sprites["Sprite_ClockHand"];
        hrSr.sortingOrder = 5;
        if (_spriteLitMat != null) hrSr.sharedMaterial = _spriteLitMat;

        Light2D light = CreatePointLight(clock.transform, "ClockLight", Vector3.zero, new Color(1f, 0.85f, 0.35f), 0.7f, 6.5f);

        ClockRestoreVisual restore = clock.AddComponent<ClockRestoreVisual>();
        SetSerializedField(restore, "clockFaceRenderer", faceSr);
        SetSerializedField(restore, "minuteHand", minuteHand.transform);
        SetSerializedField(restore, "hourHand", hourHand.transform);
        SetSerializedField(restore, "outerGearRing", ringObj.transform);
        SetSerializedField(restore, "clockLight", light);
    }

    private static void CreateExitPortal(Transform parent, Vector3 pos, string nextSceneName)
    {
        GameObject go = new GameObject("Portal_SiguienteNivel");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_Portal"];
        sr.sortingOrder = 6;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;
        go.transform.localScale = new Vector3(1.55f, 1.55f, 1f);

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        Light2D light = CreatePointLight(go.transform, "PortalLight", Vector3.zero, new Color(0.35f, 1f, 0.85f), 0f, 5.2f);

        LevelExitPortal portal = go.AddComponent<LevelExitPortal>();
        SetSerializedField(portal, "nextSceneName", nextSceneName);
        SetSerializedField(portal, "portalRenderer", sr);
        SetSerializedField(portal, "portalLight", light);
    }

    private static LinkedDoor CreateLinkedDoor(Transform parent, string name, Vector3 pos, WorldType world)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = world == WorldType.Real ? 7 : 8;

        BoxCollider2D solidCol = go.AddComponent<BoxCollider2D>();
        solidCol.size = new Vector2(0.95f, 0.95f);

        GameObject visual = new GameObject("DoorVisual");
        visual.transform.SetParent(go.transform, false);
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_Door"];
        sr.sortingOrder = 6;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        Light2D light = CreatePointLight(go.transform, "DoorLight", Vector3.zero, new Color(0.95f, 0.40f, 0.25f), 0.5f, 2.8f);

        WorldObject wo = go.AddComponent<WorldObject>();
        SetSerializedField(wo, "belongsToWorld", world);

        LinkedDoor door = go.AddComponent<LinkedDoor>();
        SetSerializedField(door, "solidCollider", solidCol);
        SetSerializedField(door, "visualTransform", visual.transform);
        SetSerializedField(door, "doorRenderer", sr);
        SetSerializedField(door, "doorLight", light);
        return door;
    }

    private static void CreatePressurePlate(Transform parent, string name, Vector3 pos, WorldType world, string reqItemId, LinkedDoor door)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_PressurePlate"];
        sr.sortingOrder = 2;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        Light2D light = CreatePointLight(go.transform, "PlateLight", Vector3.zero, new Color(0.25f, 0.78f, 1f), 0.55f, 3.0f);

        // Conducto visual luminoso (LineRenderer) que conecta la placa con la reja
        GameObject conduitObj = new GameObject("EnergyConduit");
        conduitObj.transform.position = Vector3.zero;
        LineRenderer lr = conduitObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 3;
        lr.SetPosition(0, pos);
        lr.SetPosition(1, new Vector3(door.transform.position.x - 1.2f, pos.y, 0f));
        lr.SetPosition(2, door.transform.position);
        lr.startWidth = 0.08f;
        lr.endWidth = 0.08f;
        lr.sortingOrder = 1;
        lr.sharedMaterial = GetOrCreateLineMaterial();

        WorldObject wo = go.AddComponent<WorldObject>();
        SetSerializedField(wo, "belongsToWorld", world);

        PressurePlate plate = go.AddComponent<PressurePlate>();
        SetSerializedField(plate, "requiredItemId", reqItemId);
        SetSerializedField(plate, "plateRenderer", sr);
        SetSerializedField(plate, "energyConduit", lr);
        SetSerializedField(plate, "plateLight", light);
        SetSerializedList(plate, "linkedDoors", new List<LinkedDoor> { door });
    }

    private static void CreateNoShiftZone(string name, Vector3 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.position = pos;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;

        GameObject visual = new GameObject("AuraVisual");
        visual.transform.SetParent(go.transform, false);
        visual.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_SoftAura"];
        sr.color = new Color(1f, 0.16f, 0.22f, 0.30f);
        sr.sortingOrder = -2;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        Light2D light = CreatePointLight(go.transform, "NoShiftLight", Vector3.zero, new Color(1f, 0.16f, 0.22f), 0.95f, Mathf.Max(size.x, size.y) * 0.8f);

        NoShiftZone zone = go.AddComponent<NoShiftZone>();
        SetSerializedField(zone, "auraRenderer", sr);
        SetSerializedField(zone, "auraLight", light);
    }

    private static void CreateShadowPatrol(Transform parent, string name, Vector3 wpA, Vector3 wpB, Transform respawnPoint, float speed)
    {
        GameObject holder = new GameObject(name + "_Group");
        holder.transform.SetParent(parent, false);

        GameObject pA = new GameObject("Waypoint_A");
        pA.transform.SetParent(holder.transform, false);
        pA.transform.position = wpA;

        GameObject pB = new GameObject("Waypoint_B");
        pB.transform.SetParent(holder.transform, false);
        pB.transform.position = wpB;

        GameObject go = new GameObject(name);
        go.transform.SetParent(holder.transform, false);
        go.transform.position = wpA;

        AddDropShadow(go.transform, 0.7f, -0.35f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_ShadowOrb"];
        sr.sortingOrder = 11;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.36f;

        CreatePointLight(go.transform, "ShadowLight", Vector3.zero, new Color(1f, 0.15f, 0.70f), 1.55f, 3.6f);

        WorldObject wo = go.AddComponent<WorldObject>();
        SetSerializedField(wo, "belongsToWorld", WorldType.Echo);
        SetSerializedField(wo, "autoParentToWorldRoot", false);

        ShadowPatrol patrol = go.AddComponent<ShadowPatrol>();
        SetSerializedArray(patrol, "waypoints", new[] { pA.transform, pB.transform });
        SetSerializedField(patrol, "moveSpeed", speed);
        SetSerializedField(patrol, "respawnPoint", respawnPoint);
    }

    private static WarpMirror CreateWarpMirror(Transform parent, string name, Vector3 pos, Vector3 arrivalPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = 9;

        AddDropShadow(go.transform, 0.75f, -0.34f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_Mirror"];
        sr.sortingOrder = 7;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;

        GameObject arrival = new GameObject("ArrivalPoint");
        arrival.transform.SetParent(parent, false);
        arrival.transform.position = arrivalPos;

        WorldObject wo = go.AddComponent<WorldObject>();
        SetSerializedField(wo, "belongsToWorld", WorldType.Echo);

        WarpMirror mirror = go.AddComponent<WarpMirror>();
        SetSerializedField(mirror, "customArrivalPoint", arrival.transform);
        SetSerializedField(mirror, "warpOnTouch", true);
        return mirror;
    }

    private static void CreateLockedDoor(Transform parent, string name, Vector3 pos, string keyId, string keyName)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = 7;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites["Sprite_Door"];
        sr.color = new Color(1f, 0.82f, 0.30f, 1f);
        sr.sortingOrder = 7;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        BoxCollider2D solidCol = go.AddComponent<BoxCollider2D>();
        solidCol.size = new Vector2(0.95f, 0.95f);

        GameObject trigObj = new GameObject("InteractTrigger");
        trigObj.transform.SetParent(go.transform, false);
        trigObj.layer = 9;
        CircleCollider2D trigCol = trigObj.AddComponent<CircleCollider2D>();
        trigCol.isTrigger = true;
        trigCol.radius = 0.95f;

        Light2D light = CreatePointLight(go.transform, "LockedDoorLight", Vector3.zero, new Color(1f, 0.82f, 0.30f), 1.0f, 3.2f);

        WorldObject wo = go.AddComponent<WorldObject>();
        SetSerializedField(wo, "belongsToWorld", WorldType.Real);

        LockedDoor door = go.AddComponent<LockedDoor>();
        SetSerializedField(door, "requiredKeyId", keyId);
        SetSerializedField(door, "requiredKeyDisplayName", keyName);
        SetSerializedField(door, "solidCollider", solidCol);
        SetSerializedField(door, "interactTriggerCollider", trigCol);
        SetSerializedField(door, "doorRenderer", sr);
        SetSerializedField(door, "doorLight", light);
    }

    private static void CreateProp(Transform parent, string name, Vector3 pos, string spriteKey, Color color, float scale, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites[spriteKey];
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;
    }

    private static void CreatePropWithLight(Transform parent, string name, Vector3 pos, string spriteKey, Color lightColor, float intensity, float radius)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        AddDropShadow(go.transform, 0.55f, -0.32f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _sprites[spriteKey];
        sr.sortingOrder = 4;
        if (_spriteLitMat != null) sr.sharedMaterial = _spriteLitMat;

        CreatePointLight(go.transform, "PropLight", new Vector3(0f, 0.15f, 0f), lightColor, intensity, radius);
    }

    private static Light2D CreatePointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float outerRadius)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        Light2D l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightInnerRadius = outerRadius * 0.22f;
        l.pointLightOuterRadius = outerRadius;
        return l;
    }

    // =========================================================================
    // HELPERS DE UI PULIDA (9-SLICE + SOL/LUNA + BOTONES CON JUICE)
    // =========================================================================

    private static GameObject CreateUICanvas(string name)
    {
        GameObject canvasObj = new GameObject(name);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        return canvasObj;
    }

    private static void CreateGameplayUICanvas(bool includeVictoryPanel)
    {
        GameObject canvasObj = CreateUICanvas("GameplayUICanvas");
        GameHUD hud = canvasObj.AddComponent<GameHUD>();
        PauseMenuUI pauseUI = canvasObj.AddComponent<PauseMenuUI>();

        Image borderTint = CreateUIImage(canvasObj.transform, "ScreenBorderTint", "Sprite_White", new Color(1f, 0.78f, 0.42f, 0.04f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        borderTint.raycastTarget = false;

        // Top-Left: Badge de Mundo con Ícono Sol/Luna + Caja de Objetivos
        Image worldBadge = CreateUIImage(canvasObj.transform, "WorldBadge", "Sprite_PanelRounded", new Color(0.85f, 0.56f, 0.22f, 0.92f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(205f, -50f), new Vector2(345f, 58f), sliced: true);
        Image worldIcon = CreateUIImage(worldBadge.transform, "WorldIcon", "Sprite_SunIcon", new Color(1f, 0.92f, 0.45f, 1f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(36f, 36f));
        TMP_Text worldText = CreateTMPText(worldBadge.transform, "WorldNameText", "MUNDO REAL", 23, FontStyles.Bold, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), new Vector2(260f, 44f));

        Image objBox = CreateUIImage(canvasObj.transform, "ObjectiveBox", "Sprite_PanelRounded", new Color(0.07f, 0.09f, 0.16f, 0.86f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(230f, -132f), new Vector2(395f, 88f), sliced: true);
        TMP_Text levelTitleText = CreateTMPText(objBox.transform, "LevelTitleText", "Nivel", 20, FontStyles.Bold, new Color(1f, 0.92f, 0.72f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 19), new Vector2(360, 32));
        TMP_Text objProgressText = CreateTMPText(objBox.transform, "ObjectiveProgressText", "Objetivos: 0 / 3", 22, FontStyles.Normal, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -17), new Vector2(360, 32));

        // Top-Right: Mano (1 objeto)
        Image invBox = CreateUIImage(canvasObj.transform, "InventoryBox", "Sprite_PanelRounded", new Color(0.07f, 0.09f, 0.16f, 0.86f),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-195f, -52f), new Vector2(330f, 68f), sliced: true);
        Image heldIcon = CreateUIImage(invBox.transform, "HeldItemIcon", "Sprite_White", Color.white,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(44f, 44f));
        heldIcon.enabled = false;
        TMP_Text heldText = CreateTMPText(invBox.transform, "HeldItemText", "En mano: Vacío", 21, FontStyles.Bold, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26f, 0f), new Vector2(245f, 44f));

        // Indicador permanente de NoShiftZone
        Image noShiftBadge = CreateUIImage(canvasObj.transform, "NoShiftIndicator", "Sprite_PanelRounded", new Color(0.72f, 0.12f, 0.18f, 0.90f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(390f, 44f), sliced: true);
        CreateTMPText(noShiftBadge.transform, "NoShiftLabel", "ZONA SIN CAMBIO DE MUNDO", 19, FontStyles.Bold, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        noShiftBadge.gameObject.SetActive(false);

        // Barra inferior de controles sutil
        CreateTMPText(canvasObj.transform, "ControlsHint", "[WASD] Mover   •   [ESPACIO] Cambiar Mundo   •   [E] Interactuar   •   [R] Reiniciar   •   [ESC] Pausa",
            17, FontStyles.Normal, new Color(1f, 1f, 1f, 0.72f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1300f, 34f));

        // Prompt contextual [E]
        Image promptBox = CreateUIImage(canvasObj.transform, "PromptBox", "Sprite_PanelRounded", new Color(0.06f, 0.08f, 0.15f, 0.90f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 82f), new Vector2(510f, 54f), sliced: true);
        TMP_Text promptText = CreateTMPText(promptBox.transform, "PromptText", "[E] Interactuar", 23, FontStyles.Bold, new Color(1f, 0.94f, 0.68f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Alerta temporal
        Image alertBox = CreateUIImage(canvasObj.transform, "AlertBox", "Sprite_PanelRounded", new Color(0.72f, 0.16f, 0.22f, 0.94f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(720f, 54f), sliced: true);
        TMP_Text alertText = CreateTMPText(alertBox.transform, "AlertText", "", 22, FontStyles.Bold, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        alertBox.gameObject.SetActive(false);

        SetSerializedField(hud, "worldNameText", worldText);
        SetSerializedField(hud, "worldBadgeImage", worldBadge);
        SetSerializedField(hud, "worldIconImage", worldIcon);
        SetSerializedField(hud, "sunIconSprite", _sprites["Sprite_SunIcon"]);
        SetSerializedField(hud, "moonIconSprite", _sprites["Sprite_MoonIcon"]);
        SetSerializedField(hud, "screenBorderTint", borderTint);
        SetSerializedField(hud, "noShiftIndicator", noShiftBadge.gameObject);
        SetSerializedField(hud, "levelTitleText", levelTitleText);
        SetSerializedField(hud, "objectiveProgressText", objProgressText);
        SetSerializedField(hud, "heldItemText", heldText);
        SetSerializedField(hud, "heldItemIcon", heldIcon);
        SetSerializedField(hud, "promptContainer", promptBox.gameObject);
        SetSerializedField(hud, "promptText", promptText);
        SetSerializedField(hud, "alertContainer", alertBox.gameObject);
        SetSerializedField(hud, "alertText", alertText);

        // Panel de Pausa
        GameObject pausePanel = CreateRoundedPanel(canvasObj.transform, "PausePanel", new Color(0.06f, 0.08f, 0.15f, 0.94f), new Vector2(470f, 355f), Vector2.zero);
        CreateTMPText(pausePanel.transform, "PauseTitle", "PAUSA", 40, FontStyles.Bold, new Color(1f, 0.92f, 0.72f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(360, 50));
        Button btnResume = CreateRoundedButton(pausePanel.transform, "BtnReanudar", "REANUDAR", new Vector2(0, 38), new Vector2(310, 54), new Color(0.20f, 0.65f, 0.52f, 1f));
        Button btnRestart = CreateRoundedButton(pausePanel.transform, "BtnReiniciar", "REINICIAR NIVEL", new Vector2(0, -34), new Vector2(310, 54), new Color(0.80f, 0.52f, 0.22f, 1f));
        Button btnMenu = CreateRoundedButton(pausePanel.transform, "BtnMenu", "MENÚ PRINCIPAL", new Vector2(0, -106), new Vector2(310, 54), new Color(0.46f, 0.26f, 0.34f, 1f));

        UnityEventTools.AddPersistentListener(btnResume.onClick, pauseUI.ResumeGame);
        UnityEventTools.AddPersistentListener(btnRestart.onClick, pauseUI.RestartLevel);
        UnityEventTools.AddPersistentListener(btnMenu.onClick, pauseUI.ReturnToMainMenu);
        pausePanel.SetActive(false);

        SetSerializedField(pauseUI, "pausePanel", pausePanel);

        if (includeVictoryPanel)
        {
            VictoryUI victoryUI = canvasObj.AddComponent<VictoryUI>();
            GameObject victoryPanel = CreateRoundedPanel(canvasObj.transform, "VictoryPanel", new Color(0.08f, 0.06f, 0.16f, 0.95f), new Vector2(700f, 430f), Vector2.zero);

            CreateTMPText(victoryPanel.transform, "VictoryTitle", "¡ECOS DEL UMBRAL COMPLETADO!", 38, FontStyles.Bold, new Color(1f, 0.88f, 0.36f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 134), new Vector2(640, 56));
            CreateTMPText(victoryPanel.transform, "VictoryBody",
                "Has florecido el Jardín Olvidado y restaurado el Reloj Astral.\nAmbos mundos vuelven a latir en armonía.",
                23, FontStyles.Normal, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 42), new Vector2(620, 90));

            Button btnPlayAgain = CreateRoundedButton(victoryPanel.transform, "BtnJugarDeNuevo", "JUGAR DESDE NIVEL 1", new Vector2(0, -56), new Vector2(360, 56), new Color(0.86f, 0.58f, 0.20f, 1f));
            Button btnVictoryMenu = CreateRoundedButton(victoryPanel.transform, "BtnMenuFinal", "MENÚ PRINCIPAL", new Vector2(0, -128), new Vector2(360, 54), new Color(0.26f, 0.46f, 0.74f, 1f));

            UnityEventTools.AddPersistentListener(btnPlayAgain.onClick, victoryUI.PlayAgainFromStart);
            UnityEventTools.AddPersistentListener(btnVictoryMenu.onClick, victoryUI.ReturnToMainMenu);
            victoryPanel.SetActive(false);

            SetSerializedField(victoryUI, "victoryPanel", victoryPanel);
        }
    }

    private static Image CreateUIImage(Transform parent, string name, string spriteKey, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, bool sliced = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = go.AddComponent<Image>();
        img.sprite = _sprites[spriteKey];
        img.color = color;
        if (sliced) img.type = Image.Type.Sliced;
        return img;
    }

    private static GameObject CreateRoundedPanel(Transform parent, string name, Color color, Vector2 size, Vector2 pos)
    {
        return CreateUIImage(parent, name, "Sprite_PanelRounded", color, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, sliced: true).gameObject;
    }

    private static TMP_Text CreateTMPText(Transform parent, string name, string text, float fontSize, FontStyles style, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        if (_defaultFont != null) tmp.font = _defaultFont;
        return tmp;
    }

    private static Button CreateRoundedButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Color bgColor)
    {
        Image img = CreateUIImage(parent, name, "Sprite_ButtonRounded", bgColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size, sliced: true);
        Button btn = img.gameObject.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
        cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        btn.colors = cb;

        img.gameObject.AddComponent<UIButtonJuice>();
        CreateTMPText(img.transform, "Label", label, 23, FontStyles.Bold, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return btn;
    }

    // =========================================================================
    // HELPERS DE SERIALIZACIÓN
    // =========================================================================

    private static void SetSerializedField(UnityEngine.Object target, string fieldName, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop == null)
        {
            Debug.LogWarning($"[EcosDelUmbralBuilder] Campo '{fieldName}' no encontrado en {target.GetType().Name}");
            return;
        }

        switch (value)
        {
            case UnityEngine.Object objVal: prop.objectReferenceValue = objVal; break;
            case string strVal: prop.stringValue = strVal; break;
            case bool boolVal: prop.boolValue = boolVal; break;
            case float floatVal: prop.floatValue = floatVal; break;
            case int intVal: prop.intValue = intVal; break;
            case Color colorVal: prop.colorValue = colorVal; break;
            case LayerMask maskVal: prop.intValue = maskVal.value; break;
            case Enum enumVal: prop.enumValueIndex = Convert.ToInt32(enumVal); break;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetSerializedList<T>(UnityEngine.Object target, string fieldName, List<T> items) where T : UnityEngine.Object
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop == null) return;
        prop.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void SetSerializedArray<T>(UnityEngine.Object target, string fieldName, T[] items) where T : UnityEngine.Object
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop == null) return;
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }
}
