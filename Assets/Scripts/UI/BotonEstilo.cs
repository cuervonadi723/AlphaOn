using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// Estilo de los botones de los menus (pausa y menu principal): oscuro con dorado.
// Al pasar el mouse: aparece una barra dorada a la izquierda, el fondo se aclara
// apenas, el texto se pone dorado y se corre unos pixeles. Con sonido.
// Usa tiempo real (unscaledDeltaTime): funciona con el juego en pausa.
public class BotonEstilo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerClickHandler, ISelectHandler, IDeselectHandler
{
    [Header("Partes")]
    public TextMeshProUGUI texto;
    public Image barra;
    public Image resaltado;

    [Header("Colores")]
    public Color colorTexto = new Color(0.9f, 0.87f, 0.8f, 1f);
    public Color colorTextoHover = new Color(0.86f, 0.74f, 0.45f, 1f);
    public float alphaResaltado = 0.07f;

    [Header("Movimiento")]
    public float desplazamientoTexto = 8f;
    public float velocidad = 14f;

    [Header("Sonido")]
    public AudioSource audioSource;
    public AudioClip sonido;
    public float volumenHover = 0.2f;
    public float volumenClick = 0.4f;

    private float estado;      // 0 = normal, 1 = hover
    private float objetivo;
    private bool hover;
    private bool seleccionado;
    private bool fijo;         // queda resaltado aunque no tenga el mouse (opcion elegida)
    private Vector2 posicionTexto;
    private bool posicionGuardada;
    private Button boton;

    void Awake()
    {
        boton = GetComponent<Button>();

        if (texto != null)
        {
            posicionTexto = texto.rectTransform.anchoredPosition;
            posicionGuardada = true;
        }

        // Sonido de interfaz: tiene que sonar aunque el juego este en pausa
        if (audioSource != null)
            audioSource.ignoreListenerPause = true;
    }

    void OnEnable()
    {
        // Cada vez que se abre el menu, los botones arrancan en estado normal
        hover = false;
        seleccionado = false;
        objetivo = fijo ? 1f : 0f;
        estado = objetivo;
        Aplicar();
    }

    // Deja el boton resaltado (por ejemplo, la calidad grafica elegida)
    public void SetFijo(bool valor)
    {
        fijo = valor;
        Recalcular();
    }

    void Recalcular()
    {
        objetivo = (fijo || hover || seleccionado) ? 1f : 0f;
    }

    void Update()
    {
        if (Mathf.Approximately(estado, objetivo))
            return;

        estado = Mathf.MoveTowards(estado, objetivo, velocidad * Time.unscaledDeltaTime);
        Aplicar();
    }

    void Aplicar()
    {
        // Curva suave
        float t = estado * estado * (3f - 2f * estado);

        if (texto != null)
        {
            texto.color = Color.Lerp(colorTexto, colorTextoHover, t);

            if (posicionGuardada)
                texto.rectTransform.anchoredPosition = posicionTexto + new Vector2(desplazamientoTexto * t, 0f);
        }

        if (barra != null)
        {
            barra.rectTransform.localScale = new Vector3(1f, t, 1f);
            Color c = barra.color;
            c.a = t;
            barra.color = c;
        }

        if (resaltado != null)
        {
            Color c = resaltado.color;
            c.a = alphaResaltado * t;
            resaltado.color = c;
        }
    }

    bool Interactuable()
    {
        return boton == null || boton.IsInteractable();
    }

    void Sonar(float volumen, float pitch)
    {
        if (audioSource == null || sonido == null)
            return;

        audioSource.pitch = pitch;
        audioSource.PlayOneShot(sonido, volumen);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!Interactuable())
            return;

        hover = true;
        Recalcular();
        Sonar(volumenHover, 1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hover = false;
        Recalcular();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!Interactuable())
            return;

        Sonar(volumenClick, 0.85f);
    }

    public void OnSelect(BaseEventData eventData)
    {
        seleccionado = Interactuable();
        Recalcular();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        seleccionado = false;
        Recalcular();
    }
}
