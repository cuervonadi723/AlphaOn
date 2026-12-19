#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Las pruebas estan en una carpeta Editor (assembly Assembly-CSharp-Editor) porque
// ese assembly SIEMPRE tiene NUnit y el Test Runner: asi el proyecto compila aunque
// las pruebas de PlayMode no esten activadas, y nunca llegan a la build.
// Para probar el juego de verdad (Update, Start, corrutinas, escenas), cada prueba
// entra en Play Mode antes de empezar.
//
// Durante la corrida se desactiva la recarga de dominio al entrar a Play Mode
// (si no, la recarga corta cada prueba a la mitad). Al terminar se restaura tu configuracion.
// Importante: en este modo las pruebas solo pueden hacer "yield return null";
// las esperas se hacen con un for que mira Time.time o Time.realtimeSinceStartup.
[SetUpFixture]
public class ConfiguracionPruebas
{
    bool opcionesActivadas;
    UnityEditor.EnterPlayModeOptions opciones;

    [OneTimeSetUp]
    public void Antes()
    {
        opcionesActivadas = UnityEditor.EditorSettings.enterPlayModeOptionsEnabled;
        opciones = UnityEditor.EditorSettings.enterPlayModeOptions;

        UnityEditor.EditorSettings.enterPlayModeOptionsEnabled = true;
        UnityEditor.EditorSettings.enterPlayModeOptions = UnityEditor.EnterPlayModeOptions.DisableDomainReload;
    }

    [OneTimeTearDown]
    public void Despues()
    {
        UnityEditor.EditorSettings.enterPlayModeOptionsEnabled = opcionesActivadas;
        UnityEditor.EditorSettings.enterPlayModeOptions = opciones;
    }
}

public abstract class PruebaEnJuego
{
    [UnitySetUp]
    public IEnumerator EntrarEnPlayMode()
    {
        if (!Application.isPlaying)
            yield return new EnterPlayMode(false);
    }

    // Al terminar, vuelve al editor: el Test Runner necesita estar fuera de Play Mode
    // para cerrar la corrida y escribir los resultados
    [UnityTearDown]
    public IEnumerator SalirDePlayMode()
    {
        if (Application.isPlaying)
            yield return new ExitPlayMode();
    }
}

// Ayuda para las pruebas de PlayMode: arma objetos de juego minimos
// (inventario, crafteo, jugador, hotbar) sin depender de la escena.
public static class Ayuda
{
    static readonly List<GameObject> creados = new List<GameObject>();

    public static GameObject Crear(string nombre)
    {
        GameObject go = new GameObject("[Prueba] " + nombre);
        creados.Add(go);
        return go;
    }

    // Se llama en el TearDown de cada prueba
    public static void Limpiar()
    {
        foreach (GameObject go in creados)
            if (go != null)
                Object.Destroy(go);

        creados.Clear();

        Time.timeScale = 1f;
        AudioListener.pause = false;
        MenuPausa.JuegoPausado = false;
        MenuPausa.JuegoTerminado = false;
        MochilaUI.MochilaAbiertaGlobal = false;
        LibroCrafteoUI.LibroAbiertoGlobal = false;
    }

    // Inventario con todos los recursos y un maximo de 10 cada uno
    public static PlayerInventory Inventario(GameObject go = null, int maximo = 10)
    {
        if (go == null)
            go = Crear("Inventario");

        PlayerInventory inv = go.AddComponent<PlayerInventory>();
        System.Array tipos = System.Enum.GetValues(typeof(PlayerInventory.TipoRecurso));
        inv.recursos = new PlayerInventory.RecursoInventario[tipos.Length];

        for (int i = 0; i < tipos.Length; i++)
        {
            inv.recursos[i] = new PlayerInventory.RecursoInventario
            {
                tipo = (PlayerInventory.TipoRecurso)tipos.GetValue(i),
                cantidad = 0,
                maximo = maximo
            };
        }

        return inv;
    }

    // CraftingSystem con las 6 recetas en el orden del enum Crafteos
    public static CraftingSystem Crafteo(PlayerInventory inv, float tiempoCrafteo = 0.2f, GameObject go = null)
    {
        if (go == null)
            go = Crear("Crafteo");

        CraftingSystem c = go.AddComponent<CraftingSystem>();
        c.inventory = inv;
        c.tiempoCrafteo = tiempoCrafteo;

        var R = PlayerInventory.TipoRecurso.Rama;
        var P = PlayerInventory.TipoRecurso.Piedra;
        var M = PlayerInventory.TipoRecurso.Madera;
        var T = PlayerInventory.TipoRecurso.Tela;
        var A = PlayerInventory.TipoRecurso.Aloe;
        var H = PlayerInventory.TipoRecurso.Hojas;

        c.recetas = new CraftingSystem.Receta[]
        {
            Receta("Hacha", new[] { R, P }, new[] { 2, 1 }),
            Receta("Pico", new[] { R, P }, new[] { 2, 2 }),
            Receta("Lanza", new[] { R, P }, new[] { 3, 1 }),
            Receta("Fogata", new[] { M, P }, new[] { 3, 3 }),
            Receta("Cama", new[] { M, H }, new[] { 4, 5 }),
            Receta("Venda", new[] { T, A }, new[] { 1, 1 }),
        };

        return c;
    }

    static CraftingSystem.Receta Receta(string nombre, PlayerInventory.TipoRecurso[] r, int[] c)
    {
        return new CraftingSystem.Receta { nombre = nombre, recursos = r, cantidades = c, craftingKey = KeyCode.None };
    }

    // Hotbar sin parte visual, con estos items en los slots (el slot 0 queda seleccionado)
    public static HotbarUI Hotbar(GameObject go, params MochilaUI.ItemID[] items)
    {
        HotbarUI hotbar = go.AddComponent<HotbarUI>();
        hotbar.slots = new Image[0];
        hotbar.itemsHotbar = new HotbarUI.ItemHotbar[0];

        MochilaUI.ItemID?[] slots = new MochilaUI.ItemID?[6];
        for (int i = 0; i < items.Length && i < slots.Length; i++)
            slots[i] = items[i];

        hotbar.RecibirHotbar(slots);
        return hotbar;
    }

    // ---------- Reflexion (metodos y campos privados) ----------

    const BindingFlags TODO = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static object Invocar(object objeto, string metodo, params object[] args)
    {
        MethodInfo m = objeto.GetType().GetMethod(metodo, TODO);
        if (m == null)
            throw new MissingMethodException(objeto.GetType().Name + "." + metodo);
        return m.Invoke(objeto, args);
    }

    public static T Campo<T>(object objeto, string campo)
    {
        FieldInfo f = objeto.GetType().GetField(campo, TODO);
        if (f == null)
            throw new MissingFieldException(objeto.GetType().Name + "." + campo);
        return (T)f.GetValue(objeto);
    }

    class MissingMethodException : System.Exception { public MissingMethodException(string m) : base("No existe el método " + m) { } }
    class MissingFieldException : System.Exception { public MissingFieldException(string m) : base("No existe el campo " + m) { } }
}
#endif
