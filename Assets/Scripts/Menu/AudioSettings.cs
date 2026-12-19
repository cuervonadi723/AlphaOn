using UnityEngine;
using UnityEngine.UI;

public class AudioSettings : MonoBehaviour
{
    [Header("Referencias Audio")]
    public AudioSource musica;
    public AudioSource efectos;

    [Header("Sliders")]
    public Slider sliderMusica;
    public Slider sliderEfectos;

    [Header("Volumen con el slider al maximo")]
    // Antes se usaba un multiplicador x2 y desde la mitad del slider ya no cambiaba nada
    // (el volumen de un AudioSource no pasa de 1). Ahora todo el recorrido del slider sirve.
    [Range(0f, 1f)] public float volumenMaximoMusica = 0.8f;
    [Range(0f, 1f)] public float volumenMaximoEfectos = 0.5f;

    void Start()
    {
        float volumenMusicaGuardado = AjustesGuardados.VolumenMusica;
        float volumenEfectosGuardado = AjustesGuardados.VolumenEfectos;

        AplicarMusica(volumenMusicaGuardado);
        AplicarEfectos(volumenEfectosGuardado);

        if (sliderMusica != null)
            sliderMusica.SetValueWithoutNotify(volumenMusicaGuardado);

        if (sliderEfectos != null)
            sliderEfectos.SetValueWithoutNotify(volumenEfectosGuardado);
    }

    public void CambiarVolumenMusica(float valor)
    {
        AplicarMusica(valor);

        PlayerPrefs.SetFloat(AjustesGuardados.KEY_MUSICA, valor);
        PlayerPrefs.Save();
    }

    public void CambiarVolumenEfectos(float valor)
    {
        AplicarEfectos(valor);

        PlayerPrefs.SetFloat(AjustesGuardados.KEY_EFECTOS, valor);
        PlayerPrefs.Save();
    }

    void AplicarMusica(float valor)
    {
        if (musica != null)
            musica.volume = valor * volumenMaximoMusica;
    }

    void AplicarEfectos(float valor)
    {
        if (efectos != null)
            efectos.volume = valor * volumenMaximoEfectos;
    }
}
