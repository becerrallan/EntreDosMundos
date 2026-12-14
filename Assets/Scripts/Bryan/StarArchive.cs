// Ambientación del Observatorio — Autor: Bryan
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Decoración independiente de los colliders, las ranuras y las puertas originales.
public sealed class StarArchive : MonoBehaviour
{
    readonly List<Object> owned = new();
    readonly GameObject[] rooms = new GameObject[2];
    readonly Sprite[] art = new Sprite[9];
    readonly SpriteRenderer[] faces = new SpriteRenderer[2];
    readonly List<Transform> books = new();
    Material ink;
    float brightness = .78f;

    T Keep<T>(T asset) where T : Object
    {
        owned.Add(asset);
        return asset;
    }

    public void Build(Transform clock)
    {
        new GameObject("Péndulo astral").AddComponent<PenduloAstral>();
        var world = WorldManager.Instance;
        var atlas = Resources.Load<Texture2D>("StarArchive");
        var shader = Shader.Find("Sprites/Default");
        if (!world || !atlas || !shader) return;
        var maps = new Dictionary<string, Tilemap>();
        foreach (var root in new[]{world.RealWorldRoot, world.EchoWorldRoot})
            foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
                maps[map.name] = map;
        if (!maps.TryGetValue("Real_Floor", out var floor) ||
            !maps.TryGetValue("Echo_Floor", out var night) ||
            !maps.TryGetValue("Real_Walls", out var real) ||
            !maps.TryGetValue("Echo_Walls", out var echo)) return;

        ink = Keep(new Material(shader));
        // Centros y márgenes del atlas de 1254 px, medidos desde arriba.
        int[] cx = {222,642,1028,222,625,1027,220,622,1027};
        int[] cy = {205,210,203,606,608,602,1006,1006,1006};
        for (int i=0; i<art.Length; i++)
        {
            int size = i==6 || i==7 ? 380 : 396;
            var rect = new Rect(cx[i]-size/2, atlas.height-cy[i]-size/2, size, size);
            art[i] = Keep(Sprite.Create(atlas, rect, Vector2.one*.5f, size, 0, SpriteMeshType.FullRect));
        }
        Paint(0, floor, real, echo, clock.position);
        Paint(1, floor, echo, real, clock.position);
        foreach (var map in new[]{floor, night, real, echo})
            map.GetComponent<TilemapRenderer>().enabled = false;
        foreach (var sr in world.RealWorldRoot.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.name.StartsWith("Candelabra_") || sr.name=="ClockFace") sr.enabled=false;
            else if (sr.name=="OuterGearRing") {
                sr.transform.localScale=Vector3.one*5.05f;
                sr.sharedMaterial=ink;
                sr.color=new Color(.78f,.46f,.2f);
            }
            else if (sr.name=="MinuteHand" || sr.name=="HourHand")
            {
                sr.sharedMaterial=ink;
                sr.color=new Color(1f,.82f,.32f);
                sr.transform.localScale*=1.6f;
            }

        Switch(world.CurrentWorld);
        WorldManager.OnWorldChanged += Switch;
        LevelGoalManager.OnProgressChanged += LightClock;
        if (LevelGoalManager.Instance) LightClock(LevelGoalManager.Instance.FilledCount,3);
    }

    SpriteRenderer Place(int side, int id, Vector3 at, float size, int order)
    {
        var obj = new GameObject(new[]{"Biblioteca","Telescopio","Cartas","Archivo","Libro","Esfera","Reloj","Reloj","Velas"}[id]);
        obj.transform.SetParent(rooms[side].transform,false);
        obj.transform.position = at;
        obj.transform.localScale = Vector3.one*size;
        var sr = obj.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = ink;
        sr.sprite = art[id];
        sr.sortingOrder = order;
        if (id==4) books.Add(obj.transform);
        return sr;
    }

