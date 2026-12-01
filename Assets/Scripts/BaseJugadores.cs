using System;
using System.Collections.Generic;
using UnityEngine;

// Datos de un jugador tal como vienen en Resources/jugadores.json
[Serializable]
public class DatosJugador
{
    public string codigo;      // Debe coincidir con el Name de la imagen en BibliotecaEstampas
    public string nombre;
    public string pais;
    public string posicion;    // DELANTERO, MEDIO, DEFENSA o PORTERO
    public string nacimiento;
    public string altura;
    public string peso;
    public string equipo;
    public int[] stats;        // VEL, TIR, PAS, REG, DEF, FIS (0-100)
    public string descripcionJugada;
    public float[] jugada;     // 4 puntos de control de Bézier (x,y,z) en metros, relativos a la estampa
}

[Serializable]
class ListaJugadores
{
    public DatosJugador[] jugadores;
}

// Carga el JSON una sola vez y permite buscar jugadores por código de estampa.
public static class BaseJugadores
{
    public static readonly string[] NombresStats = { "VEL", "TIR", "PAS", "REG", "DEF", "FIS" };

    static Dictionary<string, DatosJugador> tabla;

    public static DatosJugador Obtener(string codigo)
    {
        if (tabla == null) Cargar();
        return tabla.TryGetValue(codigo, out var datos) ? datos : null;
    }

    static void Cargar()
    {
        tabla = new Dictionary<string, DatosJugador>();

        var archivo = Resources.Load<TextAsset>("jugadores");
        if (archivo == null)
        {
            Debug.LogError("[Estampa] No se encontró Assets/Resources/jugadores.json");
            return;
        }

        var lista = JsonUtility.FromJson<ListaJugadores>(archivo.text);
        foreach (var jugador in lista.jugadores)
            tabla[jugador.codigo] = jugador;

        Debug.Log($"[Estampa] Base de datos cargada: {tabla.Count} jugadores");
    }
}
