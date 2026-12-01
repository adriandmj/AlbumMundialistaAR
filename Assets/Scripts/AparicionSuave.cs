using UnityEngine;

// Interpola la escala de 0 a su valor original cada vez que el objeto se activa
// (transformación de escala con curva smoothstep: 3t² - 2t³).
public class AparicionSuave : MonoBehaviour
{
    [SerializeField] float duracion = 0.4f;

    Vector3 escalaFinal;
    float t;

    void Awake() => escalaFinal = transform.localScale;

    void OnEnable()
    {
        t = 0f;
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.deltaTime / duracion);
        float s = t * t * (3f - 2f * t);
        transform.localScale = escalaFinal * s;
    }
}
