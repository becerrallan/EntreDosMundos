// Ambientación del jardín — Autor: Bryan
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;

/// <summary>Arte del jardín. Los mapas originales siguen controlando la física y los objetos.</summary>
public sealed class MoonGarden : MonoBehaviour
{
    readonly List<Object> owned = new List<Object>();
    readonly Sprite[] trees = new Sprite[8];
    readonly Sprite[] pieces = new Sprite[12];
    readonly Tile[,] tiles = new Tile[8, 4];
    readonly Tilemap[] floors = new Tilemap[2], walls = new Tilemap[2];
    readonly GameObject[] sets = new GameObject[2];
    SpriteRenderer tree;
    Material stoneMaterial;
    Light2D[] gardenLights;
    readonly SpriteRenderer[] buds = new SpriteRenderer[5];
    ParticleSystem petals;
    int stage, realm = -1;
    float bloomTime;
    Vector3 origin;
    Transform player;

    public bool Build(Vector3 roots)
    {
        var canopy = Resources.Load<Texture2D>("MoonTree");
        var stone = Resources.Load<Texture2D>("MoonRuins");
        var ground = Resources.Load<Texture2D>("MoonTiles");
        var world = WorldManager.Instance;
        if (!canopy || !stone || !ground || !world) return false;
        var maps = new Dictionary<string, Tilemap>();
        foreach (var root in new[] { world.RealWorldRoot, world.EchoWorldRoot })
            foreach (var map in root.GetComponentsInChildren<Tilemap>())
                maps[map.name] = map;
        if (!maps.TryGetValue("Real_Floor", out var path) || !maps.TryGetValue("Echo_Floor", out var echo)
            || !maps.TryGetValue("Real_Walls", out var realWalls) || !maps.TryGetValue("Echo_Walls", out var echoWalls))
            return false;

        // Evita sumar las luces del portal y los pedestales sobre el mármol blanco.
        var shader = Shader.Find("Sprites/Default");
        if (shader)
        {
            stoneMaterial = new Material(shader);
            owned.Add(stoneMaterial);
        }
        gardenLights = world.RealWorldRoot.GetComponentsInChildren<Light2D>(true);
        origin = roots;
        player = world.PlayerTransform;
        for (int i = 0; i < trees.Length; i++)
            trees[i] = Cut(canopy, i, 2, 5, new Vector2(0.5f, 0.11f));
        for (int i = 0; i < pieces.Length; i++)
            pieces[i] = Cut(stone, i, 3, 1f, Vector2.one * 0.5f);
        for (int i = 0; i < 8; i++)
        for (int q = 0; q < 4; q++)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            owned.Add(tile);
            tile.colliderType = Tile.ColliderType.None;
            tile.sprite = Cut(ground, i, 2, 1f, Vector2.one * 0.5f, q);
            tiles[i, q] = tile;
        }

        gameObject.AddComponent<Grid>();
        for (int i = 0; i < 2; i++)
        {
            sets[i] = new GameObject(i == 0 ? "Jardín solar" : "Jardín lunar");
            sets[i].transform.SetParent(transform, false);
            floors[i] = Layer("Pavimento", -10);
            walls[i] = Layer("Mármol", 0);
            Paint(i, path, echo, i == 0 ? realWalls : echoWalls, realWalls, echoWalls);
            Decorate(i);
        }
        foreach (var map in new[] { path, echo, realWalls, echoWalls })
            map.GetComponent<TilemapRenderer>().enabled = false;

