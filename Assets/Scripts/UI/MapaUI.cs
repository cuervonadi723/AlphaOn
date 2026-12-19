using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MapaUI : MonoBehaviour
{
    public GameObject mapaPanel;
    public CanvasGroup canvasGroup;

    private bool mapaDesbloqueado = false;
    private bool mapaAbierto = false;

    public float velocidadFade = 5f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoAbrirMapa;
    public AudioClip sonidoCerrarMapa;

    void Start()
    {
        mapaPanel.SetActive(false);
        canvasGroup.alpha = 0;
    }

    void Update()
    {
        // En pausa o en la pantalla final el jugador no responde
        if (MenuPausa.InputBloqueado)
            return;

        if (!mapaDesbloqueado)
            return;

        if (Input.GetKeyDown(KeyCode.M))
        {
            // El estado cambia en el momento de apretar (antes cambiaba al terminar
            // la animacion, y apretando M rapido corrian FadeIn y FadeOut a la vez)
            mapaAbierto = !mapaAbierto;

            if (mapaAbierto)
            {
                if (audioSource != null && sonidoAbrirMapa != null)
                    audioSource.PlayOneShot(sonidoAbrirMapa);
            }
            else
            {
                if (audioSource != null && sonidoCerrarMapa != null)
                    audioSource.PlayOneShot(sonidoCerrarMapa);
            }

            // Corto la animacion anterior y arranco la nueva desde el alpha actual
            if (fadeActual != null)
                StopCoroutine(fadeActual);

            fadeActual = StartCoroutine(Fade(mapaAbierto ? 1f : 0f));
        }
    }

    public void DesbloquearMapa()
    {
        mapaDesbloqueado = true;
    }

    private Coroutine fadeActual;

    IEnumerator Fade(float objetivo)
    {
        if (objetivo > 0f)
            mapaPanel.SetActive(true);

        while (!Mathf.Approximately(canvasGroup.alpha, objetivo))
        {
            canvasGroup.alpha = Mathf.MoveTowards(
                canvasGroup.alpha,
                objetivo,
                Time.deltaTime * velocidadFade
            );

            yield return null;
        }

        canvasGroup.alpha = objetivo;

        if (objetivo == 0f)
            mapaPanel.SetActive(false);

        fadeActual = null;
    }
}