#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using C = CraftingSystem.Crafteos;

// Bug: cuando el golpe rompia el arbol o la roca, el hacha / pico quedaba trabado
// en la pose del golpe. Al romperse se actualiza la mochila, la hotbar apagaba y
// volvia a prender la herramienta a mitad de la animacion, y el Animator tomaba
// la pose del golpe como la "normal".
public class PruebasHerramientaEnMano : PruebaEnJuego
{
    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    // ---------- Con la escena real: el caso exacto del bug ----------

    [UnityTest]
    public IEnumerator ElHachaVuelveALaPoseNormalCuandoElGolpeRompeElArbol()
    {
        yield return EnLaMano(MochilaUI.ItemID.Hacha, C.Hacha);
        if (herramienta == null) yield break;

        // Un arbol de un golpe, justo delante de la camara
        Tree arbol = Delante<Tree>("Arbol");
        arbol.golpesNecesarios = 1;

        yield return GolpearYVerificar(() => arbol == null, "El árbol tenía que romperse con el golpe");
    }

    [UnityTest]
    public IEnumerator ElPicoVuelveALaPoseNormalCuandoElGolpeRompeLaRoca()
    {
        yield return EnLaMano(MochilaUI.ItemID.Pico, C.Pico);
        if (herramienta == null) yield break;

        RockNode roca = Delante<RockNode>("Roca");
        roca.golpesNecesarios = 1;

        yield return GolpearYVerificar(() => roca == null, "La roca tenía que romperse con el golpe");
    }

    // ---------- Cada mitad del arreglo por separado ----------

    // Si la herramienta se apaga a mitad del golpe, vuelve a la pose de reposo
    [UnityTest]
    public IEnumerator AlApagarseAMitadDelGolpeVuelveAlReposo()
    {
        GameObject go = Ayuda.Crear("Herramienta");
        go.transform.localPosition = new Vector3(0.3f, -0.2f, 0.5f);
        go.transform.localRotation = Quaternion.Euler(10f, 20f, 0f);
        go.AddComponent<ReproducirAnimacionHerramienta>();   // Awake guarda el reposo
        yield return null;

        Vector3 posicion = go.transform.localPosition;
        Quaternion rotacion = go.transform.localRotation;

        // "A mitad del golpe"
        go.transform.localPosition += new Vector3(0f, 0.4f, -0.3f);
        go.transform.localRotation *= Quaternion.Euler(-70f, 0f, 15f);

        go.SetActive(false);
        go.SetActive(true);

        Assert.Less(Vector3.Distance(posicion, go.transform.localPosition), 0.0001f);
        Assert.Less(Quaternion.Angle(rotacion, go.transform.localRotation), 0.01f);
    }

    // Actualizar la hotbar con la misma herramienta no la apaga ni la vuelve a prender
    [UnityTest]
    public IEnumerator ActualizarLaHotbarNoApagaLaHerramientaQueSigueEnLaMano()
    {
        GameObject jugador = Ayuda.Crear("Jugador");
        GameObject hacha = Ayuda.Crear("Hacha");
        GameObject pico = Ayuda.Crear("Pico");

        HotbarUI hotbar = jugador.AddComponent<HotbarUI>();
        hotbar.slots = new UnityEngine.UI.Image[0];
        hotbar.itemsHotbar = new[]
        {
            new HotbarUI.ItemHotbar { itemID = MochilaUI.ItemID.Hacha, objetoEnMano = hacha },
            new HotbarUI.ItemHotbar { itemID = MochilaUI.ItemID.Pico, objetoEnMano = pico },
        };

        MochilaUI.ItemID?[] items = new MochilaUI.ItemID?[6];
        items[0] = MochilaUI.ItemID.Hacha;
        hotbar.RecibirHotbar(items);
        yield return null;

        Assert.IsTrue(hacha.activeSelf);
        Assert.IsFalse(pico.activeSelf);

        // Marca: si el hacha se apaga y se prende, la pose se resetea; con un
        // componente que cuenta los OnDisable se ve directo
        hacha.AddComponent<ContadorApagados>();
        hotbar.RecibirHotbar(items);   // lo que pasa al romper un arbol

        Assert.AreEqual(0, hacha.GetComponent<ContadorApagados>().apagados, "El hacha no se tenía que apagar");
        Assert.IsTrue(hacha.activeSelf);
    }

