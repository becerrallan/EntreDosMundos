using UnityEngine;
using UnityEngine.EventSystems;

// Respuesta táctil de escala y audio para botones de interfaz — Autor: Allan Becerra
/// <summary>
/// Añade una animación táctil de escala suave al pasar el ratón o hacer clic en botones UI.
/// </summary>
public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.06f;
    [SerializeField] private float pressedScale = 0.96f;
    [SerializeField] private float lerpSpeed = 14f;

    private Vector3 _baseScale = Vector3.one;
    private float _targetMultiplier = 1f;

    private void Awake()
    {
        _baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        _targetMultiplier = 1f;
        transform.localScale = _baseScale;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * _targetMultiplier, Time.unscaledDeltaTime * lerpSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _targetMultiplier = hoverScale;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUiHover();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _targetMultiplier = 1f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _targetMultiplier = pressedScale;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUiClick();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _targetMultiplier = hoverScale;
    }
}
