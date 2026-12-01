using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class DetectorEstampas : MonoBehaviour
{
    [SerializeField] ARTrackedImageManager trackedImageManager;

    void OnEnable()  => trackedImageManager.trackablesChanged.AddListener(AlCambiar);
    void OnDisable() => trackedImageManager.trackablesChanged.RemoveListener(AlCambiar);

    void AlCambiar(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var imagen in args.added)
        {
            string codigo = imagen.referenceImage.name;
            Debug.Log($"[Estampa] Detectada: {codigo}");

            var ficha = imagen.GetComponent<FichaJugador>();
            if (ficha != null) ficha.Configurar(codigo);

            ActualizarVisibilidad(imagen);
        }

        foreach (var imagen in args.updated)
            ActualizarVisibilidad(imagen);
    }

    void ActualizarVisibilidad(ARTrackedImage imagen)
    {
        // Solo se muestra cuando ARCore está viendo la estampa en este momento
        bool visible = imagen.trackingState == TrackingState.Tracking;

        var ficha = imagen.GetComponent<FichaJugador>();
        if (ficha != null)
        {
            ficha.MostrarContenido(visible);
            return;
        }

        foreach (Transform hijo in imagen.transform)
            if (hijo.gameObject.activeSelf != visible)
                hijo.gameObject.SetActive(visible);
    }
}
