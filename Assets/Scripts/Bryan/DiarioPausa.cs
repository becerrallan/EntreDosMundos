using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Diario del Guardián con estadísticas en vivo y navegación de pausa — Autor: Bryan
public sealed class DiarioPausa : MonoBehaviour
{
    private static readonly Color Tinta = new Color32(68,28,17,255);
    private static readonly Color Lacre = new Color32(125,29,31,255);
    private readonly Button[] botones = new Button[5];
    private readonly Text[] etiquetas = new Text[5];
    private RectTransform libro;
    private Text titulo, estado, cifras, nivel;
    private Font fuente;
    private CanvasGroup grupo;
    private AudioClip hoja;
    private float inicio;
    private bool confirmar;

    public static DiarioPausa Crear(Transform padre, PauseMenuUI pausa, UnityAction volumen)
    {
        var textura = Resources.Load<Texture2D>("Diario");
        if (!textura) return null;
        var fondo = Caja(padre,"Diario de pausa",0,0,0,0);
        fondo.anchorMin=Vector2.zero;
        fondo.anchorMax=Vector2.one;
        fondo.gameObject.AddComponent<Image>().color=new Color(0.01f,0.01f,0.05f,.8f);
        var diario=fondo.gameObject.AddComponent<DiarioPausa>();
        diario.Preparar(textura,pausa,volumen);
        return diario;
    }

    private static RectTransform Caja(Transform padre,string nombre,float x,float y,float ancho,float alto)
    {
        var r=(RectTransform)new GameObject(nombre,typeof(RectTransform)).transform;
        r.SetParent(padre,false);
        r.sizeDelta=new Vector2(ancho,alto);
        r.anchoredPosition=new Vector2(x,y);
        return r;
    }

    private Text Texto(Transform padre,string valor,float x,float y,float ancho,int tam)
    {
        var t=Caja(padre,valor,x,y,ancho,84).gameObject.AddComponent<Text>();
        t.font=fuente ? fuente : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.alignment=TextAnchor.MiddleCenter;
        t.fontStyle=FontStyle.Bold;
        t.resizeTextForBestFit=true;
        t.resizeTextMinSize=18;
        t.resizeTextMaxSize=tam;
        t.fontSize=tam;
        t.color=Tinta;
        t.text=valor;
        t.raycastTarget=false;
        return t;
    }

