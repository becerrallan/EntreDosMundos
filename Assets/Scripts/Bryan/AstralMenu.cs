using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

// Coordenadas de diseño en el mismo espacio que la ilustración, con origen arriba a la izquierda.
public sealed class AstralMenu : MonoBehaviour
{
    const float Width = 1672, Height = 941;
    static readonly Color Gold = new Color32(255,211,112,255);
    static readonly Color Ivory = new Color32(255,246,220,255);
    readonly RectTransform[] pages = new RectTransform[4];
    readonly Button[] focus = new Button[4];
    Font type, generated;
    MainMenuUI menu;
    int current;

    public bool Build(MainMenuUI owner)
    {
        var art = Resources.Load<Texture2D>("AstralMenu");
        if (!art) return false;
        menu = owner;
        type = generated = Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Liberation Serif","Arial"},42);
        if (!type) type = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        foreach (Transform old in transform) old.gameObject.SetActive(false);
        var backdrop = GameObject.Find("LiveMenuBackdrop");
        if (backdrop) backdrop.SetActive(false);
        var matte = Box(transform,"Fondo",0,0,0,0);
        matte.anchorMin=Vector2.zero;
        matte.anchorMax=Vector2.one;
        matte.gameObject.AddComponent<Image>().color=new Color32(6,6,23,255);
        var frame=Box(matte,"Observatorio",0,0,Width,Height);
        frame.anchorMin=frame.anchorMax=frame.pivot=Vector2.one*.5f;
        var fit=frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio=Width/Height;
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        frame.gameObject.AddComponent<RawImage>().texture=art;
        var stage=Box(frame,"Escenario",0,0,Width,Height);
        stage.anchorMin=stage.anchorMax=stage.pivot=Vector2.one*.5f;
        stage.gameObject.AddComponent<MenuArtScale>();
        Box(stage,"Brillos y bufanda",0,0,Width,Height).gameObject.AddComponent<AstralEffects>().raycastTarget=false;

        pages[0]=Box(stage,"Inicio",0,0,Width,Height);
        focus[0]=Option(0,"JUGAR",380,menu.PlayFromStart);
        Option(0,"SELECCIONAR NIVEL",457,menu.ShowLevelSelectPanel);
        Option(0,"CONTROLES",534,menu.ShowControlsPanel);
        Option(0,"CRÉDITOS",611,()=>Show(3));
        Option(0,"SALIR",688,menu.QuitGame);

        Page(stage,1,"SELECCIONAR NIVEL");
        focus[1]=Option(1,"El Jardín Olvidado",495,menu.LoadLevel1);
        Option(1,"El Observatorio Astral",586,menu.LoadLevel2);
        Option(1,"VOLVER",780,menu.ShowMainPanel);

        Page(stage,2,"CONTROLES");
        string[] keys={"WASD / Flechas","Espacio","E","R","Esc"};
        string[] actions={"Moverse","Cambiar de mundo","Interactuar","Reiniciar nivel","Pausar o reanudar"};
        for (int i=0;i<keys.Length;i++)
        {
            Label(pages[2],keys[i],68,463+56*i,225,52,28,Gold);
            Label(pages[2],actions[i],297,463+56*i,353,52,29,Ivory);
        }
        focus[2]=Option(2,"VOLVER",780,menu.ShowMainPanel);

        Page(stage,3,"CRÉDITOS");
        Label(pages[3],"Diseño y desarrollo",70,478,550,55,31,Gold);
        Label(pages[3],"Allan Becerra\nBryan",70,540,560,118,42,Ivory);
        Label(pages[3],"Creado con Unity",70,682,560,52,27,Ivory);
        focus[3]=Option(3,"VOLVER",780,menu.ShowMainPanel);
        return true;
    }

    void Page(Transform parent,int index,string heading)
    {
        var page=pages[index]=Box(parent,heading,0,0,Width,Height);
        Box(page,"Panel",21,359,637,536).gameObject.AddComponent<Image>().color=new Color32(7,8,28,241);
        Label(page,heading,67,372,574,68,40,Gold);
        Box(page,"Filete",69,446,515,2).gameObject.AddComponent<Image>().color=Gold;
    }

