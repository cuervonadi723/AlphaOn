#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using T = PlayerInventory.TipoRecurso;

// Una prueba por cada bug encontrado en la revisión final.
// Fallan con el código anterior y pasan con el arreglo.
public class PruebasRegresion : PruebaEnJuego
{
    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    // Si morías con la mochila abierta, la partida nueva arrancaba con el
    // jugador "trabado" (no podía interactuar ni golpear)
    [UnityTest]
    public IEnumerator LaMochilaNoQuedaAbiertaDeLaPartidaAnterior()
    {
        MochilaUI.MochilaAbiertaGlobal = true;   // quedó así de la partida anterior

        GameObject go = Ayuda.Crear("Mochila");
        go.SetActive(false);
        MochilaUI mochila = go.AddComponent<MochilaUI>();
        mochila.slotsInventario = new SlotMochilaUI[0];
        mochila.slotsHotbar = new SlotMochilaUI[0];
        mochila.slotsHotbarVisible = new SlotMochilaUI[0];
        mochila.items = new MochilaUI.ItemConfig[0];
        mochila.scriptsAnimacionesHerramientas = new MonoBehaviour[0];
        go.SetActive(true);
        yield return null;   // Start

        Assert.IsFalse(MochilaUI.MochilaAbiertaGlobal);
    }

    // Apretando E dos veces rapido se agarraba la misma lata dos veces
    // (el objeto se destruye con medio segundo de demora para que suene)
    [UnityTest]
    public IEnumerator LaLataNoSeAgarraDosVeces()
    {
        PlayerInventory inv = Ayuda.Inventario();
        CraftingSystem crafteo = Ayuda.Crafteo(inv);

        FoodItem lata = Ayuda.Crear("Lata").AddComponent<FoodItem>();
        lata.gameObject.AddComponent<BoxCollider>();

        lata.Recolectar(crafteo);
        yield return null;
        lata.Recolectar(crafteo);

        Assert.AreEqual(1, inv.GetResource(T.LataComida));
    }

    [UnityTest]
    public IEnumerator LaBotellaNoSeAgarraDosVeces()
    {
        PlayerInventory inv = Ayuda.Inventario();
        CraftingSystem crafteo = Ayuda.Crafteo(inv);

        BotellaAguaItem botella = Ayuda.Crear("Botella").AddComponent<BotellaAguaItem>();
        botella.gameObject.AddComponent<BoxCollider>();

        botella.Recolectar(crafteo);
        yield return null;
        botella.Recolectar(crafteo);

        Assert.AreEqual(1, inv.GetResource(T.BotellaAgua));
    }

    // Ocultar un panel que ya estaba oculto tiraba el error
    // "Coroutine couldn't be started because the game object is inactive"
    [UnityTest]
    public IEnumerator OcultarUnPanelYaOcultoNoDaError()
    {
        GameObject go = Ayuda.Crear("Panel");
        go.AddComponent<CanvasGroup>();
        UIFade fade = go.AddComponent<UIFade>();
        go.SetActive(false);
        yield return null;

        fade.Ocultar();   // si tira error, la prueba falla sola (LogAssert)
        yield return null;

        Assert.IsFalse(go.activeSelf);
    }

    // "Pico creada!" -> "¡Pico creado!"
    [UnityTest]
    public IEnumerator ElMensajeDeCrafteoConcuerdaYTieneSignoDeApertura()
    {
        PlayerInventory inv = Ayuda.Inventario();
        CraftingSystem crafteo = Ayuda.Crafteo(inv);
        crafteo.mensajeTexto = Ayuda.Crear("Mensaje").AddComponent<TextMeshProUGUI>();

        inv.AgregarRecurso(T.Rama, 2);
        inv.AgregarRecurso(T.Piedra, 2);
        crafteo.Craftear(CraftingSystem.Crafteos.Pico);
        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;

        Assert.AreEqual("¡Pico creado!", crafteo.mensajeTexto.text);
    }
}
#endif
