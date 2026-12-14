using System.Collections;
using UnityEngine;

// Péndulo del mundo real con intervalo entre impactos — Autor: Bryan
public sealed class PenduloAstral : EntidadObservatorioBase
{
    private SpriteRenderer gema, brazo;
    private Texture2D textura;
    private bool recargando;
    private readonly Vector3 eje = new Vector3(-12.5f, 5.4f, 0);

    private void Start()
    {
        Alcance = .65f;
        textura = new Texture2D(32,32) { filterMode = FilterMode.Point };
        for (int y=0; y<32; y++)
        for (int x=0; x<32; x++)
        {
            float d = Mathf.Abs(x-15.5f) + Mathf.Abs(y-15.5f);
            textura.SetPixel(x,y, d>16 ? Color.clear : d>13 ? new Color(.28f,.1f,.05f) :
                d>10 ? new Color(1,.76f,.3f) : d>5 ? new Color(.94f,.21f,.12f) : Color.white);
        }
        textura.Apply();
        gema = gameObject.AddComponent<SpriteRenderer>();
        gema.sprite = Sprite.Create(textura,new Rect(0,0,32,32),Vector2.one*.5f,32);
        gema.sortingOrder = 31;
        brazo = new GameObject("Cadena").AddComponent<SpriteRenderer>();
        brazo.transform.SetParent(transform);
        brazo.sprite = Sprite.Create(textura,new Rect(15,15,1,1),Vector2.one*.5f,1);
        brazo.color = new Color(1,.72f,.28f);
        brazo.transform.localScale = new Vector3(.065f,2.25f,1);
        brazo.sortingOrder = 30;
        gema.enabled = brazo.enabled = false;
    }

    protected override void Actuar(PlayerController jugador)
    {
        gema.enabled = brazo.enabled = WorldManager.Instance.CurrentWorld == WorldType.Real;
        if (!gema.enabled) return;
        float angulo = .85f * Mathf.Sin(Time.time * 1.9f);
        transform.position = eje + new Vector3(Mathf.Sin(angulo),-Mathf.Cos(angulo),0) * 2.25f;
        brazo.transform.position = (eje + transform.position) / 2;
        brazo.transform.rotation = Quaternion.Euler(0,0,angulo * Mathf.Rad2Deg);
        if (!recargando && Vector2.Distance(jugador.transform.position,transform.position) <= Alcance &&
            GameManager.Instance.AplicarDanio(1,"Péndulo astral")) StartCoroutine(Recargar());
    }

    private IEnumerator Recargar()
    {
        recargando = true;
        gema.color = new Color(1,1,1,.45f);
        yield return new WaitForSeconds(2);
        gema.color = Color.white;
        recargando = false;
    }

    private void OnDestroy()
    {
        if (gema) Destroy(gema.sprite);
        if (brazo) Destroy(brazo.sprite);
        if (textura) Destroy(textura);
    }
}
