using UnityEngine;

// Reconstruye una jugada en 3D sobre la estampa con una curva de Bézier cúbica.
//   Forma de Bernstein:  B(t) = (1−t)³P0 + 3(1−t)²t·P1 + 3(1−t)t²·P2 + t³P3
//   Evaluación del balón con el algoritmo de De Casteljau (interpolaciones lineales sucesivas),
//   que además se dibuja para mostrar cómo se construye el punto B(t).
public class ReproductorJugada : MonoBehaviour
{
    [SerializeField] Material materialBalon;
    [SerializeField] Material materialTrayectoria;
    [SerializeField] Material materialPorteria;
    [SerializeField] float duracion = 2.5f;
    [SerializeField] bool mostrarDeCasteljau = true;

    public float T { get; set; }        // parámetro de la curva, de 0 a 1
    public bool Pausado { get; set; }

    readonly Vector3[] P = new Vector3[4];
    readonly Transform[] marcadores = new Transform[4];
    Transform balon, porteria;
    TrailRenderer estela;
    LineRenderer curva, poligono, nivel1, nivel2;
    ParticleSystem impacto;
    FichaJugador ficha;
    bool construido, limpiarEstela;
    float espera;

    static readonly float[] JugadaPorDefecto =
        { -0.03f, 0.004f, -0.04f,  -0.06f, 0.06f, 0f,  0.05f, 0.06f, 0.04f,  0f, 0.015f, 0.085f };

    public void Reproducir(DatosJugador datos, FichaJugador duenio)
    {
        ficha = duenio;
        if (!construido) Construir();

        float[] j = datos.jugada != null && datos.jugada.Length >= 12 ? datos.jugada : JugadaPorDefecto;
        for (int i = 0; i < 4; i++)
            P[i] = new Vector3(j[i * 3], j[i * 3 + 1], j[i * 3 + 2]);

        // Curva muestreada con la forma de Bernstein
        const int muestras = 40;
        curva.positionCount = muestras;
        for (int k = 0; k < muestras; k++)
            curva.SetPosition(k, Bernstein(k / (muestras - 1f)));

        // Polígono de control
        poligono.positionCount = 4;
        for (int i = 0; i < 4; i++)
        {
            poligono.SetPosition(i, P[i]);
            marcadores[i].localPosition = P[i];
        }

        porteria.localPosition = new Vector3(0f, 0f, P[3].z);
        impacto.transform.localPosition = P[3];

        T = 0f;
        Pausado = false;
        espera = 0f;
        limpiarEstela = true;

        string descripcion = string.IsNullOrEmpty(datos.descripcionJugada) ? "Jugada" : datos.descripcionJugada;
        ControlJugadaUI.Mostrar(this, $"{datos.nombre}\n<size=70%>{descripcion} (recreación ilustrativa)</size>");
    }

    public void Detener()
    {
        ControlJugadaUI.Ocultar(this);
        if (ficha != null) ficha.TerminarJugada();
    }

    void Update()
    {
        if (!construido) return;

        if (!Pausado)
        {
            if (espera > 0f)
            {
                espera -= Time.deltaTime;
                if (espera <= 0f) { T = 0f; limpiarEstela = true; }
            }
            else
            {
                T += Time.deltaTime / duracion;
                if (T >= 1f)
                {
                    T = 1f;
                    impacto.Play();
                    espera = 1f;
                }
            }
        }

        Vector3 punto = DeCasteljau(T, out Vector3[] q, out Vector3[] r);
        balon.localPosition = punto;
        balon.Rotate(Vector3.right, 720f * Time.deltaTime, Space.Self);

        if (mostrarDeCasteljau)
        {
            for (int i = 0; i < 3; i++) nivel1.SetPosition(i, q[i]);
            for (int i = 0; i < 2; i++) nivel2.SetPosition(i, r[i]);
        }

        if (limpiarEstela)
        {
            estela.Clear();
            limpiarEstela = false;
        }
    }

