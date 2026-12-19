#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Pruebas de humo con las escenas reales: que carguen sin errores
// (cualquier error o excepcion en la consola hace fallar la prueba)
// y que los flujos principales (pausa, final, muerte, menu) funcionen de punta a punta.
public class PruebasEscenas : PruebaEnJuego
{
    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    [UnityTest]
    public IEnumerator ElJuegoCargaSinErrores()
    {
        SceneManager.LoadScene("SampleScene");
        for (float fin = Time.realtimeSinceStartup + (3f); Time.realtimeSinceStartup < fin;) yield return null;

        Assert.IsNotNull(Object.FindObjectOfType<PlayerInput>(), "Falta el jugador");
        Assert.IsNotNull(Object.FindObjectOfType<MenuPausa>(), "Falta el menú de pausa");
        Assert.IsNotNull(Object.FindObjectOfType<CraftingSystem>(), "Falta el crafteo");
        Assert.IsNotNull(Object.FindObjectOfType<ProgresoAntena>(), "Falta ProgresoAntena");
        Assert.IsFalse(MenuPausa.InputBloqueado);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator ElMenuCargaConElBosqueDeFondo()
    {
        SceneManager.LoadScene("MainMenu");
        for (float fin = Time.realtimeSinceStartup + (1f); Time.realtimeSinceStartup < fin;) yield return null;

        float t = 0f;
        while (Object.FindObjectOfType<CamaraTomas>() == null && t < 20f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        Assert.IsNotNull(Object.FindObjectOfType<CamaraTomas>(), "No se cargó la escena del fondo (MenuFondo)");
        Assert.IsNotNull(Object.FindObjectOfType<MenuManager>());

        for (float fin = Time.realtimeSinceStartup + (3f); Time.realtimeSinceStartup < fin;) yield return null;   // que corran las tomas un rato
    }

    [UnityTest]
    public IEnumerator LaPausaDelJuegoAbreElMenuNuevo()
    {
        SceneManager.LoadScene("SampleScene");
        for (float fin = Time.realtimeSinceStartup + (2f); Time.realtimeSinceStartup < fin;) yield return null;

        MenuPausa menu = Object.FindObjectOfType<MenuPausa>();
        menu.Pausar();
        for (float fin = Time.realtimeSinceStartup + (0.5f); Time.realtimeSinceStartup < fin;) yield return null;

        Assert.IsTrue(menu.panelPausa.activeInHierarchy);
        Assert.AreEqual("MenuPausa_UI", menu.panelPausa.name, "Tiene que usar el menú de pausa nuevo");
        Assert.AreEqual(0f, Time.timeScale);

        menu.AbrirOpciones();
        Assert.IsTrue(menu.panelOpciones.activeSelf);
        menu.PedirSalir();
        Assert.IsTrue(menu.panelConfirmar.activeSelf);
        menu.MostrarPrincipal();

        menu.Reanudar();
        Assert.IsFalse(menu.panelPausa.activeInHierarchy);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator ElFinalMuestraLaPantallaYVuelveAlMenu()
    {
        SceneManager.LoadScene("SampleScene");
        for (float fin = Time.realtimeSinceStartup + (2f); Time.realtimeSinceStartup < fin;) yield return null;

        DormirInteraccion cama = Object.FindObjectOfType<DormirInteraccion>(true);
        Assert.IsNotNull(cama, "Falta DormirInteraccion");

        Ayuda.Invocar(cama, "TerminarJuego");

        Assert.IsTrue(MenuPausa.JuegoTerminado);
        Assert.AreEqual(0f, Time.timeScale);

        PantallaFinal pantalla = Object.FindObjectOfType<PantallaFinal>();
        Assert.IsNotNull(pantalla, "La pantalla final nueva no se activó");

        // Esperar a que termine la animacion de entrada (en tiempo real)
        for (float fin = Time.realtimeSinceStartup + (6f); Time.realtimeSinceStartup < fin;) yield return null;

        Assert.AreEqual(1f, pantalla.grupo.alpha, 0.01f);
        Assert.IsTrue(pantalla.boton.interactable, "El botón tenía que quedar habilitado");
        Assert.IsTrue(ControlCursor.NecesitaCursor());

        pantalla.VolverAlMenu();
        for (float fin = Time.realtimeSinceStartup + (10f); SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartup < fin;) yield return null;

        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
        Assert.IsFalse(MenuPausa.JuegoTerminado);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator AlMorirVuelveAlMenuYLaPartidaNuevaArrancaLimpia()
    {
        SceneManager.LoadScene("SampleScene");
        for (float fin = Time.realtimeSinceStartup + (2f); Time.realtimeSinceStartup < fin;) yield return null;

        // Muere con la mochila abierta (caso del bug de la mochila trabada)
        MochilaUI.MochilaAbiertaGlobal = true;
        Object.FindObjectOfType<PlayerStats>().health = 0f;

        for (float fin = Time.realtimeSinceStartup + (10f); SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartup < fin;) yield return null;
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);

        SceneManager.LoadScene("SampleScene");
        for (float fin = Time.realtimeSinceStartup + (2f); Time.realtimeSinceStartup < fin;) yield return null;

        Assert.IsFalse(MochilaUI.MochilaAbiertaGlobal, "La mochila quedó abierta de la partida anterior");
        Assert.IsFalse(MenuPausa.InputBloqueado);
        Assert.IsFalse(AudioListener.pause);
        Assert.AreEqual(1f, Time.timeScale);
    }
}
#endif
