using UnityEngine;

// Efecto sutil de flotación vertical para objetos y luces — Autor: Allan Becerra
/// <summary>
/// Efecto suave de flotación vertical compatible tanto con objetos 2D (coleccionables, portales)
/// como con elementos de UI con RectTransform (por ejemplo, el título del Menú Principal).
/// Se pausa automáticamente mientras un WorldObject está siendo cargado por el jugador.
/// </summary>
public class FloatingEffect : MonoBehaviour
{
    [Tooltip("En objetos 2D usa valores pequeños (ej. 0.08). En títulos UI usa píxeles (ej. 10).")]
    [SerializeField] private float amplitude = 0.08f;
    [SerializeField] private float frequency = 2.6f;
    [SerializeField] private bool useUnscaledTime = false;
    [SerializeField] private Transform visualChild;

    private Vector3 _baseLocalPos;
    private Vector2 _baseAnchoredPos;
    private RectTransform _rectTransform;
    private WorldObject _worldObject;
    private float _phaseOffset;

    private void Awake()
    {
        _worldObject = GetComponentInParent<WorldObject>();

        if (visualChild == null)
        {
            visualChild = transform;
        }

        _rectTransform = visualChild as RectTransform;
        if (_rectTransform != null)
        {
            _baseAnchoredPos = _rectTransform.anchoredPosition;
        }
        else
        {
            _baseLocalPos = visualChild.localPosition;
        }

        _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (visualChild == null)
        {
            return;
        }

        if (_worldObject != null && _worldObject.IsCarried)
        {
            if (_rectTransform == null)
            {
                visualChild.localPosition = Vector3.zero;
            }

            return;
        }

        float time = useUnscaledTime ? Time.unscaledTime : Time.time;
        float offsetY = Mathf.Sin(time * frequency + _phaseOffset) * amplitude;

        if (_rectTransform != null)
        {
            _rectTransform.anchoredPosition = _baseAnchoredPos + new Vector2(0f, offsetY);
        }
        else
        {
            visualChild.localPosition = _baseLocalPos + new Vector3(0f, offsetY, 0f);
        }
    }
}