    private void Preparar(Texture2D textura, PauseMenuUI pausa, UnityAction volumen)
    {
        fuente=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Arial"},42);
        grupo=gameObject.AddComponent<CanvasGroup>();
        libro=Caja(transform,"Libro",0,0,1536,1024);
        libro.gameObject.AddComponent<RawImage>().texture=textura;
        titulo=Texto(libro,"PAUSA",305,323,500,75);
        nivel=Texto(libro,"Nivel",-308,-65,492,37);
        nivel.color=Lacre;
        cifras=Texto(libro,"Progreso",-308,-174,500,32);
        cifras.rectTransform.sizeDelta=new Vector2(500,151);
        cifras.lineSpacing=1.18f;
        estado=Texto(libro,"ESC  ·  Volver",305,-208,480,28);
        estado.color=Lacre;
        UnityAction[] acciones={pausa.ResumeGame, Guardar, pausa.RestartLevel, volumen, pausa.ReturnToMainMenu};
        string[] nombres={"REANUDAR","GUARDAR PARTIDA","REINICIAR NIVEL","VOLUMEN","MENÚ PRINCIPAL"};
        for (int i=0;i<5;i++)
        {
            var r=Caja(libro,nombres[i],305,214-89*i,492,77);
            var fondo=r.gameObject.AddComponent<Image>();
            var b=botones[i]=r.gameObject.AddComponent<Button>();
            b.transition=Selectable.Transition.None;
            b.targetGraphic=fondo;
            b.navigation=new Navigation{mode=Navigation.Mode.Vertical};
            b.onClick.AddListener(acciones[i]);
            var hover = r.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => b.Select());
            hover.triggers.Add(enter);
            etiquetas[i]=Texto(r,nombres[i],0,0,476,35);
            Caja(r,"Línea",0,-40,466,2).gameObject.AddComponent<Image>().color=new Color(.5f,.21f,.07f,.5f);
        }
        // Ruido filtrado en dos pulsos para el roce de las hojas.
        var muestras=new float[10584];
        var azar=new System.Random(19);
        float filtro=0;
        for(int i=0;i<muestras.Length;i++)
        {
            float t=i/(float)muestras.Length;
            filtro=Mathf.Lerp(filtro,(float)azar.NextDouble()*2-1,.33f);
            muestras[i]=filtro*Mathf.Sin(Mathf.PI*t)*(.35f+.25f*Mathf.Cos(t*13));
        }
        hoja=AudioClip.Create("Papel",muestras.Length,1,44100,false);
        hoja.SetData(muestras,0);
    }

    private void Guardar()
    {
        estado.text=SistemaGuardado.GuardarAhora() ? "Partida guardada" : "No se pudo guardar";
    }

    public void Mostrar(bool abrir)
    {
        gameObject.SetActive(abrir);
        if (!abrir) return;
        transform.SetAsLastSibling();
        inicio=Time.unscaledTime;
        grupo.alpha=0;
        if (AudioManager.Instance) AudioManager.Instance.PlaySfx(hoja,.55f);
        var g=GameManager.Instance;
        var l=LevelGoalManager.Instance;
        if(g && l)
        {
            int s=Mathf.CeilToInt(g.TiempoRestante);
            nivel.text=l.IsFinalLevel ? "El Observatorio Astral" : "El Jardín Olvidado";
            cifras.text=$"Vidas  {g.Vidas}/{g.VidasMaximas}     ·     {g.Puntaje} pts\nTiempo restante   {s/60:00}:{s%60:00}\n{(l.IsFinalLevel?"Piezas":"Semillas")}   {l.FilledCount}/{l.TotalCount}";
        }
        Confirmar(false);
    }

    public void Confirmar(bool mostrar)
    {
        confirmar=mostrar;
        titulo.text=mostrar?"¿Reiniciar nivel?":"PAUSA";
        estado.text=mostrar?"Perderás el progreso del nivel":"ESC  ·  Volver";
        etiquetas[0].text=mostrar?"CANCELAR":"REANUDAR";
        etiquetas[2].text=mostrar?"SÍ, REINICIAR":"REINICIAR NIVEL";
        for(int i=0;i<5;i++)
        {
            botones[i].gameObject.SetActive(!mostrar || i==0 || i==2);
            ((RectTransform)botones[i].transform).anchoredPosition=new Vector2(305,mostrar?106-64*i:214-89*i);
        }
        if(isActiveAndEnabled) botones[0].Select();
    }

    private void Update()
    {
        float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-inicio)/.22f);
        var area=((RectTransform)transform).rect;
        libro.localScale=Vector3.one*Mathf.Min(area.width/1590,area.height/1050);
        libro.anchoredPosition=Vector2.down*60*(1-t);
        grupo.alpha=t;
        if (!confirmar) etiquetas[3].text=$"VOLUMEN  {Mathf.RoundToInt(AudioListener.volume*100)} %";
        if(!EventSystem.current)return;
        if(!EventSystem.current.currentSelectedGameObject) botones[0].Select();
        for(int i=0;i<5;i++)
        {
            bool foco=EventSystem.current.currentSelectedGameObject==botones[i].gameObject;
            botones[i].targetGraphic.color=foco?Lacre:Color.clear;
            etiquetas[i].color=foco?new Color32(255,232,184,255):Tinta;
        }
    }

    private void OnDestroy()
    {
        if(fuente)Destroy(fuente);
        if(hoja)Destroy(hoja);
    }
}
