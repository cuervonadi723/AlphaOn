using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPausa : MonoBehaviour
{
    public GameObject panelPausa;

    [Header("Menu de pausa (lo arma Entre Árboles > Rehacer menú de pausa)")]
    [Tooltip("Botones Reanudar / Opciones / Salir")]
    public GameObject panelPrincipal;
    public GameObject panelOpciones;
    [Tooltip("\"¿Salir al menú?\" con Salir / Cancelar")]
    public GameObject panelConfirmar;
    [Tooltip("Para la animacion de entrada (opcional)")]
    public CanvasGroup grupoFade;
    [Tooltip("La tarjeta central, que entra con un leve zoom (opcional)")]
    public RectTransform tarjeta;
    public float duracionEntrada = 0.18f;

    private bool pausado = false;
    private float tiempoEntrada = 1f;

    // Estado global que consultan los otros scripts
    public static bool JuegoPausado = false;
    public static bool JuegoTerminado = false;

    // Si es true, el jugador no tiene que responder a teclas ni clicks
    public static bool InputBloqueado
    {
        get { return JuegoPausado || JuegoTerminado; }
    }

    // Frame en el que algun panel (mochila, nota, libro) uso la tecla Escape
    // para cerrarse. Asi la pausa no se abre en ese mismo frame.
    private static int frameEscapeUsado = -1;

    public static void ConsumirEscape()
    {
        frameEscapeUsado = Time.frameCount;
    }

    static bool HayPanelAbierto()
    {
        return MochilaUI.MochilaAbiertaGlobal ||
               NotaUI.NotaAbiertaGlobal ||
               LibroCrafteoUI.LibroAbiertoGlobal;
    }

    void Start()
    {
        // Las variables static sobreviven al cambio de escena: las reseteo
        JuegoPausado = false;
        JuegoTerminado = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;
        panelPausa.SetActive(false);

        ControlCursor.Reiniciar();
    }

    // El cursor se decide en un solo lugar (ControlCursor), despues de que
    // todos los paneles procesaron sus teclas en Update
    void LateUpdate()
    {
        ControlCursor.Actualizar();

        if (pausado && tiempoEntrada < duracionEntrada)
        {
            tiempoEntrada += Time.unscaledDeltaTime;
            AnimarEntrada();
        }
    }

    void OnApplicationFocus(bool tieneFoco)
    {
        if (tieneFoco)
            ControlCursor.ForzarDeNuevo();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        // En la pantalla final Escape no hace nada
        if (JuegoTerminado)
            return;

        if (pausado)
        {
            // Desde Opciones o la confirmacion, Escape vuelve a los botones principales
            if (EstaAbierto(panelOpciones) || EstaAbierto(panelConfirmar))
                MostrarPrincipal();
            else
                Reanudar();

            return;
        }

        // Si hay un panel abierto, Escape es para cerrar ese panel, no para pausar
        if (HayPanelAbierto() || frameEscapeUsado == Time.frameCount)
            return;

        Pausar();
    }

    public void Pausar()
    {
        if (JuegoTerminado)
            return;

        pausado = true;
        JuegoPausado = true;
        panelPausa.SetActive(true);
        MostrarPrincipal();
        tiempoEntrada = 0f;
        AnimarEntrada();
        Time.timeScale = 0f;

        // Congela todos los sonidos del juego (ambiente, fuego, pasos, efectos)
        // y al reanudar siguen desde donde estaban. Los sonidos de la UI de pausa
        // usan ignoreListenerPause para seguir sonando.
        AudioListener.pause = true;
        // El cursor lo muestra ControlCursor
    }

    public void Reanudar()
    {
        if (JuegoTerminado)
            return;

        pausado = false;
        JuegoPausado = false;
        panelPausa.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        // El cursor lo bloquea ControlCursor
    }

    // ---------- Subpaneles ----------

    public void MostrarPrincipal()
    {
        Mostrar(panelPrincipal, true);
        Mostrar(panelOpciones, false);
        Mostrar(panelConfirmar, false);
    }

    public void AbrirOpciones()
    {
        Mostrar(panelPrincipal, false);
        Mostrar(panelOpciones, true);
        Mostrar(panelConfirmar, false);
    }

    // "Salir al menu" pregunta antes, porque se pierde la partida.
    // Si no hay panel de confirmacion, sale directo (como antes).
    public void PedirSalir()
    {
        if (panelConfirmar == null)
        {
            VolverMenu();
            return;
        }

        Mostrar(panelPrincipal, false);
        Mostrar(panelOpciones, false);
        Mostrar(panelConfirmar, true);
    }

    static void Mostrar(GameObject panel, bool visible)
    {
        if (panel != null && panel.activeSelf != visible)
            panel.SetActive(visible);
    }

    static bool EstaAbierto(GameObject panel)
    {
        return panel != null && panel.activeSelf;
    }

    // Entrada suave: fundido + leve zoom de la tarjeta (en tiempo real, el juego esta en pausa)
    void AnimarEntrada()
    {
        float t = duracionEntrada > 0f ? Mathf.Clamp01(tiempoEntrada / duracionEntrada) : 1f;
        float suave = 1f - (1f - t) * (1f - t);

        if (grupoFade != null)
            grupoFade.alpha = suave;

        if (tarjeta != null)
            tarjeta.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, suave);
    }

    public void VolverMenu()
    {
        JuegoPausado = false;
        JuegoTerminado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("MainMenu");
    }
}
