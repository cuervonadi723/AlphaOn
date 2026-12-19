using UnityEngine;

// Prende el outline del objeto al que apunta el jugador.
// Ya no tira su propio rayo: usa el objetivo que decide PlayerInput.Detectar,
// asi el outline y el texto ("TOMAR", "TALAR"...) siempre van juntos.
public class OutlineRaycast : MonoBehaviour
{
    private Outline outlineActual;

    // LateUpdate: corre despues de que PlayerInput eligio el objetivo en este frame
    void LateUpdate()
    {
        Outline nuevoOutline = PlayerInput.OutlineObjetivo;

        if (nuevoOutline == outlineActual)
            return;

        ApagarOutline();

        outlineActual = nuevoOutline;

        if (outlineActual != null)
            outlineActual.enabled = true;
    }

    void OnDisable()
    {
        ApagarOutline();
    }

    void ApagarOutline()
    {
        if (outlineActual != null)
            outlineActual.enabled = false;

        outlineActual = null;
    }
}
