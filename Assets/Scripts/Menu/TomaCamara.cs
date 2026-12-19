using UnityEngine;

// Una toma del fondo del menu: la camara va lento de "Inicio" a "Fin"
// (posicion y rotacion de esos dos objetos hijos). Se ajusta a mano en la
// escena MenuFondo moviendo y rotando Inicio y Fin.
// Tip: seleccioná Inicio o Fin y usá GameObject > Align View to Selected para ver
// lo que ve la camara; o al reves, ubicá la vista y usá Align With View.
public class TomaCamara : MonoBehaviour
{
    public Transform inicio;
    public Transform fin;

    [Tooltip("Segundos que dura la toma (sin contar los fundidos)")]
    public float duracion = 10f;

    void OnDrawGizmos()
    {
        if (inicio == null || fin == null)
            return;

        Gizmos.color = new Color(1f, 0.85f, 0.2f, 1f);
        Gizmos.DrawLine(inicio.position, fin.position);
        DibujarCamara(inicio, 1f);
        DibujarCamara(fin, 0.6f);
    }

    // Piramide simple que muestra hacia donde mira la camara
    static void DibujarCamara(Transform t, float alpha)
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, alpha);
        Gizmos.DrawWireSphere(t.position, 0.4f);

        float largo = 3f;
        Vector3 centro = t.position + t.forward * largo;
        Vector3 ancho = t.right * largo * 0.8f;
        Vector3 alto = t.up * largo * 0.45f;

        Vector3[] esquinas =
        {
            centro + ancho + alto, centro - ancho + alto,
            centro - ancho - alto, centro + ancho - alto
        };

        for (int i = 0; i < 4; i++)
        {
            Gizmos.DrawLine(t.position, esquinas[i]);
            Gizmos.DrawLine(esquinas[i], esquinas[(i + 1) % 4]);
        }
    }
}
