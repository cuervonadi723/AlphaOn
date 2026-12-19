using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla final "Gracias por jugar" (estilo del menu principal y la pausa).
// DormirInteraccion la activa al terminar el juego (con Time.timeScale = 0,
// por eso todo se anima con tiempo real).
//
// Al aparecer: fundido desde negro, los textos entran de a uno subiendo apenas,
// la linea dorada se abre desde el centro y al final aparece el boton.
// "Volver al menu": baja el sonido del helicoptero, funde a negro y carga MainMenu.
// La arma el menu de editor: Entre Árboles > Rehacer pantalla final
public class PantallaFinal : MonoBehaviour
{
    [Header("Referencias")]
    public CanvasGroup grupo;
    [Tooltip("Se muestran en este orden, uno despues del otro")]
    public CanvasGroup[] elementos;
    public RectTransform linea;
    public CanvasGroup boton;
    public Image cortina;

    [Tooltip("Sonido del final (helicoptero); se apaga de a poco al volver al menu")]
    public AudioSource audioFinal;

    [Header("Tiempos (segundos)")]
    public float fundidoInicial = 1.8f;
    public float esperaEntreElementos = 0.55f;
    public float duracionElemento = 1.1f;
    public float duracionLinea = 1.4f;
    public float fundidoSalida = 1.6f;

    private float anchoLinea;
    private bool saliendo;

    void Awake()
    {
        if (linea != null)
            anchoLinea = linea.sizeDelta.x;
    }

    void OnEnable()
    {
        saliendo = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StopAllCoroutines();
        StartCoroutine(Aparecer());
    }

    IEnumerator Aparecer()
    {
        // Estado inicial: todo invisible
        if (grupo != null) grupo.alpha = 0f;
        if (cortina != null) { cortina.color = new Color(0f, 0f, 0f, 0f); cortina.raycastTarget = false; }

        foreach (CanvasGroup e in elementos)
            if (e != null) e.alpha = 0f;

        if (boton != null)
        {
            boton.alpha = 0f;
            boton.interactable = false;
            boton.blocksRaycasts = false;
        }

        if (linea != null)
            linea.sizeDelta = new Vector2(0f, linea.sizeDelta.y);

        // Fondo
        yield return Animar(fundidoInicial, t =>
        {
            if (grupo != null) grupo.alpha = t;
        });

        // Textos de a uno (y la linea, que se abre mientras entra el titulo)
        for (int i = 0; i < elementos.Length; i++)
        {
            if (elementos[i] != null)
                StartCoroutine(EntrarElemento(elementos[i]));

            if (i == 1 && linea != null)
                StartCoroutine(AbrirLinea());

            yield return Esperar(esperaEntreElementos);
        }

        yield return Esperar(duracionElemento * 0.5f);

        // Boton
        if (boton != null)
        {
            StartCoroutine(EntrarElemento(boton));
            boton.interactable = true;
            boton.blocksRaycasts = true;
        }
    }

    IEnumerator EntrarElemento(CanvasGroup elemento)
    {
        RectTransform rect = elemento.transform as RectTransform;
        Vector2 destino = rect != null ? rect.anchoredPosition : Vector2.zero;
        Vector2 desde = destino + new Vector2(0f, -14f);

        yield return Animar(duracionElemento, t =>
        {
            float suave = 1f - (1f - t) * (1f - t) * (1f - t);   // sale rapido y frena
            elemento.alpha = t;
            if (rect != null)
                rect.anchoredPosition = Vector2.LerpUnclamped(desde, destino, suave);
        });
    }

    IEnumerator AbrirLinea()
    {
        yield return Animar(duracionLinea, t =>
        {
            float suave = t * t * (3f - 2f * t);
            linea.sizeDelta = new Vector2(anchoLinea * suave, linea.sizeDelta.y);
        });
    }

    // Lo llama el boton "Volver al menu"
    public void VolverAlMenu()
    {
        if (saliendo)
            return;

        saliendo = true;

        if (boton != null)
            boton.interactable = false;

        StopAllCoroutines();
        StartCoroutine(Salir());
    }

    IEnumerator Salir()
    {
        float volumenInicial = audioFinal != null ? audioFinal.volume : 0f;

        if (cortina != null)
            cortina.raycastTarget = true;   // nada mas recibe clicks

        yield return Animar(fundidoSalida, t =>
        {
            if (cortina != null)
                cortina.color = new Color(0f, 0f, 0f, t);

            if (audioFinal != null)
                audioFinal.volume = volumenInicial * (1f - t);
        });

        if (audioFinal != null)
            audioFinal.Stop();

        yield return Esperar(0.3f);

        Time.timeScale = 1f;
        MenuPausa.JuegoTerminado = false;
        MenuPausa.JuegoPausado = false;
        AudioListener.pause = false;

        SceneManager.LoadScene("MainMenu");
    }

    // ---------- Utilidades (tiempo real: el juego esta en timeScale 0) ----------

    static IEnumerator Animar(float duracion, System.Action<float> paso)
    {
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            paso(Mathf.Clamp01(t / duracion));
            yield return null;
        }
        paso(1f);
    }

    static IEnumerator Esperar(float segundos)
    {
        float t = 0f;
        while (t < segundos)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }
}
