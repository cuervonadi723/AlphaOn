using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Camara del fondo del menu principal: pasa por varias tomas lentas
// (cabaña, antena, camioneta...) y cambia de una a otra con un fundido a negro.
// Cada toma es un objeto con TomaCamara y dos hijos, Inicio y Fin.
public class CamaraTomas : MonoBehaviour
{
    public TomaCamara[] tomas;

    [Tooltip("Duracion de cada fundido (a negro y desde negro)")]
    public float duracionFundido = 1.4f;

    [Header("Balanceo (como camara en mano)")]
    public float balanceoGrados = 0.35f;
    public float velocidadBalanceo = 0.1f;

    private Image fundido;

    IEnumerator Start()
    {
        if (tomas == null || tomas.Length == 0)
            yield break;

        CrearFundido();
        PonerFundido(1f);

        int indice = 0;

        while (true)
        {
            TomaCamara toma = tomas[indice];
            indice = (indice + 1) % tomas.Length;

            if (toma == null || toma.inicio == null || toma.fin == null)
            {
                yield return null;
                continue;
            }

            float total = Mathf.Max(0.5f, toma.duracion) + duracionFundido * 2f;
            float t = 0f;

            while (t < total)
            {
                t += Time.unscaledDeltaTime;

                // Movimiento suave de Inicio a Fin (arranca y frena despacio)
                float x = Mathf.Clamp01(t / total);
                float suave = x * x * (3f - 2f * x);

                Vector3 posicion = Vector3.Lerp(toma.inicio.position, toma.fin.position, suave);
                Quaternion rotacion = Quaternion.Slerp(toma.inicio.rotation, toma.fin.rotation, suave);

                float tiempo = Time.unscaledTime * velocidadBalanceo;
                float bx = (Mathf.PerlinNoise(tiempo, 0.3f) - 0.5f) * 2f * balanceoGrados;
                float by = (Mathf.PerlinNoise(0.7f, tiempo) - 0.5f) * 2f * balanceoGrados;

                transform.SetPositionAndRotation(posicion, rotacion * Quaternion.Euler(bx, by, 0f));

                // Fundido desde negro al empezar y a negro al terminar
                float entrada = 1f - Mathf.Clamp01(t / duracionFundido);
                float salida = Mathf.Clamp01((t - (total - duracionFundido)) / duracionFundido);
                PonerFundido(Mathf.Max(entrada, salida));

                yield return null;
            }

            PonerFundido(1f);
        }
    }

    // Imagen negra en un Canvas propio, DEBAJO de la UI del menu (sortingOrder negativo):
    // oscurece solo el bosque, no los botones
    void CrearFundido()
    {
        GameObject objeto = new GameObject("FundidoTomas");
        objeto.transform.SetParent(transform, false);

        Canvas canvas = objeto.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100;

        GameObject panel = new GameObject("Negro");
        panel.transform.SetParent(objeto.transform, false);

        fundido = panel.AddComponent<Image>();
        fundido.color = Color.black;
        fundido.raycastTarget = false;

        RectTransform rect = fundido.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void PonerFundido(float alpha)
    {
        if (fundido == null)
            return;

        Color c = fundido.color;
        c.a = alpha;
        fundido.color = c;
    }
}
