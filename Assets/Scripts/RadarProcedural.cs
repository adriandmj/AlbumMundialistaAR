using TMPro;
using UnityEngine;

// Genera por código una gráfica radar extruida (malla 3D) a partir de las estadísticas.
// El radar vive en el plano XY local y se extruye hacia -Z (hacia quien mira la ficha).
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RadarProcedural : MonoBehaviour
{
    [SerializeField] float radio = 0.016f;    // metros que corresponden a un valor de 100
    [SerializeField] float grosor = 0.003f;   // profundidad de la extrusión
    [SerializeField] bool mostrarEtiquetas = true;

    public void Construir(int[] valores, string[] etiquetas)
    {
        int n = valores.Length;
        if (n < 3) return;

        // 1. Puntos del contorno: un vértice por estadística.
        //    Ángulo: empieza arriba (90°) y avanza en sentido horario.
        var contorno = new Vector3[n];
        var direcciones = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float angulo = Mathf.PI / 2f - i * 2f * Mathf.PI / n;
            direcciones[i] = new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0f);
            float r = radio * Mathf.Clamp01(valores[i] / 100f);
            contorno[i] = direcciones[i] * r;
        }

        // 2. Vértices: cara frontal (z = -grosor), cara trasera (z = 0) y paredes laterales.
        //    Las paredes usan vértices propios para que cada una tenga su normal (sombreado plano).
        int totalVertices = 2 * (n + 1) + 4 * n;
        var vertices = new Vector3[totalVertices];
        var uvs = new Vector2[totalVertices];
        var triangulos = new int[(n * 2 + n * 2) * 3];

        Vector3 frente = new Vector3(0f, 0f, -grosor);
        int inicioFrente = 0;          // centro frontal + n puntos
        int inicioAtras = n + 1;       // centro trasero + n puntos
        int inicioLados = 2 * (n + 1); // 4 vértices por pared

        vertices[inicioFrente] = frente;
        vertices[inicioAtras] = Vector3.zero;
        for (int i = 0; i < n; i++)
        {
            vertices[inicioFrente + 1 + i] = contorno[i] + frente;
            vertices[inicioAtras + 1 + i] = contorno[i];
        }

        int t = 0;
        for (int i = 0; i < n; i++)
        {
            int sig = (i + 1) % n;

            // Cara frontal (orden horario visto desde -Z → mira hacia la cámara)
            triangulos[t++] = inicioFrente;
            triangulos[t++] = inicioFrente + 1 + i;
            triangulos[t++] = inicioFrente + 1 + sig;

            // Cara trasera (orden invertido)
            triangulos[t++] = inicioAtras;
            triangulos[t++] = inicioAtras + 1 + sig;
            triangulos[t++] = inicioAtras + 1 + i;

            // Pared lateral entre el punto i y el siguiente
            int b = inicioLados + i * 4;
            vertices[b + 0] = contorno[i] + frente;   // a: frente i
            vertices[b + 1] = contorno[sig] + frente; // b: frente sig
            vertices[b + 2] = contorno[sig];          // c: atrás sig
            vertices[b + 3] = contorno[i];            // d: atrás i

            triangulos[t++] = b + 0; triangulos[t++] = b + 3; triangulos[t++] = b + 2;
            triangulos[t++] = b + 0; triangulos[t++] = b + 2; triangulos[t++] = b + 1;
        }

        // 3. Coordenadas UV (proyección plana) para que el shader dibuje las líneas de escaneo.
        for (int i = 0; i < totalVertices; i++)
            uvs[i] = new Vector2(vertices[i].x / (2f * radio) + 0.5f, vertices[i].y / (2f * radio) + 0.5f);

        var malla = new Mesh { name = "RadarProcedural" };
        malla.vertices = vertices;
        malla.uv = uvs;
        malla.triangles = triangulos;
        malla.RecalculateNormals();
        malla.RecalculateTangents();
        malla.RecalculateBounds();
        GetComponent<MeshFilter>().mesh = malla;

        if (mostrarEtiquetas) CrearEtiquetas(valores, etiquetas, direcciones);
    }

    void CrearEtiquetas(int[] valores, string[] etiquetas, Vector3[] direcciones)
    {
        var anterior = transform.Find("Etiquetas");
        if (anterior != null) Destroy(anterior.gameObject);

        var contenedor = new GameObject("Etiquetas").transform;
        contenedor.SetParent(transform, false);

        for (int i = 0; i < valores.Length; i++)
        {
            var go = new GameObject(etiquetas[i]);
            go.transform.SetParent(contenedor, false);
            go.transform.localPosition = direcciones[i] * radio * 1.3f + new Vector3(0f, 0f, -grosor);
            go.transform.localScale = Vector3.one * 0.001f; // 1 unidad del texto = 1 mm

            var texto = go.AddComponent<TextMeshPro>();
            texto.text = $"{etiquetas[i]}\n<b>{valores[i]}</b>";
            texto.alignment = TextAlignmentOptions.Center;
            texto.rectTransform.sizeDelta = new Vector2(12f, 7f);
            texto.enableAutoSizing = true;
            texto.fontSizeMin = 4f;
            texto.fontSizeMax = 40f;
            texto.color = new Color(0.55f, 0.4f, 0.08f);
        }
    }
}
