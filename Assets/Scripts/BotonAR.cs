using UnityEngine;

// Botón 3D flotante junto a la ficha. Lo activa SelectorBotones mediante raycasting.
public class BotonAR : MonoBehaviour
{
    public enum Accion { Penales, Jugada }

    [SerializeField] Accion accion;
    [SerializeField] float duracionPulso = 0.25f;

    FichaJugador ficha;
    Vector3 escalaBase;
    float tPulso = 1f;

    void Awake()
    {
        ficha = GetComponentInParent<FichaJugador>(true);
        escalaBase = transform.localScale;
    }

    public void Pulsar()
    {
        tPulso = 0f;
        if (ficha == null) return;

        if (accion == Accion.Penales) MinijuegoPenales.Abrir(ficha.Datos);
        else ficha.IniciarJugada();
    }

    void Update()
    {
        // Animación de pulsación: la escala baja y regresa siguiendo media onda senoidal
        if (tPulso >= 1f) return;
        tPulso = Mathf.Min(1f, tPulso + Time.deltaTime / duracionPulso);
        transform.localScale = escalaBase * (1f - 0.25f * Mathf.Sin(tPulso * Mathf.PI));
    }
}
