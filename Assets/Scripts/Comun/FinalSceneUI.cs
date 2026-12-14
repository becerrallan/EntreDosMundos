using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controlador de la escena final (03_Final) con resumen de partida leído de GameManager — Autor: Allan Becerra
public class FinalSceneUI : MonoBehaviour
{
    private const string NombreEscenaFinal = "03_Final";

    // Gancho opcional para que el módulo LINQ (Bryan) formatee el detalle avanzado de objetos.
    public static Func<IReadOnlyList<RegistroObjeto>, string> FormateadorResumenExterno { get; set; }

    [SerializeField] private string escenaNivel1 = "01_Nivel_Jardin";
    [SerializeField] private string escenaMenu = "00_MainMenu";

    private Font _fuente;
    private Font _fuenteGenerada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarArranque()
    {
        SceneManager.sceneLoaded -= ManejarEscenaCargada;
        SceneManager.sceneLoaded += ManejarEscenaCargada;
        IntentarConstruirEnEscenaActual(SceneManager.GetActiveScene());
    }

    private static void ManejarEscenaCargada(Scene scene, LoadSceneMode mode)
    {
        IntentarConstruirEnEscenaActual(scene);
    }

    private static void IntentarConstruirEnEscenaActual(Scene scene)
    {
        if (scene.name != NombreEscenaFinal)
        {
            return;
        }

        if (FindFirstObjectByType<FinalSceneUI>() != null)
        {
            return;
        }

        GameObject go = new GameObject("FinalSceneUI");
        go.AddComponent<FinalSceneUI>();
    }

    private void Start()
    {
        Time.timeScale = 1f;
        AsegurarEventSystem();
        ConfigurarCamara();
        ConstruirInterfazResumen();
    }

    private void OnDestroy()
    {
        if (_fuenteGenerada != null)
        {
            Destroy(_fuenteGenerada);
        }
    }