        foreach (var root in new[] { world.RealWorldRoot, world.EchoWorldRoot })
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr.name.StartsWith("Lantern_") || sr.name.StartsWith("Bush_") ||
                sr.name.StartsWith("Mushroom_") || sr.name == "EchoRune_Hub") sr.enabled = false;
            if (sr.GetComponent<GoalPedestal>()) sr.sprite = pieces[9];
        }
        tree = Place(transform, trees[0], roots, 1, 2);
        tree.name = "Árbol lunar";
        var seed = System.Array.Find(FindObjectsByType<CarryableItem>(FindObjectsSortMode.None),
            item => item.ItemId == "SemillaLuz");
        if (seed && seed.IconSprite)
        {
            for (int i = 0; i < buds.Length; i++)
            {
                float offset = (i - 2) * 0.54f;
                var pos = roots + new Vector3(offset, 0.12f + 0.16f * Mathf.Abs(offset));
                buds[i] = Place(transform, seed.IconSprite, pos, 0.42f, 3);
            }
        }
        petals = world.RealWorldRoot.Find("RealAutumnPetals")?.GetComponent<ParticleSystem>();
        if (petals)
        {
            var main = petals.main;
            main.startColor = new Color(1f, 0.76f, 0.87f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
        }
        stage = Mathf.Clamp(LevelGoalManager.Instance ? LevelGoalManager.Instance.FilledCount : 0, 0, 3);
        ChangeRealm(world.CurrentWorld);
        WorldManager.OnWorldChanged += ChangeRealm;
        LevelGoalManager.OnProgressChanged += Grow;
        return true;
    }

    // Cuatro columnas por atlas. El suelo se divide en cuadrantes para evitar repetición por casilla.
    Sprite Cut(Texture2D sheet, int index, int rows, float width, Vector2 pivot, int quadrant = -1)
    {
        int w = sheet.width / 4, h = sheet.height / rows;
        int x = Mathf.RoundToInt(sheet.width * (index % 4) / 4f);
        int y = sheet.height - Mathf.RoundToInt(sheet.height * (1 + index / 4) / (float)rows);
        if (quadrant >= 0)
        {
            w = h = (w - 12) / 2;
            x += 6 + (quadrant % 2) * w;
            y += 6 + (quadrant / 2) * h;
        }
        else
        {
            x += 4; y += 4; w -= 8; h -= 8;
        }
        var sprite = Sprite.Create(sheet, new Rect(x, y, w, h), pivot, w / width, 0, SpriteMeshType.FullRect);
        sprite.name = sheet.name + "_" + index;
        owned.Add(sprite);
        return sprite;
    }

    Tilemap Layer(string label, int order)
    {
        var layer = new GameObject(label);
        layer.transform.SetParent(transform, false);
        var map = layer.AddComponent<Tilemap>();
        var renderer = layer.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = order;
        if (stoneMaterial) renderer.sharedMaterial = stoneMaterial;
        return map;
    }

    // La máscara sigue los bordes expuestos de la colisión, no los límites de cada baldosa.
    // Los segmentos contiguos comparten remate y las aberturas quedan sin líneas.
    readonly Dictionary<int, Tile> rims = new Dictionary<int, Tile>();

    Tile Rim(Tilemap map, Vector3Int cell, int side, bool water)
    {
        int mask = 0;
        if (!map.HasTile(cell + Vector3Int.left)) mask |= 1;
        if (!map.HasTile(cell + Vector3Int.right)) mask |= 2;
        if (!map.HasTile(cell + Vector3Int.down)) mask |= 4;
        if (!map.HasTile(cell + Vector3Int.up)) mask |= 8;
        if (mask == 0) return null;
        int key = mask | (side << 4) | (water ? 32 : 0);
        if (rims.TryGetValue(key, out var tile)) return tile;

        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        var outline = new Color32(24, 16, 38, 255);
        var trim = water ? new Color32(146, 235, 240, 255) :
            side == 0 ? new Color32(255, 219, 140, 255) : new Color32(222, 182, 255, 255);
        var shade = new Color32(17, 10, 38, 165);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int d = size;
            if ((mask & 1) != 0) d = Mathf.Min(d, x);
            if ((mask & 2) != 0) d = Mathf.Min(d, size - 1 - x);
            if ((mask & 4) != 0) d = Mathf.Min(d, y);
            if ((mask & 8) != 0) d = Mathf.Min(d, size - 1 - y);
            int i = y * size + x;
            if (d < 2) pixels[i] = outline;
            else if (water)
            {
                if (d == 2 && y % 8 < 5) pixels[i] = trim;
            }
            else if ((mask & 4) != 0 && y < 8 && d > 3)
                pixels[i] = y >= 6 ? trim : shade;
            else if (d <= 3) pixels[i] = trim;
            else if (d == 4) pixels[i] = shade;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.colliderType = Tile.ColliderType.None;
        tile.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size, 0, SpriteMeshType.FullRect);
        owned.Add(tex);
        owned.Add(tile.sprite);
        owned.Add(tile);
        rims.Add(key, tile);
        return tile;
    }

    void Paint(int side, Tilemap path, Tilemap echo, Tilemap source, Tilemap realWalls, Tilemap echoWalls)
    {
        var bounds = path.cellBounds;
        var floor = new TileBase[bounds.size.x * bounds.size.y * bounds.size.z];
        var wall = new TileBase[floor.Length];
        var borders = new TileBase[floor.Length];
        var other = side == 0 ? echoWalls : realWalls;
        int n = 0;
        foreach (var cell in bounds.allPositionsWithin)
        {
            int x = cell.x, y = cell.y;
            int q = (x & 1) + 2 * (y & 1);
            bool plaza = x * x + y * y <= 14;
            bool paved = plaza || path.GetTile(cell)?.name == "Tile_Path_GardenReal";
            // Si la otra dimensión bloquea esta casilla, muestra suelo transitable en la activa.
            if (!source.HasTile(cell) && other.HasTile(cell)) paved = true;
            bool bridge = echo.GetTile(cell)?.name == "Tile_Bridge_Echo";
            floor[n] = tiles[side == 1 && bridge ? 7 : side * 4 + (paved ? 1 : 0), q];
            if (source.HasTile(cell))
            {
                bool river = realWalls.GetTile(cell)?.name == "Tile_River_Real";
                borders[n] = Rim(source, cell, side, river);
                wall[n] = tiles[river ? 3 : side * 4 + 2, q];
                // Vegetación periférica solo en paredes compartidas, nunca en el camino.
                if (!river && realWalls.HasTile(cell) && echoWalls.HasTile(cell) &&
                    (y < -4 || Mathf.Abs(x) > 7 && y > 5 || y > 17 || Mathf.Abs(x) == 23))
                {
                    if ((x + y) % 2 == 0)
                    {
                        int pattern = Mathf.Abs(x * 37 + y * 23) % 7;
                        var shrub = Prop(side, 2 + side * 4, x, y + pattern * 0.06f, 2.1f + pattern * 0.09f, 1);
                        shrub.flipX = pattern % 2 == 0;
                        shrub.color = Color.Lerp(new Color(0.34f,0.52f,0.48f), Color.white, pattern / 7f);
                        if (pattern == 3) Prop(side, 11, x, y, 1.8f, 2);
                    }
                }
            }
            n++;
        }
        floors[side].SetTilesBlock(bounds, floor);
        walls[side].SetTilesBlock(bounds, wall);
        var rim = Layer("Bordes", 1);
        rim.transform.SetParent(walls[side].transform, false);
        rim.SetTilesBlock(bounds, borders);
    }

    SpriteRenderer Place(Transform parent, Sprite sprite, Vector3 pos, float size, int order)
    {
        var go = new GameObject(sprite.name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * size;
        var sr = go.AddComponent<SpriteRenderer>();
        if (stoneMaterial) sr.sharedMaterial = stoneMaterial;
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    SpriteRenderer Prop(int side, int id, float x, float y, float size, int order = 2)
    {
        return Place(sets[side].transform, pieces[id], origin + new Vector3(x, y - 1f), size, order);
    }

    void Decorate(int side)
    {
        int offset = 4 * side;
        var moon = Prop(side, 10, 0, 0, 6.9f, -6);
        moon.color = side == 0 ? new Color(0.82f,0.78f,0.69f,0.91f) : new Color(0.57f,0.49f,0.88f,0.84f);
        foreach (var pos in new[] { (-4,-3), (4,-3), (-4,3), (-14,-2), (-4,11), (8,-3) })
            Prop(side, 1 + offset, pos.Item1, pos.Item2 + 0.24f, 1.45f);
        foreach (var pos in new[] { (-4,-1), (4,2), (-15,-4), (-5,4), (5,4), (4,-4), (-4,-4) })
            Prop(side, 2 + offset, pos.Item1, pos.Item2, 1.5f);
        foreach (var pos in new[] { (-6,2), (6,2), (-6,-2), (6,-2), (-3,5), (3,5),
                                     (-19,5), (19,5), (-7,14), (7,14), (-3,18), (3,18) })
            Prop(side, offset, pos.Item1, pos.Item2 + 0.65f, 2.35f, 3);
        foreach (int x in new[] { -5, 5, -17, 17 })
            Prop(side, side == 0 ? 3 : 4, x, 5.5f, 2.15f).flipX = x < 0;
        Prop(side, 8, 3, 3, 2.15f, 7).color = side == 0 ? Color.white : new Color(0.65f,0.54f,1f);
        Prop(side, 7, 3.95f, 2.45f, 0.85f, 4);
        Prop(side, 7, 2.1f, 2.45f, 0.65f, 4);
        if (side == 1)
            foreach (var p in new[] { (-7,4), (-12,4), (4,11), (10,-4) })
                Prop(side, 7, p.Item1, p.Item2, 0.95f);
    }

    void ChangeRealm(WorldType value)
    {
        realm = value == WorldType.Real ? 0 : 1;
        for (int i = 0; i < 2; i++)
        {
            bool active = i == realm;
            sets[i].SetActive(active);
            floors[i].gameObject.SetActive(active);
            floors[i].color = i == 0 ? new Color(0.94f,0.94f,0.9f) : new Color(0.85f,0.82f,1);
            walls[i].gameObject.SetActive(active);
            walls[i].color = i == 0 ? new Color(0.48f,0.43f,0.41f) : new Color(0.58f,0.46f,0.74f);
        }
        tree.sprite = trees[stage + 4 * realm];
    }

    void Grow(int filled, int total)
    {
        if (filled == stage || total <= 0) return;
        stage = Mathf.Clamp(filled, 0, 3);
        tree.sprite = trees[stage + 4 * realm];
        bloomTime = 0.85f;
        if (!petals) return;
        for (int i = 0; i < (stage == 3 ? 56 : 16); i++)
        {
            float angle = i * 2.4f;
            Vector3 drift = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            petals.Emit(new ParticleSystem.EmitParams {
                position = origin + Vector3.up * 2 + drift * 0.7f,
                velocity = drift * 1.5f + Vector3.down * 0.65f,
                startLifetime = 1.7f, startSize = 0.15f,
                startColor = i % 2 == 0 ? new Color(1,0.65f,0.84f) : new Color(1,0.9f,0.41f)
            }, 1);
        }
    }

    void LateUpdate()
    {
        if (!tree) return;
        foreach (var lamp in gardenLights)
        {
            if (!lamp || lamp.lightType == Light2D.LightType.Global) continue;
            float limit = 0.65f;
            if (lamp.intensity > limit) lamp.intensity = limit;
        }
        for (int i = 0; i < buds.Length; i++)
        {
            var bud = buds[i];
            if (!bud) continue;
            bud.enabled = stage > 0;
            bud.color = realm == 0 ? new Color(1f,0.91f,0.36f) : new Color(0.63f,1f,1f);
            bud.transform.localScale = Vector3.one * (0.54f + 0.09f * Mathf.Sin(Time.time * 3 + i));
        }
        bloomTime = Mathf.Max(0, bloomTime - Time.deltaTime);
        tree.transform.localScale = Vector3.one * (1f + 0.065f * Mathf.Sin(bloomTime * Mathf.PI / 0.85f));
        bool behind = player && player.position.y > origin.y && Mathf.Abs(player.position.x - origin.x) < 2.3f;
        float opacity = Mathf.MoveTowards(tree.color.a, behind ? 0.43f : 1f, Time.deltaTime * 4);
        tree.color = new Color(1f, 1f, 1f, opacity);
    }

    void OnDestroy()
    {
        LevelGoalManager.OnProgressChanged -= Grow;
        WorldManager.OnWorldChanged -= ChangeRealm;
        foreach (var obj in owned) if (obj) Destroy(obj);
    }
}
