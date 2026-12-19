#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PruebasPausa : PruebaEnJuego
{
    MenuPausa menu;
    GameObject panel;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        GameObject go = Ayuda.Crear("MenuPausa");
        panel = Ayuda.Crear("PanelPausa");
        go.SetActive(false);
        menu = go.AddComponent<MenuPausa>();
        menu.panelPausa = panel;
        go.SetActive(true);

        yield return null;   // corre Start
    }

    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    [UnityTest]
    public IEnumerator AlEmpezarNoEstaPausado()
    {
        Assert.IsFalse(MenuPausa.JuegoPausado);
        Assert.IsFalse(panel.activeSelf);
        Assert.AreEqual(1f, Time.timeScale);
        yield break;
    }

    [UnityTest]
    public IEnumerator PausarCongelaElJuegoYElAudio()
    {
        menu.Pausar();

        Assert.IsTrue(MenuPausa.JuegoPausado);
        Assert.IsTrue(MenuPausa.InputBloqueado);
        Assert.IsTrue(panel.activeSelf);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(AudioListener.pause, "Los sonidos del juego se pausan");
        yield break;
    }

    [UnityTest]
    public IEnumerator ReanudarDevuelveTodoComoEstaba()
    {
        menu.Pausar();
        menu.Reanudar();

        Assert.IsFalse(MenuPausa.JuegoPausado);
        Assert.IsFalse(MenuPausa.InputBloqueado);
        Assert.IsFalse(panel.activeSelf);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause);
        yield break;
    }

    [UnityTest]
    public IEnumerator EnLaPantallaFinalNoSePuedePausar()
    {
        MenuPausa.JuegoTerminado = true;
        menu.Pausar();

        Assert.IsFalse(MenuPausa.JuegoPausado);
        Assert.IsFalse(panel.activeSelf);
        yield break;
    }

    [UnityTest]
    public IEnumerator ConLaMochilaAbiertaLaPausaPideElCursor()
    {
        MochilaUI.MochilaAbiertaGlobal = true;
        Assert.IsTrue(ControlCursor.NecesitaCursor());

        MochilaUI.MochilaAbiertaGlobal = false;
        Assert.IsFalse(ControlCursor.NecesitaCursor());

        menu.Pausar();
        Assert.IsTrue(ControlCursor.NecesitaCursor());
        yield break;
    }

    [UnityTest]
    public IEnumerator LosSonidosDeLaInterfazSiguenSonandoEnPausa()
    {
        GameObject go = Ayuda.Crear("Boton");
        AudioSource fuente = go.AddComponent<AudioSource>();
        go.AddComponent<ButtonHoverSound>().audioSource = fuente;
        yield return null;   // Start configura el AudioSource

        Assert.IsTrue(fuente.ignoreListenerPause);
    }
}
#endif
