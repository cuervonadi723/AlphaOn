using System.Collections;
using UnityEngine;

public class UIFade : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public float velocidadFade = 6f;

    Coroutine fadeActual;

    void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    public void Mostrar()
    {
        gameObject.SetActive(true);

        // Si un padre esta desactivado no puede correr la animacion: se muestra directo
        if (!gameObject.activeInHierarchy)
        {
            canvasGroup.alpha = 1f;
            return;
        }

        if (fadeActual != null)
            StopCoroutine(fadeActual);

        fadeActual = StartCoroutine(Fade(1f));
    }

    public void Ocultar()
    {
        // Ya oculto (o con un padre desactivado): se oculta directo, sin corrutina
        // (antes tiraba "Coroutine couldn't be started because the game object is inactive")
        if (!gameObject.activeInHierarchy)
        {
            canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
            return;
        }

        if (fadeActual != null)
            StopCoroutine(fadeActual);

        fadeActual = StartCoroutine(Fade(0f));
    }

    IEnumerator Fade(float objetivo)
    {
        float inicio = canvasGroup.alpha;
        float tiempo = 0f;

        while (tiempo < 1f)
        {
            tiempo += Time.deltaTime * velocidadFade;

            canvasGroup.alpha = Mathf.Lerp(
                inicio,
                objetivo,
                tiempo
            );

            yield return null;
        }

        canvasGroup.alpha = objetivo;

        if (objetivo == 0f)
            gameObject.SetActive(false);
    }
}