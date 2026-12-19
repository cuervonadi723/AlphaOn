using System.Collections;
using UnityEngine;

public class AnimacionHerramienta : MonoBehaviour, IAnimacionGolpe
{
    [Header("Posiciones")]
    public Vector3 posicionNormal;
    public Vector3 posicionGolpe;

    [Header("Rotaciones")]
    public Vector3 rotacionNormal;
    public Vector3 rotacionGolpe;

    [Header("Velocidades")]
    public float velocidadIda = 14f;
    public float velocidadVuelta = 8f;

    private bool golpeando = false;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoSwing;

    void Start()
    {
        posicionNormal = transform.localPosition;
        rotacionNormal = transform.localEulerAngles;
    }

    // Ya no lee el mouse: PlayerInput dispara el golpe respetando el tiempo entre golpes
    // (el bloqueo por pausa, mochila, libro o nota tambien lo hace PlayerInput)
    void OnEnable()
    {
        HerramientaEnMano.Registrar(this);
    }

    void OnDisable()
    {
        HerramientaEnMano.Quitar(this);

        // Si se guarda a mitad del golpe, la corrutina se corta: la dejo en su lugar
        // (antes quedaba golpeando = true y no volvia a animar)
        if (golpeando)
            ResetearHerramienta();
    }

    public float Golpear(float velocidad)
    {
        velocidad = Mathf.Max(0.1f, velocidad);

        StopAllCoroutines();
        if (golpeando)
            ResetearHerramienta();

        StartCoroutine(Golpe(velocidad));

        // El impacto es cuando termina la ida
        return 1f / (velocidadIda * velocidad);
    }

    IEnumerator Golpe(float velocidad)
    {
        golpeando = true;

        if (audioSource != null && sonidoSwing != null)
        {
            audioSource.pitch = Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(sonidoSwing);
        }

        float tiempo = 0;

        while (tiempo < 1)
        {
            
            if (MochilaUI.MochilaAbiertaGlobal)
            {
                ResetearHerramienta();
                yield break;
            }

            tiempo += Time.deltaTime * velocidadIda * velocidad;

            transform.localPosition = Vector3.Lerp(
                posicionNormal,
                posicionGolpe,
                tiempo
            );

            transform.localRotation = Quaternion.Lerp(
                Quaternion.Euler(rotacionNormal),
                Quaternion.Euler(rotacionGolpe),
                tiempo
            );

            yield return null;
        }

        tiempo = 0;

        while (tiempo < 1)
        {
            if (MochilaUI.MochilaAbiertaGlobal)
            {
                ResetearHerramienta();
                yield break;
            }

            tiempo += Time.deltaTime * velocidadVuelta * velocidad;

            transform.localPosition = Vector3.Lerp(
                posicionGolpe,
                posicionNormal,
                tiempo
            );

            transform.localRotation = Quaternion.Lerp(
                Quaternion.Euler(rotacionGolpe),
                Quaternion.Euler(rotacionNormal),
                tiempo
            );

            yield return null;
        }

        ResetearHerramienta();
    }

    void ResetearHerramienta()
    {
        transform.localPosition = posicionNormal;

        transform.localRotation = Quaternion.Euler(rotacionNormal);

        golpeando = false;
    }
}