    // ---------- Ayuda ----------

    GameObject herramienta;
    PlayerInput jugadorEscena;
    Vector3 posicionNormal;
    Quaternion rotacionNormal;

    // Carga el juego y pone la herramienta en la mano como lo hace el jugador:
    // crafteada -> aparece en la mochila -> se pasa al primer slot de la hotbar
    IEnumerator EnLaMano(MochilaUI.ItemID item, C crafteo)
    {
        herramienta = null;
        SceneManager.LoadScene("SampleScene");
        for (float fin = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < fin;) yield return null;

        jugadorEscena = Object.FindObjectOfType<PlayerInput>();
        MochilaUI mochila = Object.FindObjectOfType<MochilaUI>();
        Assert.IsNotNull(jugadorEscena, "Falta el jugador");
        Assert.IsNotNull(mochila, "Falta la mochila");

        jugadorEscena.crafting.recetas[(int)crafteo].crafteado = true;
        mochila.ActualizarUI();

        MochilaUI.ItemID?[] inventario = Ayuda.Campo<MochilaUI.ItemID?[]>(mochila, "inventario");
        int indice = System.Array.FindIndex(inventario, x => x.HasValue && x.Value == item);
        Assert.GreaterOrEqual(indice, 0, "La herramienta no apareció en la mochila");

        mochila.ClickSlot(false, indice);
        mochila.ClickSlot(true, 0);
        jugadorEscena.hotbar.selectedSlot = 0;
        Ayuda.Invocar(jugadorEscena.hotbar, "ActualizarObjetoEnMano");

        foreach (HotbarUI.ItemHotbar h in jugadorEscena.hotbar.itemsHotbar)
            if (h.itemID == item)
                herramienta = h.objetoEnMano;

        Assert.IsNotNull(herramienta, "No encontré el objeto en mano de " + item);
        Assert.IsTrue(herramienta.activeInHierarchy, "La herramienta no quedó en la mano");

        // Unos frames en reposo antes de medir la pose normal
        for (int i = 0; i < 10; i++) yield return null;

        posicionNormal = herramienta.transform.localPosition;
        rotacionNormal = herramienta.transform.localRotation;
    }

    T Delante<T>(string nombre) where T : Component
    {
        Transform cam = Camera.main.transform;
        GameObject go = Ayuda.Crear(nombre);
        go.transform.position = cam.position + cam.forward * 1.5f;
        go.AddComponent<BoxCollider>();
        Physics.SyncTransforms();
        return go.AddComponent<T>();
    }

    IEnumerator GolpearYVerificar(System.Func<bool> seRompio, string mensajeRompio)
    {
        Ayuda.Invocar(jugadorEscena, "UsarHerramienta");

        // Golpe completo (impacto a los 0,18 s, la animacion dura 0,34 s) y un margen
        for (float fin = Time.time + 1f; Time.time < fin;) yield return null;

        Assert.IsTrue(seRompio(), mensajeRompio);
        Assert.IsTrue(herramienta.activeInHierarchy, "La herramienta tiene que seguir en la mano");

        float distancia = Vector3.Distance(posicionNormal, herramienta.transform.localPosition);
        float angulo = Quaternion.Angle(rotacionNormal, herramienta.transform.localRotation);

        Assert.Less(distancia, 0.001f, "La herramienta quedó trabada fuera de su posición (" + distancia + " m)");
        Assert.Less(angulo, 0.5f, "La herramienta quedó trabada girada (" + angulo + "°)");
    }
}

// Cuenta cuantas veces se apago el objeto (solo para las pruebas)
public class ContadorApagados : MonoBehaviour
{
    public int apagados;
    void OnDisable() { apagados++; }
}
#endif
