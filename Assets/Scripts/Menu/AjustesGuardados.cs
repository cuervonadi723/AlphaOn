using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Guarda en un solo lugar las claves y valores por defecto de las opciones
// (volumen y brillo), y las aplica automaticamente en las escenas de juego.
// No hace falta agregar este script a ningun objeto: se engancha solo al arrancar.
public static class AjustesGuardados
{
    // Claves nuevas: los valores que se guardaron con la version anterior
    // (que usaban otra escala) se ignoran y todos arrancan con los defaults.
    public const string KEY_MUSICA = "opciones_volumenMusica";
    public const string KEY_EFECTOS = "opciones_volumenEfectos";
    public const string KEY_BRILLO = "opciones_brillo";
    public const string KEY_CALIDAD = "opciones_calidad";

    // Por defecto todo al maximo = el juego se escucha y se ve como fue ajustado
    public const float DEFAULT_MUSICA = 1f;
    public const float DEFAULT_EFECTOS = 1f;
    public const float DEFAULT_BRILLO = 1f;

    // Que tan oscuro queda con el brillo en 0
    public const float OSCURIDAD_MAXIMA = 0.55f;

    public static float VolumenMusica
    {
        get { return PlayerPrefs.GetFloat(KEY_MUSICA, DEFAULT_MUSICA); }
    }

    public static float VolumenEfectos
    {
        get { return PlayerPrefs.GetFloat(KEY_EFECTOS, DEFAULT_EFECTOS); }
    }

    public static float Brillo
    {
        get { return PlayerPrefs.GetFloat(KEY_BRILLO, DEFAULT_BRILLO); }
    }

    // Alpha del panel negro que oscurece la pantalla segun el brillo (0 = no oscurece)
    public static float OscuridadSegunBrillo(float brillo)
    {
        return Mathf.Lerp(OSCURIDAD_MAXIMA, 0f, brillo);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Inicializar()
    {
        // Primero me desuscribo: con "Enter Play Mode Options" (sin recargar el dominio)
        // este metodo corre en cada Play y se suscribia de nuevo (paneles de brillo duplicados)
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;

        // Calidad grafica elegida en el menu (si nunca se eligio, queda la del proyecto)
        if (PlayerPrefs.HasKey(KEY_CALIDAD))
            AplicarCalidad(PlayerPrefs.GetInt(KEY_CALIDAD));
    }

    public static void GuardarCalidad(int nivel)
    {
        nivel = AplicarCalidad(nivel);
        PlayerPrefs.SetInt(KEY_CALIDAD, nivel);
        PlayerPrefs.Save();
    }

    static int AplicarCalidad(int nivel)
    {
        nivel = Mathf.Clamp(nivel, 0, QualitySettings.names.Length - 1);

        if (QualitySettings.GetQualityLevel() != nivel)
            QualitySettings.SetQualityLevel(nivel, true);

        return nivel;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        // El bosque de fondo del menu se carga encima del menu (aditivo):
        // no le corresponde ni brillo ni volumen de juego
        if (modo == LoadSceneMode.Additive)
            return;

        // AudioListener.pause tambien es global: si se cambio de escena con el juego
        // en pausa (por ejemplo, "Salir al menu"), el audio de la escena nueva no
        // tiene que arrancar pausado
        if (modo == LoadSceneMode.Single)
            AudioListener.pause = false;

        // En el menu, AudioSettings y OpcionesBrillo ya manejan todo por su cuenta
        bool esMenu =
            Object.FindObjectOfType<AudioSettings>(true) != null ||
            Object.FindObjectOfType<OpcionesBrillo>(true) != null;

        if (esMenu)
        {
            // AudioListener.volume es global y sobrevive al cambio de escena:
            // lo vuelvo a 1 para no bajar el menu dos veces
            AudioListener.volume = 1f;
            return;
        }

        // En el juego no hay musica: el slider de efectos controla todo el sonido
        AudioListener.volume = VolumenEfectos;

        CrearPanelBrillo(OscuridadSegunBrillo(Brillo));
    }

    // ---------- Cambios en vivo (opciones del menu de pausa) ----------

    static Image panelBrillo;

    public static void GuardarVolumenEfectos(float valor)
    {
        valor = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(KEY_EFECTOS, valor);
        PlayerPrefs.Save();

        // En el juego el volumen de efectos controla todo el sonido
        AudioListener.volume = valor;
    }

    public static void GuardarBrillo(float valor)
    {
        valor = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(KEY_BRILLO, valor);
        PlayerPrefs.Save();

        float alpha = OscuridadSegunBrillo(valor);

        if (panelBrillo == null)
            CrearPanelBrillo(alpha);
        else
            panelBrillo.color = new Color(0f, 0f, 0f, alpha);
    }

    static void CrearPanelBrillo(float alpha)
    {
        // Con brillo al maximo no hace falta crearlo (se crea si despues se baja en la pausa)
        if (alpha <= 0f)
            return;

        GameObject objeto = new GameObject("AjusteBrillo (auto)");

        Canvas canvas = objeto.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000; // por encima de toda la UI, igual que en el menu

        GameObject panel = new GameObject("Oscuridad");
        panel.transform.SetParent(objeto.transform, false);

        Image imagen = panel.AddComponent<Image>();
        imagen.color = new Color(0f, 0f, 0f, alpha);
        imagen.raycastTarget = false; // que no bloquee clicks en los botones
        panelBrillo = imagen;

        RectTransform rect = imagen.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
