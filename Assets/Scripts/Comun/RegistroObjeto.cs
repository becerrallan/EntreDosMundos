using System;
using UnityEngine;

// Modelo serializable de un objeto o hito recolectado durante la partida — Autor: Allan Becerra
[Serializable]
public class RegistroObjeto
{
    [SerializeField] private string id;
    [SerializeField] private string nombre;
    [SerializeField] private string escena;
    [SerializeField] private int puntos;
    [SerializeField] private float segundoDeCaptura;

    public string Id
    {
        get => id;
        set => id = string.IsNullOrWhiteSpace(value) ? "Objeto" : value.Trim();
    }

    public string Nombre
    {
        get => nombre;
        set => nombre = string.IsNullOrWhiteSpace(value) ? "Objeto sin nombre" : value.Trim();
    }

    public string Escena
    {
        get => escena;
        set => escena = string.IsNullOrWhiteSpace(value) ? "Desconocida" : value.Trim();
    }

    public int Puntos
    {
        get => puntos;
        set => puntos = Mathf.Max(0, value);
    }

    public float SegundoDeCaptura
    {
        get => segundoDeCaptura;
        set => segundoDeCaptura = Mathf.Max(0f, value);
    }

    public RegistroObjeto()
    {
    }

    public RegistroObjeto(string id, string nombre, string escena, int puntos, float segundoDeCaptura)
    {
        Id = id;
        Nombre = nombre;
        Escena = escena;
        Puntos = puntos;
        SegundoDeCaptura = segundoDeCaptura;
    }
}
