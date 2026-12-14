using UnityEngine;

// Ajusta la composición al tamaño de pantalla — Autor: Bryan
public sealed class MenuArtScale : MonoBehaviour
{
    void LateUpdate()
    {
        float scale=((RectTransform)transform.parent).rect.width/1672f;
        transform.localScale=new Vector3(scale,scale,1);
    }
}
