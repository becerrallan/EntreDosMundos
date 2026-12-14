using System.Collections.Generic;
using UnityEngine;

// Orquestador del Nivel 1 que despliega los peligros dimensionales del Jardín — Autor: Allan Becerra
public class ControladorJardin : MonoBehaviour
{
    private readonly List<PeligroJardinBase> _peligros = new List<PeligroJardinBase>();
    private Sprite _spriteNucleo;
    private Sprite _spriteAura;

    public IReadOnlyList<PeligroJardinBase> Peligros => _peligros;

    public void InicializarPeligros()
    {
        if (_peligros.Count > 0)
        {
            return;
        }

        _spriteNucleo = CrearSpriteCirculo(64, bordeSuave: false);
        _spriteAura = CrearSpriteCirculo(64, bordeSuave: true);

        // Ala Oeste: espora en la isla central y centinela patrullando el borde oeste
        CrearEspora("Espora_AlaOeste", new Vector3(-9.5f, 3.5f, 0f), WorldType.Real, 2.8f, 1.85f);
        CrearCentinela("Centinela_AlaOeste", new Vector3(-14.5f, -3.5f, 0f), new Vector3(-14.5f, 1.5f, 0f), WorldType.Real, 3.2f);

        // Ala Norte: espora en el pasillo medio y centinela patrullando el corredor abierto y = 8 (Mundo Eco)
        CrearEspora("Espora_AlaNorte", new Vector3(0.5f, 10.5f, 0f), WorldType.Real, 2.7f, 1.8f);
        CrearCentinela("Centinela_AlaNorte", new Vector3(-4.5f, 8.5f, 0f), new Vector3(4.5f, 8.5f, 0f), WorldType.Echo, 3.4f);

        // Ala Este: espora antes del río interior (Eco) y centinela guardando el corredor sur (Real)
        CrearEspora("Espora_AlaEste", new Vector3(7.5f, 3.5f, 0f), WorldType.Echo, 2.8f, 1.85f);
        CrearCentinela("Centinela_AlaEste", new Vector3(7.5f, -2.5f, 0f), new Vector3(14.5f, -2.5f, 0f), WorldType.Real, 3.4f);
    }

    private void CrearEspora(string nombre, Vector3 posicion, WorldType mundo, float radioDeteccion, float radioExplosion)
    {
        GameObject obj = CrearBaseObjeto(nombre, posicion, 0.78f, radioDeteccion * 1.15f, out SpriteRenderer cuerpo, out SpriteRenderer aura);
        EsporaCorrupta espora = obj.AddComponent<EsporaCorrupta>();
        espora.RadioDeteccion = radioDeteccion;
        espora.RadioExplosion = radioExplosion;
        espora.Danio = 1;
        espora.TiempoEnfriamiento = 1.8f;
        espora.ConfigurarVisuales(cuerpo, aura, mundo);
        _peligros.Add(espora);
    }

    private void CrearCentinela(string nombre, Vector3 puntoA, Vector3 puntoB, WorldType mundo, float radioDeteccion)
    {
        GameObject obj = CrearBaseObjeto(nombre, puntoA, 0.86f, radioDeteccion * 0.85f, out SpriteRenderer cuerpo, out SpriteRenderer aura);
        CentinelaBrote centinela = obj.AddComponent<CentinelaBrote>();
        centinela.RadioDeteccion = radioDeteccion;
        centinela.Danio = 1;
        centinela.TiempoEnfriamiento = 1.5f;
        centinela.ConfigurarRuta(puntoA, puntoB);
        centinela.ConfigurarVisuales(cuerpo, aura, mundo);
        _peligros.Add(centinela);
    }

    private GameObject CrearBaseObjeto(string nombre, Vector3 posicion, float escalaCuerpo, float escalaAura, out SpriteRenderer cuerpo, out SpriteRenderer aura)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        go.transform.position = posicion;
        go.transform.localScale = Vector3.one * escalaCuerpo;

        cuerpo = go.AddComponent<SpriteRenderer>();
        cuerpo.sprite = _spriteNucleo;
        cuerpo.sortingOrder = 6;

        GameObject auraObj = new GameObject("Aura");
        auraObj.transform.SetParent(go.transform, false);
        auraObj.transform.localPosition = Vector3.zero;
        auraObj.transform.localScale = Vector3.one * (escalaAura / escalaCuerpo);

        aura = auraObj.AddComponent<SpriteRenderer>();
        aura.sprite = _spriteAura;
        aura.sortingOrder = 5;

        return go;
    }

    private static Sprite CrearSpriteCirculo(int tamano, bool bordeSuave)
    {
        Texture2D tex = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float centro = (tamano - 1) * 0.5f;
        float radio = tamano * 0.46f;
        Color32[] pixeles = new Color32[tamano * tamano];

        for (int y = 0; y < tamano; y++)
        {
            for (int x = 0; x < tamano; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(centro, centro)) / radio;
                float alpha;

                if (bordeSuave)
                {
                    alpha = d <= 1f ? Mathf.Clamp01((1f - d) * 0.9f) : 0f;
                }
                else
                {
                    alpha = d <= 0.82f ? 1f : Mathf.Clamp01((1f - d) / 0.18f);
                }

                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                byte brillo = (byte)(!bordeSuave && d < 0.35f ? 255 : 225);
                pixeles[y * tamano + x] = new Color32(brillo, brillo, brillo, a);
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tamano, tamano), Vector2.one * 0.5f, tamano);
    }
}
