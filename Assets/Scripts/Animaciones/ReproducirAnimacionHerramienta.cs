using System.Collections;
using UnityEngine;

// Animacion de golpe del hacha y el pico (con Animator).
// No lee el mouse: PlayerInput la dispara respetando el tiempo entre golpes y la stamina.
public class ReproducirAnimacionHerramienta : MonoBehaviour, IAnimacionGolpe
{
    public string nombreAnimacion;

    [Tooltip("Duracion del clip de golpe (GolpeHacha / GolpePico duran 0.33 s)")]
    public float duracionGolpe = 0.34f;

    [Tooltip("Segundos desde que arranca la animacion hasta que la herramienta pega. Ahi se aplica el golpe.")]
    public float momentoImpacto = 0.18f;

    private Animator animator;
    private Coroutine rutinaVelocidad;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoSwing;

    // Pose de reposo (la que tiene la herramienta en la mano antes de cualquier golpe)
    private Vector3 posicionReposo;
    private Quaternion rotacionReposo;

    void Awake()
    {
        animator = GetComponent<Animator>();

        posicionReposo = transform.localPosition;
        rotacionReposo = transform.localRotation;
    }

    void OnEnable()
    {
        HerramientaEnMano.Registrar(this);
    }

    void OnDisable()
    {
        HerramientaEnMano.Quitar(this);

        // Si se apaga a mitad de un golpe, vuelve a la pose de reposo. Si no, al prenderse
        // de nuevo el Animator toma la pose del golpe como "normal" (el estado Idle no mueve
        // nada) y la herramienta queda trabada en el aire hasta el proximo click.
        transform.localPosition = posicionReposo;
        transform.localRotation = rotacionReposo;

        // Si se guarda la herramienta a mitad de un golpe lento, no queda el Animator lento
        if (animator != null)
            animator.speed = 1f;

        rutinaVelocidad = null;
    }

    public float Golpear(float velocidad)
    {
        velocidad = Mathf.Max(0.1f, velocidad);

        if (animator != null)
        {
            animator.speed = velocidad;
            animator.Play(nombreAnimacion, 0, 0f);

            // La velocidad lenta es solo para el golpe: despues vuelve a 1 (para el idle)
            if (rutinaVelocidad != null)
                StopCoroutine(rutinaVelocidad);

            rutinaVelocidad = StartCoroutine(RestaurarVelocidad(duracionGolpe / velocidad));
        }

        if (audioSource != null && sonidoSwing != null)
        {
            // Mas lento = un poco mas grave
            audioSource.pitch = Random.Range(0.95f, 1.05f) * Mathf.Lerp(0.85f, 1f, velocidad);
            audioSource.PlayOneShot(sonidoSwing);
        }

        return momentoImpacto / velocidad;
    }

    IEnumerator RestaurarVelocidad(float espera)
    {
        yield return new WaitForSeconds(espera);

        if (animator != null)
            animator.speed = 1f;

        rutinaVelocidad = null;
    }
}