    // ---------------- Matemáticas de la curva ----------------
    Vector3 Bernstein(float t)
    {
        float u = 1f - t;
        return u * u * u * P[0]
             + 3f * u * u * t * P[1]
             + 3f * u * t * t * P[2]
             + t * t * t * P[3];
    }

    Vector3 DeCasteljau(float t, out Vector3[] q, out Vector3[] r)
    {
        q = new Vector3[3];
        for (int i = 0; i < 3; i++) q[i] = Vector3.Lerp(P[i], P[i + 1], t);   // nivel 1
        r = new Vector3[2];
        for (int i = 0; i < 2; i++) r[i] = Vector3.Lerp(q[i], q[i + 1], t);   // nivel 2
        return Vector3.Lerp(r[0], r[1], t);                                    // punto de la curva
    }

    // ---------------- Construcción de los objetos (una sola vez) ----------------
    void Construir()
    {
        balon = Primitiva(PrimitiveType.Sphere, "Balon", Vector3.one * 0.008f, materialBalon);
        estela = balon.gameObject.AddComponent<TrailRenderer>();
        estela.time = 0.5f;
        estela.widthMultiplier = 0.006f;
        estela.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        estela.minVertexDistance = 0.001f;
        estela.material = materialTrayectoria;

        curva = Linea("Curva", 0.0012f);
        poligono = Linea("PoligonoControl", 0.0005f);
        nivel1 = Linea("DeCasteljauNivel1", 0.0005f);
        nivel2 = Linea("DeCasteljauNivel2", 0.0005f);
        nivel1.positionCount = 3;
        nivel2.positionCount = 2;
        nivel1.enabled = nivel2.enabled = mostrarDeCasteljau;

        for (int i = 0; i < 4; i++)
            marcadores[i] = Primitiva(PrimitiveType.Cube, "P" + i, Vector3.one * 0.003f, materialPorteria);

        // Mini portería: 2 postes y travesaño (6 cm x 3 cm)
        porteria = new GameObject("Porteria").transform;
        porteria.SetParent(transform, false);
        Primitiva(PrimitiveType.Cube, "PosteIzq", new Vector3(0.002f, 0.03f, 0.002f), materialPorteria, porteria).localPosition = new Vector3(-0.03f, 0.015f, 0f);
        Primitiva(PrimitiveType.Cube, "PosteDer", new Vector3(0.002f, 0.03f, 0.002f), materialPorteria, porteria).localPosition = new Vector3(0.03f, 0.015f, 0f);
        Primitiva(PrimitiveType.Cube, "Travesano", new Vector3(0.062f, 0.002f, 0.002f), materialPorteria, porteria).localPosition = new Vector3(0f, 0.03f, 0f);

        impacto = Particulas();
        construido = true;
    }

    Transform Primitiva(PrimitiveType tipo, string nombre, Vector3 escala, Material material, Transform padre = null)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Destroy(go.GetComponent<Collider>()); // que no intercepte el raycast de los botones
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        go.transform.SetParent(padre != null ? padre : transform, false);
        go.transform.localScale = escala;
        return go.transform;
    }

    LineRenderer Linea(string nombre, float ancho)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.widthMultiplier = ancho;
        lr.numCapVertices = 2;
        lr.material = materialTrayectoria;
        return lr;
    }

    ParticleSystem Particulas()
    {
        var go = new GameObject("Impacto");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = 0.6f;
        main.startSpeed = 0.12f;
        main.startSize = 0.003f;
        main.gravityModifier = 0.02f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var emision = ps.emission;
        emision.rateOverTime = 0f;
        emision.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.003f;

        var tamano = ps.sizeOverLifetime;   // se encogen hasta desaparecer
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        go.GetComponent<ParticleSystemRenderer>().material = materialTrayectoria;
        return ps;
    }
}
