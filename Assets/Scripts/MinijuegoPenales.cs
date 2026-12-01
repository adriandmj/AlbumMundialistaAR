using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Minijuego 2D de penales que se superpone a la cámara (overlay).
// - El usuario desliza el dedo: la dirección, rapidez y curvatura del trazo definen el tiro.
// - Trayectoria parabólica calculada a mano:  h(t) = vy·t − ½·g·t²   x(t) = vx·t + ½·ax·t²
// - Al llegar a la línea de gol se evalúan colisiones AABB (portero, postes) y si fue gol.
public class MinijuegoPenales : MonoBehaviour
{
    static MinijuegoPenales instancia;
    public static bool Activo => instancia != null && instancia.raiz != null && instancia.raiz.gameObject.activeSelf;

    public static void Abrir(DatosJugador jugador)
    {
        if (instancia == null) { Debug.LogError("[Penales] Falta el componente MinijuegoPenales en la escena"); return; }
        instancia.AbrirInterno(jugador);
    }

    // --- Geometría en unidades del canvas (1080 de ancho). Coordenadas de la portería: (0,0) = centro de la línea de gol ---
    const float AnchoPorteria = 780f, AltoPorteria = 320f, GrosorPalo = 20f;
    const float AnchoPortero = 150f, AltoPortero = 230f, AmplitudPortero = 280f;
    const float TamBalon = 80f, EscalaBalonEnPorteria = 0.45f;
    const float Gravedad = 1800f;
    static readonly Vector2 BasePorteria = new Vector2(0f, 250f);
    static readonly Vector2 InicioBalon = new Vector2(0f, -700f);

    enum Estado { Esperando, Deslizando, EnVuelo, Resultado }

    Canvas canvas;
    RectTransform raiz, balon, sombra, portero;
    TextMeshProUGUI textoJugador, textoMarcador, textoResultado, textoAyuda;
    readonly List<RectTransform> puntosTrayectoria = new List<RectTransform>();

    Estado estado;
    readonly List<Vector2> muestras = new List<Vector2>();
    float inicioDeslizar;
    float T, t, vx, vy, ax;   // parámetros del tiro
    float porteroX, tResultado;
    int goles, tiros;

    void Awake()
    {
        instancia = this;
        Construir();
        raiz.gameObject.SetActive(false);
    }