    static RectTransform Box(Transform parent,string title,float x,float y,float w,float h)
    {
        var rect=(RectTransform)new GameObject(title,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
        rect.sizeDelta=new Vector2(w,h);
        rect.anchoredPosition=new Vector2(x,-y);
        return rect;
    }

    Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color)
    {
        var text=Box(parent,value,x,y,w,h).gameObject.AddComponent<Text>();
        text.font=type;
        text.fontSize=size;
        text.text=value;
        text.color=color;
        text.raycastTarget=false;
        text.alignment=TextAnchor.MiddleLeft;
        text.resizeTextForBestFit=true;
        text.resizeTextMinSize=20;
        text.resizeTextMaxSize=size;
        return text;
    }

    Button Option(int page,string name,float y,UnityAction action)
    {
        var rect=Box(pages[page],name,32,y,562,72);
        var bg=rect.gameObject.AddComponent<Image>();
        bg.color=Color.clear;
        var button=rect.gameObject.AddComponent<Button>();
        button.targetGraphic=bg;
        button.transition=Selectable.Transition.None;
        button.navigation=new Navigation {mode=Navigation.Mode.Vertical};
        button.onClick.AddListener(()=>{
            if (AudioManager.Instance) AudioManager.Instance.PlayUiClick();
            action.Invoke();
        });
        int size=name.Length>14 ? 37 : 42;
        var label=Label(rect,name,69,0,485,72,size,Ivory);
        label.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(2,-2);
        var diamond=Box(rect,"Selección",21,22,21,21);
        diamond.pivot=Vector2.one*.5f;
        diamond.anchoredPosition=new Vector2(31,-36);
        diamond.localRotation=Quaternion.Euler(0,0,45);
        diamond.gameObject.AddComponent<Image>().color=Gold;
        Box(diamond,"Centro",4,4,13,13).gameObject.AddComponent<Image>().color=new Color32(37,21,44,255);
        var effect=rect.gameObject.AddComponent<AstralOption>();
        effect.Init(button,label,diamond,Gold);
        return button;
    }

    public void Show(int page)
    {
        current=page;
        for (int i=0;i<pages.Length;i++) pages[i].gameObject.SetActive(i==page);
        focus[page].Select();
    }

    void Update()
    {
        if (current!=0 && Input.GetKeyDown(KeyCode.Escape)) menu.ShowMainPanel();
        if (EventSystem.current && !EventSystem.current.currentSelectedGameObject)
            focus[current].Select();
    }

    void OnDestroy()
    {
        if (generated) Destroy(generated);
    }
}

sealed class MenuArtScale : MonoBehaviour
{
    void LateUpdate()
    {
        float scale=((RectTransform)transform.parent).rect.width/1672f;
        transform.localScale=new Vector3(scale,scale,1);
    }
}

sealed class AstralOption : MonoBehaviour, IPointerEnterHandler
{
    Button button;
    Text label;
    RectTransform diamond;
    Color baseColor,gold;
    float glow;
    public void Init(Button target,Text text,RectTransform marker,Color accent)
    {
        button=target;
        label=text;
        baseColor=text.color;
        diamond=marker;
        gold=accent;
        diamond.gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (EventSystem.current.currentSelectedGameObject==gameObject) return;
        button.Select();
        if (AudioManager.Instance) AudioManager.Instance.PlayUiHover();
    }

    void Update()
    {
        bool active=EventSystem.current && EventSystem.current.currentSelectedGameObject==gameObject;
        glow=Mathf.MoveTowards(glow,active?1:0,Time.unscaledDeltaTime*8);
        label.color=Color.Lerp(baseColor,gold,glow);
        label.rectTransform.anchoredPosition=new Vector2(69+10*glow,0);
        diamond.gameObject.SetActive(active);
        if (active) diamond.localScale=Vector3.one*(1+.12f*Mathf.Sin(Time.unscaledTime*4));
    }
}