    private static void AsegurarEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private static void ConfigurarCamara()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.11f, 1f);
        }
    }

    private void ConstruirInterfazResumen()
    {
        _fuente = _fuenteGenerada = Font.CreateDynamicFontFromOSFont(
            new[] { "Georgia", "Times New Roman", "Liberation Serif", "Arial" }, 36);
        if (_fuente == null)
        {
            _fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        GameObject canvasObj = new GameObject("FinalCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasObj.transform;

        // Fondo oscuro estelar
        CrearPanel(root, "Fondo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.11f, 1f));

        // Tarjeta central de resumen
        RectTransform tarjeta = CrearPanel(
            root, "TarjetaResumen",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(960f, 760f),
            new Color(0.07f, 0.09f, 0.19f, 0.96f));

        CrearTexto(tarjeta, "Titulo", "ECOS DEL UMBRAL — VICTORIA", 48, new Color(1f, 0.84f, 0.44f),
            new Vector2(0f, 305f), new Vector2(880f, 68f), TextAnchor.MiddleCenter);

        CrearTexto(tarjeta, "Subtitulo", "Has restaurado el equilibrio entre el Mundo Real y el Mundo de los Ecos.", 24,
            new Color(0.86f, 0.90f, 0.98f), new Vector2(0f, 245f), new Vector2(860f, 44f), TextAnchor.MiddleCenter);

        // Línea divisoria dorada
        CrearPanel(tarjeta, "Separador", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 210f), new Vector2(780f, 3f), new Color(1f, 0.82f, 0.42f, 0.8f));

        int puntaje = GameManager.Instance != null ? GameManager.Instance.Puntaje : 0;
        float tiempoTotal = GameManager.Instance != null ? GameManager.Instance.TiempoTotalJugado : 0f;
        int vidas = GameManager.Instance != null ? GameManager.Instance.Vidas : 3;
        int vidasMax = GameManager.Instance != null ? GameManager.Instance.VidasMaximas : 3;
        IReadOnlyList<RegistroObjeto> objetos = GameManager.Instance != null
            ? GameManager.Instance.ObjetosRecolectados
            : Array.Empty<RegistroObjeto>();

        int segTotales = Mathf.RoundToInt(tiempoTotal);
        string tiempoFormato = $"{segTotales / 60:00}:{segTotales % 60:00}";

        string metricas = $"PUNTAJE TOTAL:  {puntaje}\n" +
                          $"TIEMPO TOTAL:  {tiempoFormato}\n" +
                          $"VIDAS RESTANTES:  {vidas} / {vidasMax}\n" +
                          $"OBJETOS RECOLECTADOS:  {objetos.Count}";

        CrearTexto(tarjeta, "Metricas", metricas, 30, Color.white,
            new Vector2(0f, 95f), new Vector2(780f, 190f), TextAnchor.MiddleCenter);

        string detalleObjetos = ConstruirDetalleObjetos(objetos);
        RectTransform cajaObjetos = CrearPanel(tarjeta, "CajaObjetos", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -110f), new Vector2(820f, 195f), new Color(0.04f, 0.06f, 0.14f, 0.92f));

        CrearTexto(cajaObjetos, "DetalleObjetos", detalleObjetos, 22, new Color(0.82f, 0.93f, 1f),
            Vector2.zero, new Vector2(780f, 175f), TextAnchor.MiddleCenter);

        CrearBoton(tarjeta, "BtnJugarDeNuevo", "JUGAR DE NUEVO", new Vector2(-190f, -290f),
            new Color(0.22f, 0.56f, 0.48f, 1f), JugarDeNuevo);

        CrearBoton(tarjeta, "BtnVolverMenu", "VOLVER AL MENÚ", new Vector2(190f, -290f),
            new Color(0.24f, 0.30f, 0.52f, 1f), VolverAlMenu);
    }

    private static string ConstruirDetalleObjetos(IReadOnlyList<RegistroObjeto> objetos)
    {
        if (FormateadorResumenExterno != null)
        {
            return FormateadorResumenExterno.Invoke(objetos);
        }

        if (objetos == null || objetos.Count == 0)
        {
            return "Sin objetos registrados en esta sesión.";
        }

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Hitos y objetos recuperados:");
        int mostrados = Mathf.Min(objetos.Count, 6);
        for (int i = 0; i < mostrados; i++)
        {
            RegistroObjeto item = objetos[i];
            sb.AppendLine($"• {item.Nombre} ({item.Escena}) — +{item.Puntos} pts");
        }

        if (objetos.Count > mostrados)
        {
            sb.Append($"... y {objetos.Count - mostrados} más.");
        }

        return sb.ToString();
    }

    private static RectTransform CrearPanel(Transform parent, string nombre, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        obj.GetComponent<Image>().color = color;
        return rect;
    }

    private Text CrearTexto(Transform parent, string nombre, string contenido, int tamano, Color color, Vector2 pos, Vector2 size, TextAnchor alineacion)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        Text texto = obj.GetComponent<Text>();
        texto.font = _fuente;
        texto.fontSize = tamano;
        texto.text = contenido;
        texto.color = color;
        texto.alignment = alineacion;
        texto.raycastTarget = false;
        return texto;
    }

    private void CrearBoton(Transform parent, string nombre, string etiqueta, Vector2 pos, Color colorFondo, UnityEngine.Events.UnityAction accion)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(320f, 64f);

        Image img = obj.GetComponent<Image>();
        img.color = colorFondo;

        Button btn = obj.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(accion);

        CrearTexto(obj.transform, "Texto", etiqueta, 25, Color.white, Vector2.zero, new Vector2(300f, 54f), TextAnchor.MiddleCenter);
    }

    public void JugarDeNuevo()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.IniciarNuevaPartida();
        }

        CargarEscena(escenaNivel1);
    }

    public void VolverAlMenu()
    {
        CargarEscena(escenaMenu);
    }

    private static void CargarEscena(string nombreEscena)
    {
        Time.timeScale = 1f;
        if (PlayerController.CustomSceneLoader != null)
        {
            PlayerController.CustomSceneLoader.Invoke(nombreEscena);
        }
        else
        {
            SceneManager.LoadScene(nombreEscena);
        }
    }
}
