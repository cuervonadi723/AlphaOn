using UnityEngine;
using UnityEngine.UI;

// Efectos visuales de una barra del HUD (vida, comida, agua, stamina).
// No cambia la logica: PlayerStats / Stat siguen escribiendo relleno.fillAmount,
// y este script solo LEE ese valor en LateUpdate para:
//  - Rastro de danio: cuando la barra baja, una franja clara la sigue despacio.
//  - Valor bajo: debajo del umbral, el icono y la barra laten.
//  - Ocultar cuando esta llena (para la stamina).
public class BarraHUD : MonoBehaviour
{
    [Header("Referencias")]
    public Image relleno;
    [Tooltip("Opcional: barra clara detras del relleno que muestra lo que se perdio")]
    public Image rastro;
    [Tooltip("Opcional: lo que late cuando el valor esta bajo (icono, relleno)")]
    public Graphic[] latirConValorBajo;

    [Header("Rastro de danio")]
    public float demoraRastro = 0.4f;
    public float velocidadRastro = 0.6f;

    [Header("Valor bajo")]
    [Range(0f, 1f)] public float umbralBajo = 0.25f;
    public float velocidadLatido = 6f;

    [Header("Ocultar cuando esta llena")]
    public bool ocultarCuandoLlena = false;
    public CanvasGroup grupo;
    public float esperaAntesDeOcultar = 1.2f;
    public float velocidadFade = 4f;

    private float tiempoDesdeQueBajo;
    private float tiempoLlena;
    private Color[] coloresOriginales;

    void Start()
    {
        if (rastro != null && relleno != null)
            rastro.fillAmount = relleno.fillAmount;

        if (latirConValorBajo != null)
        {
            coloresOriginales = new Color[latirConValorBajo.Length];

            for (int i = 0; i < latirConValorBajo.Length; i++)
            {
                if (latirConValorBajo[i] != null)
                    coloresOriginales[i] = latirConValorBajo[i].color;
            }
        }

        if (ocultarCuandoLlena && grupo != null && relleno != null && relleno.fillAmount >= 0.999f)
            grupo.alpha = 0f;
    }

    // LateUpdate: PlayerStats y Stat ya actualizaron el fillAmount en su Update
    void LateUpdate()
    {
        if (relleno == null)
            return;

        float valor = relleno.fillAmount;

        ActualizarRastro(valor);
        ActualizarLatido(valor);
        ActualizarVisibilidad(valor);
    }

    void ActualizarRastro(float valor)
    {
        if (rastro == null)
            return;

        if (valor >= rastro.fillAmount)
        {
            // Si sube (comer, curarse), el rastro acompania al instante
            rastro.fillAmount = valor;
            tiempoDesdeQueBajo = 0f;
            return;
        }

        tiempoDesdeQueBajo += Time.deltaTime;

        if (tiempoDesdeQueBajo >= demoraRastro)
            rastro.fillAmount = Mathf.MoveTowards(rastro.fillAmount, valor, velocidadRastro * Time.deltaTime);
    }

    void ActualizarLatido(float valor)
    {
        if (latirConValorBajo == null || coloresOriginales == null)
            return;

        bool bajo = valor < umbralBajo;
        float intensidad = bajo
            ? Mathf.Lerp(0.45f, 1f, (Mathf.Sin(Time.time * velocidadLatido) + 1f) * 0.5f)
            : 1f;

        for (int i = 0; i < latirConValorBajo.Length; i++)
        {
            Graphic g = latirConValorBajo[i];
            if (g == null)
                continue;

            Color c = coloresOriginales[i];
            c.a *= intensidad;
            g.color = c;
        }
    }

    void ActualizarVisibilidad(float valor)
    {
        if (!ocultarCuandoLlena || grupo == null)
            return;

        float objetivo = 1f;

        if (valor >= 0.999f)
        {
            tiempoLlena += Time.deltaTime;

            if (tiempoLlena >= esperaAntesDeOcultar)
                objetivo = 0f;
        }
        else
        {
            tiempoLlena = 0f;
        }

        grupo.alpha = Mathf.MoveTowards(grupo.alpha, objetivo, velocidadFade * Time.deltaTime);
    }
}
