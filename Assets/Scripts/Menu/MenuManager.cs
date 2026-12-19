using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MenuManager : MonoBehaviour
{
    [Header("Paneles")]
    public GameObject Opciones;
    public GameObject Botonera;
    public GameObject MenuPartida;

    [Header("Canvas Groups")]
    public CanvasGroup opcionesCanvasGroup;
    public CanvasGroup partidaCanvasGroup;

    [Header("Fade Escena")]
    public FadeController fadeController;

    [Header("Configuracion")]
    public float velocidadFade = 0.35f;
    public string escenaNuevaPartida = "SampleScene";

    private Coroutine fadeActual;
    private bool cargando;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        // Opciones
        if (Opciones != null)
            Opciones.SetActive(false);
        OcultarGrupo(opcionesCanvasGroup);

        // Menu partida (ya no se usa: sin "Cargar partida", Jugar empieza directo)
        if (MenuPartida != null)
            MenuPartida.SetActive(false);
        OcultarGrupo(partidaCanvasGroup);
    }

    static void OcultarGrupo(CanvasGroup grupo)
    {
        if (grupo == null)
            return;

        grupo.alpha = 0;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
    }

    public void Jugar()
    {
        NuevaPartida();
    }

    public void NuevaPartida()
    {
        // Evita cargar dos veces si se hace doble click
        if (cargando)
            return;

        cargando = true;
        StartCoroutine(CargarEscenaConFade());
    }

    public void Salir()
    {
        Application.Quit();
    }


    public void AbrirOpciones()
    {
        if (fadeActual != null)
            StopCoroutine(fadeActual);

        Opciones.SetActive(true);
        if (Botonera != null)
            Botonera.SetActive(false);

        fadeActual = StartCoroutine(FadePanel(opcionesCanvasGroup, 1));
    }

    public void CerrarOpciones()
    {
        if (fadeActual != null)
            StopCoroutine(fadeActual);

        if (Botonera != null)
            Botonera.SetActive(true);

        fadeActual = StartCoroutine(FadePanel(opcionesCanvasGroup, 0, Opciones));
    }


    // Menu "Nueva partida / Volver" viejo: el menu nuevo no lo usa (Jugar empieza directo).
    // Si las referencias estan vacias, no hace nada.
    public void AbrirMenuPartida()
    {
        if (MenuPartida == null || Botonera == null || partidaCanvasGroup == null)
            return;

        if (fadeActual != null)
            StopCoroutine(fadeActual);

        MenuPartida.SetActive(true);
        Botonera.SetActive(false);

        fadeActual = StartCoroutine(FadePanel(partidaCanvasGroup, 1));
    }

    public void CerrarMenuPartida()
    {
        if (MenuPartida == null || Botonera == null || partidaCanvasGroup == null)
            return;

        if (fadeActual != null)
            StopCoroutine(fadeActual);

        Botonera.SetActive(true);

        fadeActual = StartCoroutine(FadePanel(partidaCanvasGroup, 0, MenuPartida));
    }

    IEnumerator FadePanel(CanvasGroup grupo, float alphaFinal, GameObject panelCerrar = null)
    {
        float alphaInicial = grupo.alpha;
        float tiempo = 0f;

        while (tiempo < velocidadFade)
        {
            tiempo += Time.deltaTime;

            grupo.alpha = Mathf.Lerp(
                alphaInicial,
                alphaFinal,
                tiempo / velocidadFade
            );

            yield return null;
        }

        grupo.alpha = alphaFinal;

        bool abierto = alphaFinal == 1;

        grupo.interactable = abierto;
        grupo.blocksRaycasts = abierto;

        if (!abierto && panelCerrar != null)
            panelCerrar.SetActive(false);
    }


    IEnumerator CargarEscenaConFade()
    {
        yield return new WaitForSeconds(0.15f);

        if (fadeController != null)
            fadeController.CambiarEscena(escenaNuevaPartida);
        else
            SceneManager.LoadScene(escenaNuevaPartida);
    }
}