    // ---------------- Construcción de la interfaz ----------------
    void Construir()
    {
        canvas = UIFabrica.CrearCanvas("CanvasPenales", transform, 100);
        raiz = UIFabrica.PantallaCompleta("Raiz", canvas.transform);

        var cesped = UIFabrica.PantallaCompleta("Cesped", raiz).gameObject.AddComponent<Image>();
        cesped.sprite = UIFabrica.SpriteCesped();
        cesped.raycastTarget = false;

        // Línea de gol
        UIFabrica.Imagen("LineaGol", raiz, BasePorteria + new Vector2(0f, -3f), new Vector2(1080f, 6f), new Color(1f, 1f, 1f, 0.8f));

        // Red (textura repetida)
        var red = UIFabrica.Crear("Red", raiz, BasePorteria + new Vector2(0f, AltoPorteria / 2f),
                                  new Vector2(AnchoPorteria, AltoPorteria)).gameObject.AddComponent<RawImage>();
        red.texture = UIFabrica.TexturaRed();
        red.uvRect = new Rect(0f, 0f, AnchoPorteria / 40f, AltoPorteria / 40f);
        red.color = new Color(1f, 1f, 1f, 0.45f);
        red.raycastTarget = false;

        // Postes y travesaño
        float xPalo = AnchoPorteria / 2f + GrosorPalo / 2f;
        UIFabrica.Imagen("PaloIzq", raiz, BasePorteria + new Vector2(-xPalo, (AltoPorteria + GrosorPalo) / 2f),
                         new Vector2(GrosorPalo, AltoPorteria + GrosorPalo), Color.white);
        UIFabrica.Imagen("PaloDer", raiz, BasePorteria + new Vector2(xPalo, (AltoPorteria + GrosorPalo) / 2f),
                         new Vector2(GrosorPalo, AltoPorteria + GrosorPalo), Color.white);
        UIFabrica.Imagen("Travesano", raiz, BasePorteria + new Vector2(0f, AltoPorteria + GrosorPalo / 2f),
                         new Vector2(AnchoPorteria + 2f * GrosorPalo, GrosorPalo), Color.white);

        // Portero (pivote en los pies)
        var cuerpo = UIFabrica.Imagen("Portero", raiz, BasePorteria, new Vector2(AnchoPortero, AltoPortero), new Color(0.95f, 0.72f, 0.1f));
        portero = cuerpo.rectTransform;
        portero.pivot = new Vector2(0.5f, 0f);
        var circulo = UIFabrica.SpriteCirculo(64, Color.white);
        UIFabrica.Imagen("Cabeza", portero, new Vector2(0f, AltoPortero / 2f + 30f), new Vector2(70f, 70f), new Color(0.55f, 0.38f, 0.25f), circulo);
        UIFabrica.Imagen("GuanteIzq", portero, new Vector2(-AnchoPortero / 2f - 15f, AltoPortero / 2f - 20f), new Vector2(45f, 45f), Color.white, circulo);
        UIFabrica.Imagen("GuanteDer", portero, new Vector2(AnchoPortero / 2f + 15f, AltoPortero / 2f - 20f), new Vector2(45f, 45f), Color.white, circulo);

        // Puntos para mostrar la parábola después de cada tiro
        for (int i = 0; i < 18; i++)
        {
            var punto = UIFabrica.Imagen("Trayectoria" + i, raiz, Vector2.zero, new Vector2(14f, 14f), new Color(1f, 0.85f, 0.3f, 0.9f), circulo).rectTransform;
            punto.gameObject.SetActive(false);
            puntosTrayectoria.Add(punto);
        }

        // Sombra y balón
        sombra = UIFabrica.Imagen("Sombra", raiz, InicioBalon, new Vector2(TamBalon, TamBalon * 0.35f), new Color(0f, 0f, 0f, 0.35f), circulo).rectTransform;
        balon = UIFabrica.Imagen("Balon", raiz, InicioBalon, new Vector2(TamBalon, TamBalon), Color.white, UIFabrica.SpriteBalon(128)).rectTransform;

        // Textos
        var arriba = new Vector2(0.5f, 1f);
        var abajo = new Vector2(0.5f, 0f);
        textoJugador = UIFabrica.Texto("Jugador", raiz, new Vector2(0f, -170f), new Vector2(1000f, 90f), "", 56, Color.white, arriba);
        textoJugador.fontStyle = FontStyles.Bold;
        textoMarcador = UIFabrica.Texto("Marcador", raiz, new Vector2(0f, -250f), new Vector2(1000f, 70f), "", 44, new Color(1f, 0.9f, 0.5f), arriba);
        textoAyuda = UIFabrica.Texto("Ayuda", raiz, new Vector2(0f, 220f), new Vector2(1000f, 140f),
            "Desliza el dedo hacia la portería.\nCurva el trazo para dar efecto.", 40, Color.white, abajo);
        textoResultado = UIFabrica.Texto("Resultado", raiz, new Vector2(0f, -150f), new Vector2(1000f, 200f), "", 120, Color.white);
        textoResultado.fontStyle = FontStyles.Bold;

        UIFabrica.Boton("Cerrar", raiz, new Vector2(-100f, -100f), new Vector2(130f, 130f), "X",
                        new Color(0f, 0f, 0f, 0.55f), Cerrar, new Vector2(1f, 1f));
    }

    void AbrirInterno(DatosJugador jugador)
    {
        textoJugador.text = jugador != null ? $"{jugador.nombre}  -  {jugador.posicion}" : "Penales";
        goles = tiros = 0;
        Reiniciar();
        raiz.gameObject.SetActive(true);
    }

