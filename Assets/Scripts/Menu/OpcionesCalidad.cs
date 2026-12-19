using UnityEngine;

// Selector de calidad grafica del menu principal: BAJA / MEDIA / ALTA.
// (El desplegable anterior llamaba a un script que no existia y no hacia nada.)
// Se guarda y se aplica al arrancar el juego (AjustesGuardados).
public class OpcionesCalidad : MonoBehaviour
{
    public BotonEstilo[] botones;

    [Tooltip("Nivel de Quality Settings para cada boton (Medium, High, Ultra)")]
    public int[] niveles = { 2, 3, 5 };

    void OnEnable()
    {
        Marcar();
    }

    // Lo llaman los botones (con su indice: 0, 1, 2)
    public void Elegir(int indice)
    {
        if (niveles == null || indice < 0 || indice >= niveles.Length)
            return;

        AjustesGuardados.GuardarCalidad(niveles[indice]);
        Marcar();
    }

    void Marcar()
    {
        if (botones == null || niveles == null)
            return;

        // El boton cuyo nivel esta mas cerca del actual queda marcado
        int actual = QualitySettings.GetQualityLevel();
        int elegido = 0;
        int mejorDiferencia = int.MaxValue;

        for (int i = 0; i < niveles.Length; i++)
        {
            int diferencia = Mathf.Abs(niveles[i] - actual);
            if (diferencia < mejorDiferencia)
            {
                mejorDiferencia = diferencia;
                elegido = i;
            }
        }

        for (int i = 0; i < botones.Length; i++)
        {
            if (botones[i] != null)
                botones[i].SetFijo(i == elegido);
        }
    }
}
