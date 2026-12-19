#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using C = CraftingSystem.Crafteos;
using T = PlayerInventory.TipoRecurso;

public class PruebasCrafteo : PruebaEnJuego
{
    PlayerInventory inv;
    CraftingSystem crafteo;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        inv = Ayuda.Inventario();
        crafteo = Ayuda.Crafteo(inv, tiempoCrafteo: 0.2f);
        yield break;
    }

    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    [UnityTest]
    public IEnumerator CraftearGastaMaterialesYDaLaHerramienta()
    {
        inv.AgregarRecurso(T.Rama, 2);
        inv.AgregarRecurso(T.Piedra, 1);

        Assert.IsTrue(crafteo.Craftear(C.Hacha), "Tenía que arrancar el crafteo");
        Assert.IsTrue(crafteo.EstaCrafteando);

        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;

        Assert.IsFalse(crafteo.EstaCrafteando);
        Assert.IsTrue(crafteo.EstaCrafteado(C.Hacha));
        Assert.AreEqual(0, inv.GetResource(T.Rama));
        Assert.AreEqual(0, inv.GetResource(T.Piedra));
    }

    [UnityTest]
    public IEnumerator SinMaterialesNoArranca()
    {
        inv.AgregarRecurso(T.Rama, 1);

        Assert.IsFalse(crafteo.Craftear(C.Hacha));
        Assert.IsFalse(crafteo.EstaCrafteando);
        Assert.AreEqual(1, inv.GetResource(T.Rama), "No tiene que gastar nada");
        yield break;
    }

    [UnityTest]
    public IEnumerator NoSePuedenCraftearDosCosasALaVez()
    {
        inv.AgregarRecurso(T.Rama, 10);
        inv.AgregarRecurso(T.Piedra, 10);

        Assert.IsTrue(crafteo.Craftear(C.Hacha));
        Assert.IsFalse(crafteo.Craftear(C.Pico), "El segundo crafteo tenía que rechazarse");
        yield break;
    }

    [UnityTest]
    public IEnumerator NoSeCrafteaDosVecesLaMismaHerramienta()
    {
        inv.AgregarRecurso(T.Rama, 10);
        inv.AgregarRecurso(T.Piedra, 10);

        crafteo.Craftear(C.Hacha);
        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;

        Assert.IsFalse(crafteo.Craftear(C.Hacha));
        Assert.AreEqual(8, inv.GetResource(T.Rama), "Solo se gastó el primer crafteo");
    }

    [UnityTest]
    public IEnumerator SiSeGastanLosMaterialesDuranteLaEsperaNoSeCrea()
    {
        inv.AgregarRecurso(T.Rama, 2);
        inv.AgregarRecurso(T.Piedra, 1);

        crafteo.Craftear(C.Hacha);
        inv.RemoveResource(T.Piedra, 1);

        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;

        Assert.IsFalse(crafteo.EstaCrafteado(C.Hacha));
        Assert.IsFalse(crafteo.EstaCrafteando, "Tiene que quedar libre para craftear otra cosa");
        Assert.AreEqual(2, inv.GetResource(T.Rama), "No tiene que gastar las ramas");
    }

    [UnityTest]
    public IEnumerator AvisaCuandoTerminaElCrafteo()
    {
        inv.AgregarRecurso(T.Rama, 2);
        inv.AgregarRecurso(T.Piedra, 1);

        int avisos = 0;
        crafteo.CrafteoTerminado += () => avisos++;

        crafteo.Craftear(C.Hacha);
        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;

        Assert.AreEqual(1, avisos);
    }

    [UnityTest]
    public IEnumerator LaVendaSeSumaAlInventarioYSePuedeRepetir()
    {
        inv.AgregarRecurso(T.Tela, 2);
        inv.AgregarRecurso(T.Aloe, 2);

        crafteo.Craftear(C.Venda);
        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;
        Assert.IsTrue(crafteo.Craftear(C.Venda), "La venda se puede craftear más de una vez");
        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;

        Assert.AreEqual(2, inv.GetResource(T.Venda));
        Assert.AreEqual(0, inv.GetResource(T.Tela));
    }

    [UnityTest]
    public IEnumerator LaFogataPrendeElObjetoDeLaCasa()
    {
        GameObject fogata = Ayuda.Crear("Fogata");
        fogata.SetActive(false);
        crafteo.fogataEnCasa = fogata;

        inv.AgregarRecurso(T.Madera, 3);
        inv.AgregarRecurso(T.Piedra, 3);

        crafteo.Craftear(C.Fogata);
        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;

        Assert.IsTrue(fogata.activeSelf);
    }

    [UnityTest]
    public IEnumerator LaPausaFrenaElCrafteo()
    {
        inv.AgregarRecurso(T.Rama, 2);
        inv.AgregarRecurso(T.Piedra, 1);

        crafteo.Craftear(C.Hacha);
        Time.timeScale = 0f;
        for (float fin = Time.realtimeSinceStartup + (0.4f); Time.realtimeSinceStartup < fin;) yield return null;

        Assert.IsTrue(crafteo.EstaCrafteando, "En pausa el crafteo no avanza");
        Assert.IsFalse(crafteo.EstaCrafteado(C.Hacha));

        Time.timeScale = 1f;
        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;
        Assert.IsTrue(crafteo.EstaCrafteado(C.Hacha));
    }
}
#endif
