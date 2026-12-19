using System.Collections;
using UnityEngine;

public class AnimacionHerramienta : MonoBehaviour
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

    void Update()
    {
        // En pausa o en la pantalla final el jugador no responde
        if (MenuPausa.InputBloqueado)
            return;

        // desactivo anim porque hace cosas raras con la mochi abierta
        // (tambien con el libro o una nota abiertos: el click es para la UI, no para golpear)
        if (PlayerInput.HayPanelAbierto())
            return;

        if (Input.GetMouseButtonDown(0) && !golpeando)
        {
            StartCoroutine(Golpe());
        }
    }

    IEnumerator Golpe()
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

            tiempo += Time.deltaTime * velocidadIda;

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

            tiempo += Time.deltaTime * velocidadVuelta;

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