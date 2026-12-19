using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPausa : MonoBehaviour
{
    public GameObject panelPausa;

    private bool pausado = false;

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

    public void VolverMenu()
    {
        JuegoPausado = false;
        JuegoTerminado = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("MainMenu");
    }
}
