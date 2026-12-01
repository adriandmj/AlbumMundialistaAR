using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Utilidades para construir la interfaz 2D por código y generar texturas procedurales.
public static class UIFabrica
{
    static readonly Vector2 Centro = new Vector2(0.5f, 0.5f);

    public static Canvas CrearCanvas(string nombre, Transform padre, int orden)
    {
        var go = new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(padre, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orden;

        var escalador = go.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1080, 1920);
        escalador.matchWidthOrHeight = 0f; // el ancho siempre mide 1080 unidades

        return canvas;
    }

    public static RectTransform Crear(string nombre, Transform padre, Vector2 posicion, Vector2 tamano, Vector2? ancla = null)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla ?? Centro;
        rt.pivot = Centro;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;
        return rt;
    }

    public static RectTransform PantallaCompleta(string nombre, Transform padre)
    {
        var rt = Crear(nombre, padre, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Imagen(string nombre, Transform padre, Vector2 posicion, Vector2 tamano, Color color,
                               Sprite sprite = null, Vector2? ancla = null)
    {
        var img = Crear(nombre, padre, posicion, tamano, ancla).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Texto(string nombre, Transform padre, Vector2 posicion, Vector2 tamano, string texto,
                                        float tamFuente, Color color, Vector2? ancla = null)
    {
        var t = Crear(nombre, padre, posicion, tamano, ancla).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = texto;
        t.fontSize = tamFuente;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    public static Button Boton(string nombre, Transform padre, Vector2 posicion, Vector2 tamano, string texto,
                               Color fondo, UnityAction accion, Vector2? ancla = null)
    {
        var img = Imagen(nombre, padre, posicion, tamano, fondo, null, ancla);
        img.raycastTarget = true;
        var boton = img.gameObject.AddComponent<Button>();
        boton.targetGraphic = img;
        boton.onClick.AddListener(accion);
        Texto("Texto", img.transform, Vector2.zero, tamano, texto, 46, Color.white).fontStyle = FontStyles.Bold;
        return boton;
    }

    // ---------- Texturas procedurales ----------

    // Círculo con borde suavizado (antialiasing de ~1 píxel)
    public static Sprite SpriteCirculo(int res, Color relleno)
    {
        var tex = NuevaTextura(res, res, TextureWrapMode.Clamp);
        float r = res / 2f;
        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
            Color c = relleno;
            c.a *= Mathf.Clamp01(r - d);
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), Centro, 100f);
    }

    // Balón: círculo blanco con contorno y manchas oscuras
    public static Sprite SpriteBalon(int res)
    {
        var tex = NuevaTextura(res, res, TextureWrapMode.Clamp);
        float r = res / 2f;
        var centro = new Vector2(r, r);
        var oscuro = new Color(0.12f, 0.12f, 0.15f);

        var manchas = new Vector2[6];
        manchas[0] = centro;
        for (int k = 1; k < 6; k++)
        {
            float a = (k - 1) * 72f * Mathf.Deg2Rad + Mathf.PI / 2f;
            manchas[k] = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.68f;
        }

        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float d = Vector2.Distance(p, centro);
            Color c = d > r - res * 0.04f ? oscuro : Color.white;
            foreach (var m in manchas)
                if (Vector2.Distance(p, m) < r * 0.2f) c = oscuro;
            c.a = Mathf.Clamp01(r - d);
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), Centro, 100f);
    }

    // Césped con franjas horizontales
    public static Sprite SpriteCesped()
    {
        const int alto = 512;
        var tex = NuevaTextura(4, alto, TextureWrapMode.Clamp);
        tex.filterMode = FilterMode.Point;
        var claro = new Color(0.24f, 0.62f, 0.26f);
        var oscuro = new Color(0.19f, 0.53f, 0.22f);
        for (int y = 0; y < alto; y++)
        {
            Color c = (y / 48) % 2 == 0 ? claro : oscuro;
            c *= Mathf.Lerp(1f, 0.8f, y / (float)alto); // un poco más oscuro al fondo
            c.a = 1f;
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, alto), Centro, 100f);
    }

    // Red de la portería: rejilla que se repite (wrap Repeat)
    public static Texture2D TexturaRed()
    {
        const int res = 32;
        var tex = NuevaTextura(res, res, TextureWrapMode.Repeat);
        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
            tex.SetPixel(x, y, (x < 2 || y < 2) ? Color.white : Color.clear);
        tex.Apply();
        return tex;
    }

    static Texture2D NuevaTextura(int ancho, int alto, TextureWrapMode modo)
    {
        return new Texture2D(ancho, alto, TextureFormat.RGBA32, false)
        {
            wrapMode = modo,
            filterMode = FilterMode.Bilinear
        };
    }
}
