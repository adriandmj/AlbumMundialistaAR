using UnityEngine;

// Raycasting: al tocar la pantalla se lanza un rayo desde la cámara a través del punto tocado.
// Si el rayo intersecta un botón 3D (su collider), se ejecuta la acción del botón.
public class SelectorBotones : MonoBehaviour
{
    [SerializeField] Camera camaraAR;
    [SerializeField] float distanciaMaxima = 5f;

    void Awake()
    {
        if (camaraAR == null) camaraAR = Camera.main;
    }

    void Update()
    {
        // Mientras hay una interfaz abierta, los toques son para ella
        if (MinijuegoPenales.Activo || ControlJugadaUI.Activo) return;
        if (!EntradaTactil.Presionado(out Vector2 puntoPantalla)) return;

        // Rayo: origen en la cámara, dirección hacia el punto tocado (des-proyección del punto 2D)
        Ray rayo = camaraAR.ScreenPointToRay(puntoPantalla);

        if (Physics.Raycast(rayo, out RaycastHit impacto, distanciaMaxima))
        {
            var boton = impacto.collider.GetComponentInParent<BotonAR>();
            if (boton != null)
            {
                Debug.Log($"[Estampa] Raycast impactó: {boton.name} a {impacto.distance:0.000} m");
                boton.Pulsar();
            }
        }
    }
}
