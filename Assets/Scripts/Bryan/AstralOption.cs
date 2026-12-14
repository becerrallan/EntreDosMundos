using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Ilumina la opción seleccionada y reproduce el sonido de navegación — Autor: Bryan
public sealed class AstralOption : MonoBehaviour, IPointerEnterHandler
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
        if (!button.interactable || EventSystem.current.currentSelectedGameObject==gameObject) return;
        button.Select();
        if (AudioManager.Instance) AudioManager.Instance.PlayUiHover();
    }

    void Update()
    {
        if (!button.interactable)
        {
            label.color=new Color32(139,142,163,255);
            diamond.gameObject.SetActive(false);
            return;
        }
        bool active=EventSystem.current && EventSystem.current.currentSelectedGameObject==gameObject;
        glow=Mathf.MoveTowards(glow,active?1:0,Time.unscaledDeltaTime*8);
        label.color=Color.Lerp(baseColor,gold,glow);
        label.rectTransform.anchoredPosition=new Vector2(69+10*glow,0);
        diamond.gameObject.SetActive(active);
        if (active) diamond.localScale=Vector3.one*(1+.12f*Mathf.Sin(Time.unscaledTime*4));
    }
}
