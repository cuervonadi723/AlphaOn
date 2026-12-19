using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class NotaUI : MonoBehaviour
{
    public GameObject notaPanel;
    public CanvasGroup canvasGroup;

    public float velocidadFade = 4f;

    [Header("Pensamiento al cerrar")]
    public PensamientoJugador pensamiento;
    [TextArea]
    public string pensamientoAlCerrar;
    public bool mostrarPensamientoAlCerrar = false;

    private bool notaAbierta = false;
    private bool puedeCerrar = false;

    // Cuantas notas hay abiertas (hay mas de una NotaUI en la escena)
    private static int notasAbiertas = 0;
    public static bool NotaAbiertaGlobal
    {
        get { return notasAbiertas > 0; }
    }

    void Awake()
    {
        // Las variables static sobreviven al cambio de escena: las reseteo
        notasAbiertas = 0;
    }

    void Start()
    {
        if (notaPanel != null)
            notaPanel.SetActive(false);

        if (canvasGroup != null)
            canvasGroup.alpha = 0;
    }

    void Update()
    {
        if (notaAbierta && puedeCerrar &&
            (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)))
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                MenuPausa.ConsumirEscape();

            StartCoroutine(CerrarNota());
        }
    }

    public void MostrarNota()
    {
        StartCoroutine(AbrirNota());
    }

    IEnumerator AbrirNota()
    {
        notaPanel.SetActive(true);

        if (!notaAbierta)
            notasAbiertas++;

        notaAbierta = true;
        puedeCerrar = false;

        while (canvasGroup.alpha < 1)
        {
            canvasGroup.alpha += Time.deltaTime * velocidadFade;
            yield return null;
        }

        canvasGroup.alpha = 1;

        yield return new WaitForSeconds(0.5f);
        puedeCerrar = true;
    }

    IEnumerator CerrarNota()
    {
        puedeCerrar = false;

        while (canvasGroup.alpha > 0)
        {
            canvasGroup.alpha -= Time.deltaTime * velocidadFade;
            yield return null;
        }

        canvasGroup.alpha = 0;
        notaPanel.SetActive(false);

        if (notaAbierta)
            notasAbiertas--;

        notaAbierta = false;

        if (mostrarPensamientoAlCerrar && pensamiento != null && pensamientoAlCerrar != "")
        {
            pensamiento.MostrarPensamiento(pensamientoAlCerrar);
        }
    }
}