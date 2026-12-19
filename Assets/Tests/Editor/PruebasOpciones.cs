#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using A = AjustesGuardados;

// Guardado de opciones (volumen, brillo, calidad).
// Las pruebas escriben PlayerPrefs: al final se restauran los valores que tenías.
public class PruebasOpciones : PruebaEnJuego
{
    static readonly string[] CLAVES_FLOAT = { A.KEY_MUSICA, A.KEY_EFECTOS, A.KEY_BRILLO };

    float[] respaldoFloat = new float[3];
    bool[] existiaFloat = new bool[3];
    int respaldoCalidad;
    bool existiaCalidad;
    int calidadOriginal;
    float volumenOriginal;

    [OneTimeSetUp]
    public void Respaldar()
    {
        for (int i = 0; i < CLAVES_FLOAT.Length; i++)
        {
            existiaFloat[i] = PlayerPrefs.HasKey(CLAVES_FLOAT[i]);
            respaldoFloat[i] = PlayerPrefs.GetFloat(CLAVES_FLOAT[i]);
        }

        existiaCalidad = PlayerPrefs.HasKey(A.KEY_CALIDAD);
        respaldoCalidad = PlayerPrefs.GetInt(A.KEY_CALIDAD);
        calidadOriginal = QualitySettings.GetQualityLevel();
        volumenOriginal = AudioListener.volume;
    }

    [OneTimeTearDown]
    public void Restaurar()
    {
        for (int i = 0; i < CLAVES_FLOAT.Length; i++)
        {
            if (existiaFloat[i]) PlayerPrefs.SetFloat(CLAVES_FLOAT[i], respaldoFloat[i]);
            else PlayerPrefs.DeleteKey(CLAVES_FLOAT[i]);
        }

        if (existiaCalidad) PlayerPrefs.SetInt(A.KEY_CALIDAD, respaldoCalidad);
        else PlayerPrefs.DeleteKey(A.KEY_CALIDAD);

        PlayerPrefs.Save();
        QualitySettings.SetQualityLevel(calidadOriginal, true);
        AudioListener.volume = volumenOriginal;
    }

    [TearDown]
    public void Limpiar()
    {
        Ayuda.Limpiar();

        GameObject brillo = GameObject.Find("AjusteBrillo (auto)");
        if (brillo != null)
            Object.Destroy(brillo);
    }

    [UnityTest]
    public IEnumerator ElVolumenDeEfectosSeGuardaYSeAplica()
    {
        A.GuardarVolumenEfectos(0.3f);

        Assert.AreEqual(0.3f, PlayerPrefs.GetFloat(A.KEY_EFECTOS), 0.001f);
        Assert.AreEqual(0.3f, A.VolumenEfectos, 0.001f);
        Assert.AreEqual(0.3f, AudioListener.volume, 0.001f);
        yield break;
    }

    [UnityTest]
    public IEnumerator LosValoresFueraDeRangoSeRecortan()
    {
        A.GuardarVolumenEfectos(1.7f);
        Assert.AreEqual(1f, A.VolumenEfectos, 0.001f);

        A.GuardarBrillo(-0.5f);
        Assert.AreEqual(0f, A.Brillo, 0.001f);
        yield break;
    }

    [UnityTest]
    public IEnumerator ElBrilloOscureceLaPantallaYSeGuarda()
    {
        // Al entrar a Play Mode la escena de prueba ya pudo crear un panel con tu brillo guardado
        GameObject viejo;
        while ((viejo = GameObject.Find("AjusteBrillo (auto)")) != null)
            Object.DestroyImmediate(viejo);

        A.GuardarBrillo(0.2f);
        yield return null;

        Assert.AreEqual(0.2f, A.Brillo, 0.001f);

        GameObject panel = GameObject.Find("AjusteBrillo (auto)");
        Assert.IsNotNull(panel, "Tenía que crearse el panel de brillo");

        Image imagen = panel.GetComponentInChildren<Image>();
        Assert.AreEqual(A.OscuridadSegunBrillo(0.2f), imagen.color.a, 0.001f);
        Assert.IsFalse(imagen.raycastTarget, "El panel no puede bloquear los clics");

        A.GuardarBrillo(1f);
        Assert.AreEqual(0f, imagen.color.a, 0.001f, "Con brillo al máximo no oscurece");
    }

