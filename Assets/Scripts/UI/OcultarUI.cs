using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tecla H: oculta y vuelve a mostrar TODA la interfaz (menu principal y juego),
// para grabar tomas limpias. Tambien apaga el outline de los objetos y, en el menu, el cursor.
//
// Se crea sola al arrancar (tambien en la build) y sobrevive a los cambios de escena:
// si la UI esta oculta y se carga otra escena, la UI nueva tambien queda oculta.
//
// - Solo se apagan los Canvas que estaban prendidos, y al mostrar se prenden SOLO esos
//   (un panel que estaba apagado a proposito sigue apagado).
// - El brillo elegido se respeta: mientras esta oculta se muestra un panel de brillo propio,
//   porque en el menu el oscurecimiento esta adentro del mismo Canvas que los botones.
// - Al pausar o en la pantalla final la UI vuelve sola (si no, el menu seria invisible).
public class OcultarUI : MonoBehaviour
{
    public const KeyCode TECLA = KeyCode.H;
    const string NOMBRE_BRILLO = "BrilloGrabacion (auto)";

    public static bool Oculta { get; private set; }

    static OcultarUI instancia;

    readonly List<Canvas> apagados = new List<Canvas>();
    Image brillo;
    bool cursorOcultadoPorMi;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        // Sin recargar el dominio (Enter Play Mode Options) los static sobreviven entre Plays
        Oculta = false;

        if (instancia != null)
            return;

        GameObject objeto = new GameObject("OcultarUI (auto)");
        DontDestroyOnLoad(objeto);
        instancia = objeto.AddComponent<OcultarUI>();
    }

    // Lo mismo que apretar H (lo usan tambien las pruebas)
    public static void Alternar()
    {
        if (instancia == null)
            Crear();

        if (Oculta)
            instancia.Mostrar();
        else
            instancia.Ocultar();
    }

    static bool HayMenuAbierto()
    {
        return MenuPausa.JuegoPausado || MenuPausa.JuegoTerminado;
    }

    void Update()
    {
        if (Input.GetKeyDown(TECLA) && !HayMenuAbierto())
            Alternar();
    }

    void LateUpdate()
    {
        if (!Oculta)
            return;

        // La pausa o el final necesitan verse para poder usarlos
        if (HayMenuAbierto())
        {
            Mostrar();
            return;
        }

        // Canvas que aparecieron despues (escena nueva, panel de brillo del juego...)
        ApagarCanvasPrendidos();

        if (brillo != null)
            brillo.color = new Color(0f, 0f, 0f, AjustesGuardados.OscuridadSegunBrillo(AjustesGuardados.Brillo));

        // En el menu el cursor queda libre: que no aparezca en la toma
        if (Cursor.lockState == CursorLockMode.None && Cursor.visible)
        {
            Cursor.visible = false;
            cursorOcultadoPorMi = true;
        }
    }

    void Ocultar()
    {
        Oculta = true;
        apagados.Clear();
        CrearBrillo();
        ApagarCanvasPrendidos();
    }

    void Mostrar()
    {
        Oculta = false;

        foreach (Canvas canvas in apagados)
        {
            if (canvas != null)   // los de una escena que ya se descargo no estan mas
                canvas.enabled = true;
        }

        apagados.Clear();

        if (brillo != null)
            Destroy(brillo.canvas.gameObject);

        brillo = null;

        if (cursorOcultadoPorMi && Cursor.lockState == CursorLockMode.None)
            Cursor.visible = true;

        cursorOcultadoPorMi = false;
    }

    void ApagarCanvasPrendidos()
    {
        foreach (Canvas canvas in FindObjectsOfType<Canvas>())
        {
            if (!canvas.enabled || (brillo != null && canvas == brillo.canvas))
                continue;

            canvas.enabled = false;
            apagados.Add(canvas);
        }
    }

    void CrearBrillo()
    {
        GameObject objeto = new GameObject(NOMBRE_BRILLO);
        objeto.transform.SetParent(transform, false);   // tambien sobrevive al cambio de escena

        Canvas canvas = objeto.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        GameObject panel = new GameObject("Oscuridad");
        panel.transform.SetParent(objeto.transform, false);

        brillo = panel.AddComponent<Image>();
        brillo.raycastTarget = false;
        brillo.color = new Color(0f, 0f, 0f, AjustesGuardados.OscuridadSegunBrillo(AjustesGuardados.Brillo));

        RectTransform rect = brillo.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
