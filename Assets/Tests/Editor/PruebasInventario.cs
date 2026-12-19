#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using T = PlayerInventory.TipoRecurso;

public class PruebasInventario : PruebaEnJuego
{
    PlayerInventory inv;

    [UnitySetUp] public IEnumerator Preparar() { inv = Ayuda.Inventario(maximo: 10); yield break; }
    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    [UnityTest]
    public IEnumerator AgregarSumaLaCantidad()
    {
        Assert.AreEqual(3, inv.AgregarRecurso(T.Madera, 3));
        Assert.AreEqual(3, inv.GetResource(T.Madera));
        yield break;
    }

    [UnityTest]
    public IEnumerator AgregarNoPasaDelMaximoYDevuelveLoQueEntro()
    {
        inv.AgregarRecurso(T.Piedra, 8);

        Assert.AreEqual(2, inv.AgregarRecurso(T.Piedra, 5), "Solo entran 2 de las 5");
        Assert.AreEqual(10, inv.GetResource(T.Piedra));
        Assert.AreEqual(0, inv.EspacioDisponible(T.Piedra));
        yield break;
    }

    [UnityTest]
    public IEnumerator AddResourceDevuelveFalseSiEstaLleno()
    {
        inv.AgregarRecurso(T.Rama, 10);
        Assert.IsFalse(inv.AddResource(T.Rama, 1));
        Assert.AreEqual(10, inv.GetResource(T.Rama));
        yield break;
    }

    [UnityTest]
    public IEnumerator QuitarNuncaDejaNegativos()
    {
        inv.AgregarRecurso(T.Tela, 2);
        inv.RemoveResource(T.Tela, 5);
        Assert.AreEqual(0, inv.GetResource(T.Tela));
        yield break;
    }

    [UnityTest]
    public IEnumerator HasResourceComparaConLaCantidad()
    {
        inv.AgregarRecurso(T.Aloe, 2);
        Assert.IsTrue(inv.HasResource(T.Aloe, 2));
        Assert.IsFalse(inv.HasResource(T.Aloe, 3));
        yield break;
    }

    [UnityTest]
    public IEnumerator CantidadesNoPositivasNoAgregan()
    {
        Assert.AreEqual(0, inv.AgregarRecurso(T.Madera, 0));
        Assert.AreEqual(0, inv.AgregarRecurso(T.Madera, -3));
        Assert.AreEqual(0, inv.GetResource(T.Madera));
        yield break;
    }

    [UnityTest]
    public IEnumerator RecursoQueNoEstaEnElInventarioDevuelveCero()
    {
        inv.recursos = new PlayerInventory.RecursoInventario[0];
        Assert.AreEqual(0, inv.GetResource(T.Madera));
        Assert.AreEqual(0, inv.AgregarRecurso(T.Madera, 3));
        Assert.AreEqual(0, inv.GetMaxResource(T.Madera));
        yield break;
    }
}
#endif
