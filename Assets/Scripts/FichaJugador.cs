using TMPro;
using UnityEngine;

// Va en la raíz del prefab ContenidoEstampa.
// Llena la ficha con los datos del jugador y alterna entre el modo ficha y el modo jugada.
public class FichaJugador : MonoBehaviour
{
    [Header("Ficha")]
    [SerializeField] GameObject ficha;            // objeto hijo "Ficha"
    [SerializeField] TextMeshPro textoNombre;
    [SerializeField] TextMeshPro textoDatos;
    [SerializeField] RadarProcedural radar;

    [Header("Jugada")]
    [SerializeField] ReproductorJugada jugada;    // objeto hijo "Jugada"

    public DatosJugador Datos { get; private set; }

    bool visible = true;
    bool modoJugada;

    void Awake() => Aplicar();

    public void Configurar(string codigo)
    {
        Datos = BaseJugadores.Obtener(codigo);

        if (Datos == null)
        {
            textoNombre.text = codigo;
            textoDatos.text = "Sin datos registrados";
            Debug.LogWarning($"[Estampa] No hay datos en el JSON para {codigo}");
            return;
        }

        textoNombre.text = $"<b>{Datos.nombre}</b>";
        textoDatos.text =
            $"<b>{Datos.posicion}</b>\n" +
            $"{Datos.pais} - {codigo}\n" +
            $"Nacimiento: {Datos.nacimiento}\n" +
            $"Altura: {Datos.altura}   Peso: {Datos.peso}\n" +
            $"{Datos.equipo}";

        if (radar != null)
            radar.Construir(Datos.stats, BaseJugadores.NombresStats);
    }

    // Lo llama DetectorEstampas según el estado de seguimiento de ARCore
    public void MostrarContenido(bool estaVisible)
    {
        visible = estaVisible;
        Aplicar();
    }

    public void IniciarJugada()
    {
        if (jugada == null || Datos == null) return;
        modoJugada = true;
        Aplicar();
        jugada.Reproducir(Datos, this);
    }

    public void TerminarJugada()
    {
        modoJugada = false;
        Aplicar();
    }

    void Aplicar()
    {
        if (ficha != null) ficha.SetActive(visible && !modoJugada);
        if (jugada != null) jugada.gameObject.SetActive(visible && modoJugada);
    }
}
