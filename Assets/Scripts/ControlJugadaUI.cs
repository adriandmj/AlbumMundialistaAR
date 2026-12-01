using TMPro;
using UnityEngine;

// Panel inferior para controlar la reproducción de la jugada:
// barra de tiempo (arrastrable) para mover el parámetro t de la curva, Pausa y Volver.
public class ControlJugadaUI : MonoBehaviour
{
    static ControlJugadaUI instancia;
    public static bool Activo => instancia != null && instancia.raiz != null && instancia.raiz.gameObject.activeSelf;

    const float AnchoBarra = 860f;

    RectTransform raiz, barra, relleno, manija;
    TextMeshProUGUI titulo, textoT, textoPausa;
    ReproductorJugada actual;

    public static void Mostrar(ReproductorJugada reproductor, string textoTitulo)
    {
        if (instancia == null) { Debug.LogError("[Jugada] Falta el componente ControlJugadaUI en la escena"); return; }
        if (instancia.actual != null && instancia.actual != reproductor) instancia.actual.Detener();
        instancia.actual = reproductor;
        instancia.titulo.text = textoTitulo;
        instancia.raiz.gameObject.SetActive(true);
    }

    public static void Ocultar(ReproductorJugada reproductor)
    {
        if (instancia == null || instancia.actual != reproductor) return;
        instancia.actual = null;
        instancia.raiz.gameObject.SetActive(false);
    }

    void Awake()
    {
        instancia = this;

        var canvas = UIFabrica.CrearCanvas("CanvasJugada", transform, 50);
        var abajo = new Vector2(0.5f, 0f);

        raiz = UIFabrica.Imagen("Panel", canvas.transform, new Vector2(0f, 230f), new Vector2(1080f, 460f),
                                new Color(0f, 0f, 0f, 0.6f), null, abajo).rectTransform;

        titulo = UIFabrica.Texto("Titulo", raiz, new Vector2(0f, 150f), new Vector2(1000f, 130f), "", 50, new Color(1f, 0.85f, 0.35f));
        titulo.fontStyle = FontStyles.Bold;
        textoT = UIFabrica.Texto("Parametro", raiz, new Vector2(0f, 55f), new Vector2(1000f, 60f), "", 40, Color.white);

        barra = UIFabrica.Imagen("Barra", raiz, new Vector2(0f, -10f), new Vector2(AnchoBarra, 22f), new Color(1f, 1f, 1f, 0.3f)).rectTransform;
        relleno = UIFabrica.Imagen("Relleno", barra, Vector2.zero, new Vector2(0f, 22f), new Color(1f, 0.8f, 0.25f)).rectTransform;
        relleno.anchorMin = relleno.anchorMax = new Vector2(0f, 0.5f);
        relleno.pivot = new Vector2(0f, 0.5f);
        relleno.anchoredPosition = Vector2.zero;
        manija = UIFabrica.Imagen("Manija", barra, Vector2.zero, new Vector2(54f, 54f), Color.white, UIFabrica.SpriteCirculo(64, Color.white)).rectTransform;

        var oro = new Color(0.75f, 0.55f, 0.1f);
        var pausa = UIFabrica.Boton("Pausa", raiz, new Vector2(-220f, -130f), new Vector2(380f, 110f), "Pausa", oro,
                                    () => { if (actual != null) actual.Pausado = !actual.Pausado; });
        textoPausa = pausa.GetComponentInChildren<TextMeshProUGUI>();
        UIFabrica.Boton("Volver", raiz, new Vector2(220f, -130f), new Vector2(380f, 110f), "Volver", new Color(0.3f, 0.3f, 0.3f),
                        () => { if (actual != null) actual.Detener(); });

        raiz.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!Activo || actual == null) return;

        // Arrastrar sobre la barra controla t manualmente
        if (EntradaTactil.Sostenido(out Vector2 p) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(barra, p, null, out Vector2 local) &&
            Mathf.Abs(local.y) < 60f && Mathf.Abs(local.x) < AnchoBarra / 2f + 30f)
        {
            actual.Pausado = true;
            actual.T = Mathf.Clamp01(local.x / AnchoBarra + 0.5f);
        }

        float t = actual.T;
        relleno.sizeDelta = new Vector2(AnchoBarra * t, relleno.sizeDelta.y);
        manija.anchoredPosition = new Vector2(-AnchoBarra / 2f + AnchoBarra * t, 0f);
        textoT.text = $"B(t)    t = {t:0.00}";
        textoPausa.text = actual.Pausado ? "Reproducir" : "Pausa";
    }
}
