using UnityEngine;

public class ForzarLightingEscena : MonoBehaviour
{
    public Material skyboxJuego;
    public Light solJuego;

    public float intensidadAmbiente = 0.7f;
    public bool usarNiebla = true;
    public float densidadNiebla = 0.004f;

    void Start()
    {
        Aplicar();
    }

    // Publico: el fondo del menu (FondoMenu) lo vuelve a aplicar cuando
    // su escena pasa a ser la activa
    public void Aplicar()
    {
        if (skyboxJuego != null)
            RenderSettings.skybox = skyboxJuego;

        if (solJuego != null)
            RenderSettings.sun = solJuego;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = intensidadAmbiente;

        RenderSettings.fog = usarNiebla;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = densidadNiebla;

        DynamicGI.UpdateEnvironment();
    }
}