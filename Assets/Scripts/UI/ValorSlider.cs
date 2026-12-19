using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Muestra el valor de un slider (0..1) como porcentaje, por ejemplo "80%".
public class ValorSlider : MonoBehaviour
{
    public Slider slider;
    public TextMeshProUGUI texto;

    void Awake()
    {
        if (slider != null)
            slider.onValueChanged.AddListener(Mostrar);
    }

    void OnEnable()
    {
        if (slider != null)
            Mostrar(slider.value);
    }

    void Mostrar(float valor)
    {
        if (texto != null)
            texto.text = Mathf.RoundToInt(valor * 100f) + "%";
    }
}
