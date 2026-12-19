using UnityEngine;
using UnityEngine.UI;

public class OpcionesBrillo : MonoBehaviour
{
    [Header("Referencias")]
    public Image panelBrillo;
    public Slider sliderBrillo;

    // La oscuridad maxima y la clave de guardado estan en AjustesGuardados,
    // asi el menu y el juego usan exactamente la misma cuenta.

    void Start()
    {
        float brilloGuardado = AjustesGuardados.Brillo;

        if (sliderBrillo != null)
            sliderBrillo.SetValueWithoutNotify(brilloGuardado);

        AplicarBrillo(brilloGuardado);
    }

    public void CambiarBrillo(float valor)
    {
        AplicarBrillo(valor);

        PlayerPrefs.SetFloat(AjustesGuardados.KEY_BRILLO, valor);
        PlayerPrefs.Save();
    }

    void AplicarBrillo(float valor)
    {
        if (panelBrillo == null) return;

        Color color = panelBrillo.color;
        color.a = AjustesGuardados.OscuridadSegunBrillo(valor);
        panelBrillo.color = color;
    }
}
