#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Tecla H: oculta / muestra toda la UI para grabar tomas limpias
public class PruebasOcultarUI : PruebaEnJuego
{
    [TearDown]
    public void Limpiar()
    {
        if (OcultarUI.Oculta)
            OcultarUI.Alternar();

        Ayuda.Limpiar();
    }

    Canvas NuevoCanvas(string nombre, bool prendido = true)
    {
        Canvas canvas = Ayuda.Crear(nombre).AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.enabled = prendido;
        return canvas;
    }

    [UnityTest]
    public IEnumerator OcultaYVuelveAMostrarLaUI()
    {
        Canvas hud = NuevoCanvas("HUD");
        yield return null;

        OcultarUI.Alternar();
        Assert.IsTrue(OcultarUI.Oculta);
        Assert.IsFalse(hud.enabled, "El HUD tenía que ocultarse");

        OcultarUI.Alternar();
        Assert.IsFalse(OcultarUI.Oculta);
        Assert.IsTrue(hud.enabled, "El HUD tenía que volver");
    }

    [UnityTest]
    public IEnumerator UnPanelQueEstabaApagadoSigueApagadoAlMostrar()
    {
        Canvas apagado = NuevoCanvas("PanelApagado", false);
        yield return null;

        OcultarUI.Alternar();
        OcultarUI.Alternar();

        Assert.IsFalse(apagado.enabled);
    }

    [UnityTest]
    public IEnumerator LaUIQueApareceMientrasEstaOcultaTambienSeOculta()
    {
        OcultarUI.Alternar();
        yield return null;

        Canvas nuevo = NuevoCanvas("MensajeNuevo");
        yield return null;   // LateUpdate lo apaga

        Assert.IsFalse(nuevo.enabled);

        OcultarUI.Alternar();
        Assert.IsTrue(nuevo.enabled, "Al mostrar tiene que volver también lo que apareció después");
    }

    [UnityTest]
    public IEnumerator ElBrilloSeRespetaMientrasEstaOculta()
    {
        float brilloOriginal = AjustesGuardados.Brillo;

        try
        {
            AjustesGuardados.GuardarBrillo(0.3f);
            OcultarUI.Alternar();
            yield return null;

            // Queda prendido un unico Canvas: el oscurecimiento del brillo
            Canvas[] prendidos = System.Array.FindAll(Object.FindObjectsOfType<Canvas>(), c => c.enabled);
            Assert.AreEqual(1, prendidos.Length, "Solo tiene que quedar el panel de brillo");

            UnityEngine.UI.Image oscuridad = prendidos[0].GetComponentInChildren<UnityEngine.UI.Image>();
            Assert.AreEqual(AjustesGuardados.OscuridadSegunBrillo(0.3f), oscuridad.color.a, 0.001f);
            Assert.IsFalse(oscuridad.raycastTarget);
        }
        finally
        {
            AjustesGuardados.GuardarBrillo(brilloOriginal);
        }
    }

    [UnityTest]
    public IEnumerator AlPausarLaUIVuelveSola()
    {
        Canvas hud = NuevoCanvas("HUD");
        yield return null;

        OcultarUI.Alternar();
        Assert.IsFalse(hud.enabled);

        MenuPausa.JuegoPausado = true;
        yield return null;

        Assert.IsFalse(OcultarUI.Oculta);
        Assert.IsTrue(hud.enabled, "Con la pausa abierta la UI tiene que verse");
    }

    [UnityTest]
    public IEnumerator SigueOcultaAlCambiarDeEscena()
    {
        OcultarUI.Alternar();

        SceneManager.LoadScene("MainMenu");
        for (float fin = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < fin;) yield return null;

        Assert.IsTrue(OcultarUI.Oculta);

        foreach (Canvas c in Object.FindObjectsOfType<Canvas>())
            if (c.enabled)
                Assert.AreEqual("BrilloGrabacion (auto)", c.gameObject.name, "Quedó UI visible en el menú: " + c.name);

        OcultarUI.Alternar();

        Canvas pantalla = System.Array.Find(Object.FindObjectsOfType<Canvas>(true), c => c.name == "Pantalla");
        Assert.IsNotNull(pantalla, "Falta el Canvas del menú");
        Assert.IsTrue(pantalla.enabled, "El menú tenía que volver a verse");
    }
}
#endif