    void Cerrar() => raiz.gameObject.SetActive(false);

    void Reiniciar()
    {
        estado = Estado.Esperando;
        t = 0f;
        balon.anchoredPosition = InicioBalon + new Vector2(0f, TamBalon / 2f);
        balon.localScale = Vector3.one;
        balon.localRotation = Quaternion.identity;
        sombra.anchoredPosition = InicioBalon;
        sombra.localScale = Vector3.one;
        textoResultado.text = "";
        textoAyuda.gameObject.SetActive(true);
        foreach (var p in puntosTrayectoria) p.gameObject.SetActive(false);
        textoMarcador.text = $"Goles {goles}   |   Tiros {tiros}";
    }

    // ---------------- Bucle principal ----------------
    void Update()
    {
        if (!Activo) return;

        // Portero: oscilación senoidal de lado a lado
        if (estado != Estado.Resultado)
            porteroX = AmplitudPortero * Mathf.Sin(Time.time * 1.7f);
        portero.anchoredPosition = BasePorteria + new Vector2(porteroX, 0f);

        switch (estado)
        {
            case Estado.Esperando:
                // Ignora toques en la parte superior (ahí está el botón de cerrar)
                if (EntradaTactil.Presionado(out Vector2 p) && p.y < Screen.height * 0.85f)
                {
                    muestras.Clear();
                    muestras.Add(ACanvas(p));
                    inicioDeslizar = Time.time;
                    estado = Estado.Deslizando;
                }
                break;

            case Estado.Deslizando:
                if (EntradaTactil.Sostenido(out Vector2 q))
                    muestras.Add(ACanvas(q));
                else
                {
                    if (EntradaTactil.Soltado(out Vector2 r)) muestras.Add(ACanvas(r));
                    Disparar();
                }
                break;

            case Estado.EnVuelo:
                t += Time.deltaTime;
                if (t >= T) Evaluar();
                else ColocarBalon(t);
                break;

            case Estado.Resultado:
                float k = Mathf.Clamp01((Time.time - tResultado) * 5f);
                textoResultado.transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, k);
                if (Time.time - tResultado > 1.8f) Reiniciar();
                break;
        }
    }

    Vector2 ACanvas(Vector2 pantalla) => pantalla / canvas.scaleFactor;

    // ---------------- Física del tiro ----------------
    void Disparar()
    {
        if (muestras.Count < 2) { estado = Estado.Esperando; return; }

        Vector2 inicio = muestras[0];
        Vector2 fin = muestras[muestras.Count - 1];
        Vector2 d = fin - inicio;
        if (d.y < 80f) { estado = Estado.Esperando; return; } // hay que deslizar hacia arriba

        float duracion = Mathf.Max(Time.time - inicioDeslizar, 0.03f);
        float rapidez = Mathf.Clamp(d.magnitude / duracion, 800f, 6000f);
        Vector2 dir = d.normalized;

        // Tiempo de vuelo hasta la línea de gol: más rápido = llega antes
        T = Mathf.Clamp(1350f / rapidez, 0.35f, 1.1f);

        // Velocidades iniciales: dirección horizontal del trazo y elevación proporcional a la fuerza
        vx = dir.x * rapidez * 0.75f;
        vy = rapidez * 0.30f;

        // Efecto: cuánto se "abomba" el trazo respecto a la línea recta inicio→fin.
        // Se reparte en velocidad y aceleración lateral para que el balón describa esa curva
        // y termine en la dirección apuntada: desviación(t) = k·b·t·(1 − t/T)
        Vector2 medio = muestras[muestras.Count / 2];
        float b = medio.x - (inicio.x + fin.x) * 0.5f;
        vx += 6f * b / T;
        ax = -12f * b / (T * T);

        t = 0f;
        tiros++;
        textoAyuda.gameObject.SetActive(false);
        estado = Estado.EnVuelo;
    }

    // Desplazamiento en el plano de la portería: x lateral y h altura (parábola)
    Vector2 Desplazamiento(float tt)
    {
        float x = vx * tt + 0.5f * ax * tt * tt;
        float h = vy * tt - 0.5f * Gravedad * tt * tt;
        return new Vector2(x, Mathf.Max(h, 0f)); // si toca el suelo, va rodando
    }

    Vector2 PosicionEnPantalla(float tt, out float escala)
    {
        float u = Mathf.Clamp01(tt / T);                                // avance hacia la portería (profundidad)
        escala = Mathf.Lerp(1f, EscalaBalonEnPorteria, u);              // perspectiva: más lejos = más pequeño
        Vector2 suelo = Vector2.Lerp(InicioBalon, BasePorteria, u);
        Vector2 off = Desplazamiento(tt);
        return suelo + off + new Vector2(0f, TamBalon / 2f * escala);
    }

    void ColocarBalon(float tt)
    {
        balon.anchoredPosition = PosicionEnPantalla(tt, out float escala);
        balon.localScale = Vector3.one * escala;
        balon.localRotation = Quaternion.Euler(0f, 0f, -tt * 720f);

        float u = Mathf.Clamp01(tt / T);
        Vector2 off = Desplazamiento(tt);
        sombra.anchoredPosition = Vector2.Lerp(InicioBalon, BasePorteria, u) + new Vector2(off.x, 0f);
        sombra.localScale = Vector3.one * escala * Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(off.y / 400f));
    }

    // ---------------- Colisiones AABB y resultado ----------------
    static bool ColisionAABB(Rect a, Rect b) =>
        a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;

    void Evaluar()
    {
        ColocarBalon(T);

        Vector2 off = Desplazamiento(T);
        float radio = TamBalon / 2f * EscalaBalonEnPorteria;
        Vector2 centro = new Vector2(off.x, off.y + radio);
        var cajaBalon = new Rect(centro.x - radio, centro.y - radio, 2f * radio, 2f * radio);

        float mitad = AnchoPorteria / 2f;
        var cajaPortero = new Rect(porteroX - AnchoPortero / 2f, 0f, AnchoPortero, AltoPortero);
        var paloIzq = new Rect(-mitad - GrosorPalo, 0f, GrosorPalo, AltoPorteria + GrosorPalo);
        var paloDer = new Rect(mitad, 0f, GrosorPalo, AltoPorteria + GrosorPalo);
        var travesano = new Rect(-mitad - GrosorPalo, AltoPorteria, AnchoPorteria + 2f * GrosorPalo, GrosorPalo);
        var interior = new Rect(-mitad, 0f, AnchoPorteria, AltoPorteria);

        if (ColisionAABB(cajaBalon, cajaPortero))
            MostrarResultado("¡ATAJADA!", new Color(1f, 0.6f, 0.2f));
        else if (ColisionAABB(cajaBalon, paloIzq) || ColisionAABB(cajaBalon, paloDer) || ColisionAABB(cajaBalon, travesano))
            MostrarResultado("¡AL POSTE!", Color.white);
        else if (interior.Contains(centro))
        {
            goles++;
            MostrarResultado("¡GOOOL!", new Color(1f, 0.85f, 0.2f));
        }
        else
            MostrarResultado("¡FUERA!", new Color(1f, 0.4f, 0.4f));

        // Dibuja la parábola recorrida
        for (int i = 0; i < puntosTrayectoria.Count; i++)
        {
            float tt = T * i / (puntosTrayectoria.Count - 1);
            puntosTrayectoria[i].anchoredPosition = PosicionEnPantalla(tt, out float esc);
            puntosTrayectoria[i].localScale = Vector3.one * esc;
            puntosTrayectoria[i].gameObject.SetActive(true);
        }
    }

    void MostrarResultado(string texto, Color color)
    {
        textoResultado.text = texto;
        textoResultado.color = color;
        textoMarcador.text = $"Goles {goles}   |   Tiros {tiros}";
        tResultado = Time.time;
        estado = Estado.Resultado;
        Debug.Log($"[Penales] {texto}  (goles {goles}/{tiros})");
    }
}
