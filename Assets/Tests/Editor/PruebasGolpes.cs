#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using C = CraftingSystem.Crafteos;
using T = PlayerInventory.TipoRecurso;

public class PruebasGolpes : PruebaEnJuego
{
    PlayerInventory inv;
    CraftingSystem crafteo;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        inv = Ayuda.Inventario();
        crafteo = Ayuda.Crafteo(inv);
        yield break;
    }

    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    void Tener(C herramienta) { crafteo.recetas[(int)herramienta].crafteado = true; }

    // ---------- Arboles y rocas ----------

    [UnityTest]
    public IEnumerator ElArbolCaeConLosGolpesNecesariosYDaMadera()
    {
        Tener(C.Hacha);
        Tree arbol = Ayuda.Crear("Arbol").AddComponent<Tree>();
        arbol.golpesNecesarios = 3;

        arbol.Golpear(crafteo, new RaycastHit());
        arbol.Golpear(crafteo, new RaycastHit());
        Assert.AreEqual(0, inv.GetResource(T.Madera), "Con 2 golpes todavía no cae");

        arbol.Golpear(crafteo, new RaycastHit());
        yield return null;

        Assert.AreEqual(arbol.maderaQueDa, inv.GetResource(T.Madera));
        Assert.AreEqual(arbol.hojasQueDa, inv.GetResource(T.Hojas));
        Assert.IsTrue(arbol == null, "El árbol tenía que destruirse");
    }

    [UnityTest]
    public IEnumerator ConElInventarioLlenoElArbolNoSePierde()
    {
        Tener(C.Hacha);
        inv.AgregarRecurso(T.Madera, 10);
        inv.AgregarRecurso(T.Hojas, 10);

        Tree arbol = Ayuda.Crear("Arbol").AddComponent<Tree>();
        arbol.golpesNecesarios = 1;

        arbol.Golpear(crafteo, new RaycastHit());
        yield return null;

        Assert.IsTrue(arbol != null, "El árbol no tiene que desaparecer si no entra nada");
    }

    [UnityTest]
    public IEnumerator SinHachaElArbolNoAvanza()
    {
        Tree arbol = Ayuda.Crear("Arbol").AddComponent<Tree>();
        arbol.golpesNecesarios = 1;

        arbol.Golpear(crafteo, new RaycastHit());

        Assert.AreEqual(0, inv.GetResource(T.Madera));
        Assert.AreEqual(0, Ayuda.Campo<int>(arbol, "golpesActuales"));
        yield break;
    }

    [UnityTest]
    public IEnumerator LaRocaDaPiedrasYSeRompe()
    {
        Tener(C.Pico);
        RockNode roca = Ayuda.Crear("Roca").AddComponent<RockNode>();
        roca.golpesNecesarios = 2;
        int piedrasQueDa = roca.piedrasQueDa;

        roca.Golpear(crafteo, new RaycastHit());
        Assert.AreEqual(0, inv.GetResource(T.Piedra), "Con 1 golpe todavía no se rompe");

        roca.Golpear(crafteo, new RaycastHit());
        yield return null;

        Assert.AreEqual(piedrasQueDa, inv.GetResource(T.Piedra));
        Assert.IsTrue(roca == null, "La roca tenía que romperse");
    }

    [UnityTest]
    public IEnumerator LaRocaSoloDaLasPiedrasQueEntran()
    {
        Tener(C.Pico);
        inv.AgregarRecurso(T.Piedra, 9);

        RockNode roca = Ayuda.Crear("Roca").AddComponent<RockNode>();
        roca.golpesNecesarios = 1;
        roca.Golpear(crafteo, new RaycastHit());
        yield return null;

        Assert.AreEqual(10, inv.GetResource(T.Piedra));
    }

    // ---------- Golpes del jugador: stamina y tiempo entre golpes ----------

    PlayerInput jugador;
    PlayerStats stats;

    void ArmarJugador(MochilaUI.ItemID enLaMano)
    {
        GameObject go = Ayuda.Crear("Jugador");
        stats = go.AddComponent<PlayerStats>();
        stats.staminaRegen = 0f;   // asi la stamina solo cambia por los golpes
        PlayerInventory invJugador = Ayuda.Inventario(go);

        jugador = go.AddComponent<PlayerInput>();
        jugador.crafting = Ayuda.Crafteo(invJugador);
        jugador.hotbar = Ayuda.Hotbar(go, enLaMano);
    }

    void Golpear() { Ayuda.Invocar(jugador, "UsarHerramienta"); }

    [UnityTest]
    public IEnumerator CadaGolpeConHachaGastaStamina()
    {
        ArmarJugador(MochilaUI.ItemID.Hacha);
        yield return null;

        Golpear();
        Assert.AreEqual(100f - jugador.costoStaminaGolpe, stats.stamina, 0.001f);
    }

    [UnityTest]
    public IEnumerator NoSePuedeSpamearClicks()
    {
        ArmarJugador(MochilaUI.ItemID.Hacha);
        yield return null;

        Golpear();
        Golpear();
        Golpear();
        Assert.AreEqual(100f - jugador.costoStaminaGolpe, stats.stamina, 0.001f, "Los clics durante el golpe se ignoran");

        for (float fin = Time.time + (jugador.tiempoEntreGolpes + 0.1f); Time.time < fin;) yield return null;

        Golpear();
        Assert.AreEqual(100f - jugador.costoStaminaGolpe * 2f, stats.stamina, 0.001f, "Pasado el tiempo, se puede volver a golpear");
    }

    [UnityTest]
    public IEnumerator SinStaminaSeGolpeaMasLento()
    {
        ArmarJugador(MochilaUI.ItemID.Pico);
        yield return null;

        stats.stamina = 2f;
        Golpear();

        float espera = Ayuda.Campo<float>(jugador, "proximoGolpe") - Time.time;
        float esperado = jugador.tiempoEntreGolpes / jugador.velocidadCansado;

        Assert.AreEqual(esperado, espera, 0.05f, "Cansado, el tiempo entre golpes se alarga");
        Assert.AreEqual(0f, stats.stamina, 0.001f);
    }

    [UnityTest]
    public IEnumerator LaLanzaNoGastaStamina()
    {
        ArmarJugador(MochilaUI.ItemID.Lanza);
        yield return null;

        Golpear();
        Assert.AreEqual(100f, stats.stamina, 0.001f);
    }

    [UnityTest]
    public IEnumerator SinHerramientaNoHayGolpe()
    {
        ArmarJugador(MochilaUI.ItemID.Venda);
        jugador.hotbar.RecibirHotbar(new MochilaUI.ItemID?[6]);   // mano vacia
        yield return null;

        Golpear();
        Assert.AreEqual(100f, stats.stamina, 0.001f);
        Assert.AreEqual(0f, Ayuda.Campo<float>(jugador, "proximoGolpe"), "No arranca la espera entre golpes");
    }
}
#endif
