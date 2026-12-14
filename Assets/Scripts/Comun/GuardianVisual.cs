using UnityEngine;

// Animación pixel-art del Guardián en ambos mundos — Autor: Bryan
/// <summary>
/// Usa el atlas de 3 vistas por 2 mundos. Los recortes y las poses se preparan
/// una vez al cargar al jugador. El movimiento nunca modifica su collider.
/// </summary>
internal sealed class GuardianVisual
{
    const int Size = 64;
    const int Poses = 10; // 0-3 reposo, 4 parpadeo, 5-8 pasos, 9 destello
    const int Views = 6;
    readonly Sprite[,] frames = new Sprite[Views, Poses];
    readonly SpriteRenderer body;
    readonly Texture2D atlas;
    float flash;
    float idleTime;

    public static GuardianVisual Create(SpriteRenderer renderer)
    {
        if (!renderer) return null;
        var source = Resources.Load<Texture2D>("Guardian");
        if (!source || !source.isReadable || source.width != 1536 || source.height != 1024)
        {
            Debug.LogWarning("No se pudo leer Guardian.png. Se conserva el personaje original.");
            return null;
        }
        return new GuardianVisual(renderer, source);
    }

    GuardianVisual(SpriteRenderer renderer, Texture2D source)
    {
        body = renderer;
        atlas = new Texture2D(Size * Poses, Size * Views, TextureFormat.RGBA32, false)
        {
            name = "Guardián · poses",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        // El centro de cada torso difiere del centro de su celda por la bufanda.
        int[] anchorX = { 39, 35, 33 };
        var pixels = new Color32[Size * Size];
        var sheet = source.GetPixels32();
        for (int view = 0; view < Views; view++)
        {
            int column = view % 3;
            int top = view < 3 ? 0 : 505;
            for (int pose = 0; pose < Poses; pose++)
            {
                DrawPose(sheet, column, top, pose, pixels);
                atlas.SetPixels32(pose * Size, view * Size, Size, Size, pixels);
            }
        }
        atlas.Apply(false, true);

        for (int view = 0; view < Views; view++)
        for (int pose = 0; pose < Poses; pose++)
        {
            var rect = new Rect(pose * Size, view * Size, Size, Size);
            var pivot = new Vector2(anchorX[view % 3], 23) / Size;
            var sprite = Sprite.Create(atlas, rect, pivot, 54f, 0, SpriteMeshType.FullRect);
            sprite.name = $"Guardian_{view}_{pose}";
            frames[view, pose] = sprite;
        }
    }

    static void DrawPose(Color32[] sheet, int column, int top, int pose, Color32[] pixels)
    {
        bool walking = pose >= 5 && pose <= 8;
        int step = walking ? pose - 5 : pose;
        int stride = !walking ? 0 : step == 1 ? 1 : step == 3 ? -1 : 0;
        int scarfEnd = column == 0 ? 22 : 17;
        for (int x = 0; x < Size; x++)
        {
            // La punta oscila más que el nudo, que permanece sujeto al cuello.
            float weight = Mathf.Clamp01((scarfEnd - x) / 15f);
            int wave = pose == 9 ? 0 : Mathf.RoundToInt(weight * (walking ? 4 : 2) *
                Mathf.Sin(step * Mathf.PI * 0.5f + weight * 2.8f));
            for (int y = 0; y < Size; y++)
            {
                int sx = x;
                int sy = y;
                if (x < scarfEnd && y >= 14 && y <= 48) sy += wave;

                // Alterna las botas sin mover la sombra o el punto de contacto.
                if (y >= 51 && stride != 0)
                {
                    if (column == 1)
                    {
                        sx -= 4 * stride;
                        if (sx < 29 || sx > 41) sx = x + 4 * stride;
                    }
                    else if ((x < (column == 0 ? 39 : 33)) == (stride > 0))
                        sy += 2;
                }
                int dst = (Size - 1 - y) * Size + x;
                if (sx < 0 || sx >= Size || sy >= 61)
                {
                    pixels[dst] = default;
                    continue;
                }

                int sample = (1023 - top - sy * 8 - 4) * 1536 + column * 512 + sx * 8 + 4;
                Color32 color = sheet[sample];
                if (color.a < 150)
                {
                    pixels[dst] = default;
                    continue;
                }
                color.a = 255;
                if (pose == 4 && column != 2 && y >= 23 && y <= 28 && y != 27 &&
                    x >= (column == 0 ? 34 : 43) && x <= 45 && color.g > 155)
                    color = new Color32(16, 12, 24, 255);

                if (pose == 9 && column != 2)
                {
                    int dx = Mathf.Abs(x - (column == 0 ? 40 : 43));
                    int dy = Mathf.Abs(y - 40);
                    if (dx + dy <= 3 || (dx == 0 && dy <= 6) || (dy == 0 && dx <= 5))
                        color = new Color32(255, 252, 210, 255);
                }
                pixels[dst] = color;
            }
        }
    }

    public void Pulse() => flash = 0.16f;

    public void Animate(Vector2 facing, bool walking, float cycle, float dt)
    {
        int view = Mathf.Abs(facing.x) >= Mathf.Abs(facing.y) ? 1 : facing.y > 0f ? 2 : 0;
        body.flipX = view == 1 && facing.x < 0f;
        if (WorldManager.Instance != null && WorldManager.Instance.CurrentWorld == WorldType.Echo)
            view += 3;

        idleTime = walking ? 0f : idleTime + dt;
        int pose = walking ? 5 + (Mathf.FloorToInt(cycle * 2f / Mathf.PI) % 4)
                           : Mathf.FloorToInt(idleTime * 4f) % 4;
        if (!walking && idleTime % 3.6f > 3.45f) pose = 4;
        if (flash > 0f) pose = 9;
        flash = Mathf.Max(0f, flash - dt);
        body.sprite = frames[view, pose];
    }

    public void Dispose()
    {
        foreach (var frame in frames) Object.Destroy(frame);
        Object.Destroy(atlas);
    }
}