    Tilemap Layer(int side, string label, int order)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(rooms[side].transform,false);
        var map = obj.AddComponent<Tilemap>();
        var renderer = obj.AddComponent<TilemapRenderer>();
        renderer.sharedMaterial = ink;
        renderer.sortingOrder = order;
        return map;
    }

    void Paint(int side, Tilemap floor, Tilemap walls, Tilemap other, Vector3 center)
    {
        bool echo = side==1;
        var room = rooms[side] = new GameObject(echo ? "Archivo espectral" : "Archivo real",typeof(Grid));
        room.transform.SetParent(transform,false);
        var ground = Layer(side,"Baldosas",-10);
        var solid = Layer(side,"Muros",0);
        var tiles = new Dictionary<int,Tile>();
        Tile Get(int key)
        {
            if (!tiles.TryGetValue(key,out var tile))
                tiles[key] = tile = MakeTile(echo,key);
            return tile;
        }
        foreach (var p in floor.cellBounds.allPositionsWithin)
        {
            if (!floor.HasTile(p)) continue;
            bool carpet = floor.GetTile(p).name=="Tile_Carpet_ClockReal";
            int style = carpet ? (p.x==0 && p.y!=0 && p.y!=7 ? 2 : 1) : 0;
            if (!walls.HasTile(p) && other.HasTile(p)) style=3;
            ground.SetTile(p,Get(style));
            if (!walls.HasTile(p)) continue;
            int mask=0;
            if (!walls.HasTile(p+Vector3Int.left)) mask|=1;
            if (!walls.HasTile(p+Vector3Int.right)) mask|=2;
            if (!walls.HasTile(p+Vector3Int.down)) mask|=4;
            if (!walls.HasTile(p+Vector3Int.up)) mask|=8;
            solid.SetTile(p,Get(16+mask));
            // Solo las paredes fijas llevan estantes. Los pasos variables quedan despejados.
            if (other.HasTile(p) && mask!=0 && floor.HasTile(p+Vector3Int.down) && floor.HasTile(p+Vector3Int.up))
                Place(side,echo?3:0,walls.GetCellCenterWorld(p),1.12f,1);
        }
        faces[side] = Place(side,echo?7:6,center,4.25f,3);
        foreach (var sr in WorldManager.Instance.RealWorldRoot.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!sr.name.StartsWith("Candelabra_")) continue;
            int id = sr.name.EndsWith("NW") ? 1 : sr.name.EndsWith("NE") ? 2 : 8;
            if (echo) id = id==1 ? 5 : 4;
            Place(side,id,sr.transform.position,id==1 || id==2 ? 2.15f : 1.45f,2);
        }
    }

    // 0 piedra, 1 y 2 alfombra, 3 paso dimensional, 16+ máscara de bordes sólidos.
    Tile MakeTile(bool echo, int key)
    {
        var tex = Keep(new Texture2D(32,32,TextureFormat.RGBA32,false));
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32 RGB(int n) => new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
        var trim = RGB(echo?0x86ffcf:0xf4c975);
        var pixels = new Color32[1024];
        for (int y=0;y<32;y++)
        for (int x=0;x<32;x++)
        {
            int u=key==2?y:x, v=key==2?x:y;
            int edge=Mathf.Min(v,31-v);
            int dx=Mathf.Abs(u-16), dy=Mathf.Abs(v-16);
            Color c = RGB(echo?0x162138:0x27534b);
            if (key>=16)
            {
                c = RGB(echo?0x49266a:0x592c2b);
                int d=32;
                if ((key&1)!=0) d=Mathf.Min(d,x);
                if ((key&2)!=0) d=Mathf.Min(d,31-x);
                if ((key&4)!=0) d=Mathf.Min(d,y);
                if ((key&8)!=0) d=Mathf.Min(d,31-y);
                if (d==0 || d==5 || y%16==0) c*=.37f;
                if (d==1 || d==3) c=RGB(echo?0xd9a2ff:0xffc782);
                if (d==2) c*=1.5f;
                if (key==16) c*=.32f;
                if (d>6 && dx+dy==6) c*=1.5f;
            }
            else if (key!=0)
            {
                c=RGB(echo?0x113937:0x8b2337);
                if (key==3) c=RGB(echo?0x24736b:0xa64b36);
                if (key!=3 && (edge==0 || edge==4)) c*=.42f;
                if ((key!=3 && (edge==1 || edge==3)) || dx+dy==6 || (dx==0 && dy<5) || (dy==0 && dx<5)) c=trim;
                if ((echo || key==3) && dy==0 && dx>6) c=trim;
            }
            else
            {
                if (x==0 || y==0) c*=.46f;
                if (x==1 || y==1) c*=1.2f;
                if (Mathf.Min(x,31-x)+edge==3) c=(Color)trim*.6f;
                if (echo && ((u==9 && v==12)||(u==24 && v==22))) c=trim;
            }
            c*=.94f+.012f*((x*31+y*17+x*y)%11);
            c.a=1;
            pixels[y*32+x]=c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        var tile=Keep(ScriptableObject.CreateInstance<Tile>());
        tile.sprite=Keep(Sprite.Create(tex,new Rect(0,0,32,32),Vector2.one*.5f,32,0,SpriteMeshType.FullRect));
        tile.colliderType=Tile.ColliderType.None;
        return tile;
    }

    void Switch(WorldType world)
    {
        rooms[0].SetActive(world==WorldType.Real);
        rooms[1].SetActive(world==WorldType.Echo);
    }

    void LightClock(int count,int total)
    {
        brightness=Mathf.Lerp(.78f,1f,count/(float)Mathf.Max(1,total));
    }

    void Update()
    {
        foreach (var face in faces)
            if (face) face.color=Color.Lerp(face.color,new Color(brightness,brightness,brightness),Time.deltaTime*4);
        for (int i=0;i<books.Count;i++)
        {
            var pos=books[i].localPosition;
            pos.y=Mathf.Floor(pos.y)+.5f+.09f*Mathf.Sin(Time.time*2+i);
            books[i].localPosition=pos;
        }
    }

    void OnDestroy()
    {
        WorldManager.OnWorldChanged -= Switch;
        LevelGoalManager.OnProgressChanged -= LightClock;
        foreach (var asset in owned) Destroy(asset);
    }
}
