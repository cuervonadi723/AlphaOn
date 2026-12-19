using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Opciones dentro del menu de pausa: volumen y brillo.
// Usa los mismos valores guardados que el menu principal (AjustesGuardados)
// y los aplica en vivo mientras se mueve el slider.
public class OpcionesPausa : MonoBehaviour
{
    public Slider sliderVolumen;
    public TextMeshProUGUI valorVolumen;

    public Slider sliderBrillo;
    public TextMeshProUGUI valorBrillo;

    private bool cargando;

    void Awake()
    {
        if (sliderVolumen != null)
            sliderVolumen.onValueChanged.AddListener(CambiarVolumen);

        if (sliderBrillo != null)
            sliderBrillo.onValueChanged.AddListener(CambiarBrillo);
    }

    void OnEnable()
    {
        // Al abrir, los sliders muestran lo que esta guardado
        cargando = true;

        if (sliderVolumen != null)
            sliderVolumen.value = AjustesGuardados.VolumenEfectos;

        if (sliderBrillo != null)
            sliderBrillo.value = AjustesGuardados.Brillo;

        cargando = false;

        MostrarPorcentaje(valorVolumen, AjustesGuardados.VolumenEfectos);
        MostrarPorcentaje(valorBrillo, AjustesGuardados.Brillo);
    }

    void CambiarVolumen(float valor)
    {
        MostrarPorcentaje(valorVolumen, valor);

        if (!cargando)
            AjustesGuardados.GuardarVolumenEfectos(valor);
    }

    void CambiarBrillo(float valor)
    {
        MostrarPorcentaje(valorBrillo, valor);

        if (!cargando)
            AjustesGuardados.GuardarBrillo(valor);
    }

    static void MostrarPorcentaje(TextMeshProUGUI texto, float valor)
    {
        if (texto != null)
            texto.text = Mathf.RoundToInt(valor * 100f) + "%";
    }
}
