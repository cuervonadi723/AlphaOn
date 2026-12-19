#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PruebasStamina : PruebaEnJuego
{
    PlayerStats stats;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        stats = Ayuda.Crear("Jugador").AddComponent<PlayerStats>();
        stats.staminaDrain = 50f;
        stats.staminaRegen = 50f;
        yield break;
    }

    [TearDown] public void Limpiar() { Ayuda.Limpiar(); }

    [UnityTest]
    public IEnumerator CorrerGastaStamina()
    {
        stats.isRunning = true;
        for (float fin = Time.time + (0.3f); Time.time < fin;) yield return null;

        Assert.Less(stats.stamina, 100f);
    }

    [UnityTest]
    public IEnumerator QuietoNoGastaYSeRegenera()
    {
        stats.stamina = 40f;
        stats.isRunning = false;
        for (float fin = Time.time + (0.3f); Time.time < fin;) yield return null;

        Assert.Greater(stats.stamina, 40f);
    }

    [UnityTest]
    public IEnumerator LaStaminaNoPasaDelMaximo()
    {
        stats.stamina = 99f;
        for (float fin = Time.time + (0.3f); Time.time < fin;) yield return null;

        Assert.AreEqual(stats.maxStamina, stats.stamina, 0.001f);
    }

    [UnityTest]
    public IEnumerator AgotadoNoPuedeCorrerHastaRecuperarse()
    {
        stats.stamina = 5f;
        stats.isRunning = true;
        for (float fin = Time.time + (0.3f); Time.time < fin;) yield return null;

        Assert.AreEqual(0f, stats.stamina, 0.001f);
        Assert.IsFalse(stats.PuedeCorrer(), "Recién agotado no puede correr");

        stats.isRunning = false;
        stats.staminaRegen = 10f;
        for (float fin = Time.time + (0.5f); Time.time < fin;) yield return null;   // ~5 de stamina: todavia menos de 25

        Assert.IsFalse(stats.PuedeCorrer(), "Con poca stamina sigue sin poder correr");

        stats.staminaRegen = 200f;
        for (float fin = Time.time + (0.3f); Time.time < fin;) yield return null;

        Assert.IsTrue(stats.PuedeCorrer(), "Recuperado tiene que poder correr");
    }

    [UnityTest]
    public IEnumerator GastarStaminaFrenaLaRegeneracionUnInstante()
    {
        stats.stamina = 50f;
        stats.retrasoRegeneracion = 0.8f;
        stats.GastarStamina(8f);

        Assert.AreEqual(42f, stats.stamina, 0.001f);

        for (float fin = Time.time + (0.4f); Time.time < fin;) yield return null;
        Assert.AreEqual(42f, stats.stamina, 0.001f, "Durante el retraso no se regenera");

        for (float fin = Time.time + (0.7f); Time.time < fin;) yield return null;
        Assert.Greater(stats.stamina, 42f, "Después del retraso se regenera");
    }

    [UnityTest]
    public IEnumerator GastarMasDeLoQueHayDejaEnCero()
    {
        stats.stamina = 3f;
        stats.GastarStamina(8f);

        Assert.AreEqual(0f, stats.stamina);
        Assert.IsFalse(stats.PuedeCorrer());
        yield break;
    }

    [UnityTest]
    public IEnumerator TieneStaminaComparaConElCosto()
    {
        stats.stamina = 8f;
        Assert.IsTrue(stats.TieneStamina(8f));
        Assert.IsFalse(stats.TieneStamina(8.1f));
        yield break;
    }
}
#endif