    [UnityTest]
    public IEnumerator LaOscuridadVaDeMaximaACero()
    {
        Assert.AreEqual(A.OSCURIDAD_MAXIMA, A.OscuridadSegunBrillo(0f), 0.001f);
        Assert.AreEqual(0f, A.OscuridadSegunBrillo(1f), 0.001f);
        yield break;
    }

    [UnityTest]
    public IEnumerator LaCalidadSeGuardaYSeRecortaAlRango()
    {
        int ultimo = QualitySettings.names.Length - 1;

        try
        {
            A.GuardarCalidad(99);
            Assert.AreEqual(ultimo, QualitySettings.GetQualityLevel());
            Assert.AreEqual(ultimo, PlayerPrefs.GetInt(A.KEY_CALIDAD));

            A.GuardarCalidad(2);
            Assert.AreEqual(2, QualitySettings.GetQualityLevel());
            Assert.AreEqual(2, PlayerPrefs.GetInt(A.KEY_CALIDAD));
        }
        finally
        {
            // Restaurar en el acto: si no, el editor guarda el nivel de la prueba
            // como calidad por defecto del proyecto (QualitySettings.asset)
            QualitySettings.SetQualityLevel(calidadOriginal, true);
        }
        yield break;
    }

    [UnityTest]
    public IEnumerator LosSlidersDelMenuCarganYGuardanElVolumen()
    {
        PlayerPrefs.SetFloat(A.KEY_MUSICA, 0.25f);
        PlayerPrefs.SetFloat(A.KEY_EFECTOS, 0.75f);

        GameObject go = Ayuda.Crear("AudioSettings");
        go.SetActive(false);
        AudioSettings ajustes = go.AddComponent<AudioSettings>();
        ajustes.musica = go.AddComponent<AudioSource>();
        ajustes.efectos = Ayuda.Crear("Efectos").AddComponent<AudioSource>();
        ajustes.sliderMusica = Ayuda.Crear("SliderMusica").AddComponent<Slider>();
        ajustes.sliderEfectos = Ayuda.Crear("SliderEfectos").AddComponent<Slider>();
        go.SetActive(true);
        yield return null;   // Start

        Assert.AreEqual(0.25f, ajustes.sliderMusica.value, 0.001f, "El slider muestra lo guardado");
        Assert.AreEqual(0.25f * ajustes.volumenMaximoMusica, ajustes.musica.volume, 0.001f);
        Assert.AreEqual(0.75f, ajustes.sliderEfectos.value, 0.001f);

        ajustes.CambiarVolumenMusica(0.6f);
        Assert.AreEqual(0.6f, A.VolumenMusica, 0.001f);
        Assert.AreEqual(0.6f * ajustes.volumenMaximoMusica, ajustes.musica.volume, 0.001f);
    }

    [UnityTest]
    public IEnumerator LasOpcionesDeLaPausaMuestranYGuardanLoMismo()
    {
        PlayerPrefs.SetFloat(A.KEY_EFECTOS, 0.4f);
        PlayerPrefs.SetFloat(A.KEY_BRILLO, 0.9f);

        GameObject go = Ayuda.Crear("OpcionesPausa");
        go.SetActive(false);
        OpcionesPausa opciones = go.AddComponent<OpcionesPausa>();
        opciones.sliderVolumen = Ayuda.Crear("Volumen").AddComponent<Slider>();
        opciones.sliderBrillo = Ayuda.Crear("Brillo").AddComponent<Slider>();
        go.SetActive(true);
        yield return null;

        Assert.AreEqual(0.4f, opciones.sliderVolumen.value, 0.001f);
        Assert.AreEqual(0.9f, opciones.sliderBrillo.value, 0.001f);
        Assert.AreEqual(0.4f, A.VolumenEfectos, 0.001f, "Abrir las opciones no cambia lo guardado");

        opciones.sliderVolumen.value = 0.8f;
        Assert.AreEqual(0.8f, A.VolumenEfectos, 0.001f);
        Assert.AreEqual(0.8f, AudioListener.volume, 0.001f);
    }
}
#endif
