using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProgresoAntena : MonoBehaviour
{
    public static ProgresoAntena instance;

    public bool tieneBidon = false;
    public bool tieneCombustible = false;
    public bool tieneFusibles = false;

    public bool generadorConCombustible = false;
    public bool fusiblesInstalados = false;
    public bool generadorEncendido = false;
    public bool puedeRevisarCamioneta = false;
    public bool debeDormir = false;
    public bool yaDurmio = false;

    private static bool avisoMostrado = false;

    void Awake()
    {
        instance = this;
        avisoMostrado = false;
    }

    // Para los scripts que dependen del progreso (bidon, camioneta, generador, tablero).
    // Si falta ProgresoAntena en la escena, avisa UNA vez con un error claro
    // en vez de tirar NullReferenceException en cada interaccion.
    public static bool Disponible(string quien)
    {
        if (instance != null)
            return true;

        if (!avisoMostrado)
        {
            Debug.LogError("Falta un objeto con ProgresoAntena en la escena (lo necesita " + quien + ").");
            avisoMostrado = true;
        }

        return false;
    }
}