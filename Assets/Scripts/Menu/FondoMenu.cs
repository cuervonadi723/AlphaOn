using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Carga el bosque (escena MenuFondo) detras del menu principal y lo muestra
// con un fundido desde negro. La camara de esa escena (CamaraTomas) pasa por varias tomas lentas.
// Si la escena no esta en Build Settings, el fondo queda oscuro (no se rompe nada).
public class FondoMenu : MonoBehaviour
{
    public string escenaFondo = "MenuFondo";

    [Tooltip("Imagen negra detras del menu; se desvanece cuando el bosque esta listo")]
    public Image cortina;
    public float duracionFundido = 2.5f;

    [Header("Se apagan cuando carga el bosque")]
    [Tooltip("La camara propia del menu (el AudioListener queda prendido para la musica)")]
    public Camera camaraMenu;
    public Light luzMenu;

    IEnumerator Start()
    {
        PonerCortina(1f);

        if (!Application.CanStreamedLevelBeLoaded(escenaFondo))
        {
            Debug.LogWarning("FondoMenu: la escena '" + escenaFondo + "' no esta en Build Settings. " +
                             "Usá Entre Árboles > Generar escena de fondo del menú.");
            yield break;
        }

        AsyncOperation carga = SceneManager.LoadSceneAsync(escenaFondo, LoadSceneMode.Additive);
        while (!carga.isDone)
            yield return null;

        Scene escena = SceneManager.GetSceneByName(escenaFondo);
        if (!escena.IsValid())
            yield break;

        // La escena del bosque pasa a ser la activa: usa su cielo, su niebla y su luz ambiente
        SceneManager.SetActiveScene(escena);

        bool hayCamara = false;

        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            // La iluminacion del juego se fuerza por script: la vuelvo a aplicar
            // ahora que esta escena es la activa
            foreach (ForzarLightingEscena luz in raiz.GetComponentsInChildren<ForzarLightingEscena>(true))
                luz.Aplicar();

            if (raiz.GetComponentInChildren<CamaraTomas>(true) != null)
                hayCamara = true;
        }

        if (hayCamara)
        {
            if (camaraMenu != null)
                camaraMenu.enabled = false;

            if (luzMenu != null)
                luzMenu.enabled = false;
        }

        // Un frame para que la camara se ubique en el primer punto antes de mostrar
        yield return null;

        float t = 0f;
        while (t < duracionFundido)
        {
            t += Time.unscaledDeltaTime;
            float x = Mathf.Clamp01(t / duracionFundido);
            PonerCortina(1f - x * x * (3f - 2f * x));
            yield return null;
        }

        PonerCortina(0f);
    }

    void PonerCortina(float alpha)
    {
        if (cortina == null)
            return;

        Color c = cortina.color;
        c.a = alpha;
        cortina.color = c;
        cortina.raycastTarget = false;
    }
}
