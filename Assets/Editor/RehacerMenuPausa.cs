using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using E = EstiloEntreArboles;

// Arma el menu de pausa nuevo dentro de SampleScene.
// Se usa desde el menu: Entre Árboles > Rehacer menú de pausa
//
// - Crea "MenuPausa_UI" (oscurecido + vineta + tarjeta central oscura con borde dorado).
// - Botones Reanudar / Opciones / Salir al menu, opciones de volumen y brillo,
//   y confirmacion antes de salir.
// - Lo conecta a MenuPausa. El panel viejo (PanelPausa) queda desactivado, no se borra.
// - Guarda la escena y verifica el archivo. Si lo corres de nuevo, reemplaza el menu nuevo.
public static class RehacerMenuPausa
{
    const string NOMBRE = "MenuPausa_UI";
    const string NOMBRE_VIEJO = "PanelPausa";

    const float ANCHO = 380f;
    const float ALTO_BOTON = 56f;

    [MenuItem("Entre Árboles/Rehacer menú de pausa")]
    static void Rehacer()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Rehacer menú de pausa", "Salí del modo Play antes de rehacer el menú.", "OK");
            return;
        }

        MenuPausa menu = Object.FindObjectOfType<MenuPausa>(true);
        if (menu == null)
        {
            EditorUtility.DisplayDialog("Rehacer menú de pausa", "No encontré MenuPausa en la escena abierta. Abrí SampleScene.", "OK");
            return;
        }

        GameObject viejo = E.BuscarEnEscena(NOMBRE_VIEJO);
        Transform canvas = viejo != null ? viejo.transform.parent
            : (menu.panelPausa != null ? menu.panelPausa.transform.parent : null);

        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Rehacer menú de pausa", "No encontré el Canvas del menú de pausa.", "OK");
            return;
        }

        // Recursos (la fuente y la vineta se crean la primera vez)
        TMP_FontAsset fuente = E.Fuente();
        Sprite vineta = E.Vineta();

        Undo.SetCurrentGroupName("Rehacer menú de pausa");
        int grupoUndo = Undo.GetCurrentGroup();

        Transform existente = canvas.Find(NOMBRE);
        if (existente != null)
            Undo.DestroyObjectImmediate(existente.gameObject);

        // ---------- Raiz: ocupa toda la pantalla, encima de todo el HUD ----------
        RectTransform raiz = E.CrearUI(NOMBRE, canvas);
        raiz.SetAsLastSibling();
        E.Estirar(raiz);

        CanvasGroup grupo = raiz.gameObject.AddComponent<CanvasGroup>();
        AudioSource audio = E.CrearAudioUI(raiz);

        // Oscurecido (bloquea los clicks al juego) + vineta
        Image oscurecer = E.CrearImagen("Oscurecer", raiz, null, E.OSCURECER, true);
        E.Estirar(oscurecer.rectTransform);

        Image imagenVineta = E.CrearImagen("Vineta", raiz, vineta, Color.white);
        E.Estirar(imagenVineta.rectTransform);

        // ---------- Tarjeta central ----------
        // La imagen de la tarjeta es el borde dorado; el fondo oscuro va adentro, 1.5 px mas chico
        Image borde = E.CrearImagen("Tarjeta", raiz, E.SpriteRedondeado(), E.ORO_BORDE);
        RectTransform tarjeta = borde.rectTransform;
        tarjeta.anchorMin = new Vector2(0.5f, 0.5f);
        tarjeta.anchorMax = new Vector2(0.5f, 0.5f);
        tarjeta.pivot = new Vector2(0.5f, 0.5f);
        tarjeta.anchoredPosition = Vector2.zero;

        E.Vertical(tarjeta, 44, 36, 22);
        ContentSizeFitter ajuste = tarjeta.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image fondo = E.CrearImagen("Fondo", tarjeta, E.SpriteRedondeado(), E.FONDO_TARJETA);
        E.Estirar(fondo.rectTransform, 1.5f);
        fondo.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        // ---------- Encabezado: ─── PAUSA ─── ----------
        RectTransform encabezado = E.CrearUI("Encabezado", tarjeta);
        E.Horizontal(encabezado, 18f);
        E.CrearLinea("Linea", encabezado, 64f);
        TextMeshProUGUI titulo = E.CrearTexto("Titulo", encabezado, "PAUSA", 46f, E.ORO, TextAlignmentOptions.Center, 14f);
        E.CrearLinea("Linea", encabezado, 64f);

        // ---------- Principal ----------
        RectTransform principal = E.CrearUI("Principal", tarjeta);
        E.Vertical(principal, 0, 0, 4);
        E.CrearBoton("BotonReanudar", principal, "REANUDAR", ANCHO, ALTO_BOTON, 26f, audio, menu.Reanudar);
        E.CrearBoton("BotonOpciones", principal, "OPCIONES", ANCHO, ALTO_BOTON, 26f, audio, menu.AbrirOpciones);
        E.CrearBoton("BotonSalir", principal, "SALIR AL MENÚ", ANCHO, ALTO_BOTON, 26f, audio, menu.PedirSalir);

        // ---------- Opciones ----------
        RectTransform opciones = E.CrearUI("Opciones", tarjeta);
        E.Vertical(opciones, 0, 0, 22);
        E.CrearTexto("Subtitulo", opciones, "OPCIONES", 18f, E.TEXTO_APAGADO, TextAlignmentOptions.Center, 10f);

        OpcionesPausa opcionesPausa = opciones.gameObject.AddComponent<OpcionesPausa>();
        TextMeshProUGUI valorVolumen;
        TextMeshProUGUI valorBrillo;
        opcionesPausa.sliderVolumen = CrearFilaSlider(opciones, "Volumen", "VOLUMEN", out valorVolumen);
        opcionesPausa.valorVolumen = valorVolumen;
        opcionesPausa.sliderBrillo = CrearFilaSlider(opciones, "Brillo", "BRILLO", out valorBrillo);
        opcionesPausa.valorBrillo = valorBrillo;

        E.CrearBoton("BotonVolver", opciones, "VOLVER", ANCHO, 50f, 22f, audio, menu.MostrarPrincipal);

        // ---------- Confirmar salida ----------
        RectTransform confirmar = E.CrearUI("Confirmar", tarjeta);
        E.Vertical(confirmar, 0, 0, 12);
        E.CrearTexto("Pregunta", confirmar, "¿Salir al menú?", 30f, E.TEXTO, TextAlignmentOptions.Center, 2f);

        TextMeshProUGUI aviso = E.CrearTexto("Aviso", confirmar, "Se va a perder el progreso de esta partida.", 18f, E.TEXTO_APAGADO, TextAlignmentOptions.Center);
        aviso.enableWordWrapping = true;
        E.Tamanio(aviso, ANCHO, -1f);

        RectTransform filaBotones = E.CrearUI("Botones", confirmar);
        E.Horizontal(filaBotones, 12f);
        float anchoMitad = (ANCHO - 12f) / 2f;
        E.CrearBoton("BotonConfirmarSalir", filaBotones, "SALIR", anchoMitad, 52f, 22f, audio, menu.VolverMenu, TextAlignmentOptions.Center);
        E.CrearBoton("BotonCancelar", filaBotones, "CANCELAR", anchoMitad, 52f, 22f, audio, menu.MostrarPrincipal, TextAlignmentOptions.Center);

        // ---------- Pie ----------
        string oro = ColorUtility.ToHtmlStringRGB(E.ORO);
        TextMeshProUGUI pie = E.CrearTexto("Pie", tarjeta, "<color=#" + oro + ">ESC</color>   para volver", 15f, E.TEXTO_APAGADO, TextAlignmentOptions.Center, 4f);

        // Estado inicial: solo los botones principales, y todo el menu oculto
        opciones.gameObject.SetActive(false);
        confirmar.gameObject.SetActive(false);
        raiz.gameObject.SetActive(false);

        // ---------- Conectar con MenuPausa ----------
        E.AsignarReferencia(menu, "panelPausa", raiz.gameObject);
        E.AsignarReferencia(menu, "panelPrincipal", principal.gameObject);
        E.AsignarReferencia(menu, "panelOpciones", opciones.gameObject);
        E.AsignarReferencia(menu, "panelConfirmar", confirmar.gameObject);
        E.AsignarReferencia(menu, "grupoFade", grupo);
        E.AsignarReferencia(menu, "tarjeta", tarjeta);

        // ---------- Panel viejo: se desactiva, no se borra ----------
        if (viejo != null && viejo.activeSelf)
        {
            Undo.RecordObject(viejo, "Desactivar menú de pausa viejo");
            viejo.SetActive(false);
        }

        Undo.CollapseUndoOperations(grupoUndo);

        UnityEngine.SceneManagement.Scene escena = menu.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = raiz.gameObject;

        string resultadoGuardado = E.GuardarEscena(escena, NOMBRE, "RehacerMenuPausa");

        // Verifica que se vean las tildes, la ñ, ¿ y ¡
        string noSeVen = E.CaracteresQueNoSeVen(fuente);
        string resultadoFuente = noSeVen == ""
            ? "Fuente OK: se ven todas las tildes, la ñ, ¿ y ¡."
            : "ATENCIÓN: estos caracteres NO se van a ver: " + noSeVen;

        if (noSeVen == "")
            Debug.Log("[RehacerMenuPausa] FUENTE OK: " + fuente.name);
        else
            Debug.LogError("[RehacerMenuPausa] Caracteres que no se ven con " + fuente.name + ": " + noSeVen);

        EditorUtility.DisplayDialog(
            "Rehacer menú de pausa",
            "Menú de pausa creado y conectado." +
            (viejo != null ? "\nEl panel viejo (" + NOMBRE_VIEJO + ") quedó desactivado." : "") +
            (fuente == TMP_Settings.defaultFontAsset ? "\nAviso: no encontré la fuente Oswald, usé la de TextMeshPro." : "") +
            "\n" + resultadoFuente +
            "\n\n" + resultadoGuardado,
            "OK");
    }

    // Fila de opcion:  NOMBRE ............ 80%
    //                  ━━━━━━━━━━━━━━━●───
    static Slider CrearFilaSlider(Transform padre, string nombre, string etiqueta, out TextMeshProUGUI valor)
    {
        RectTransform fila = E.CrearUI("Fila_" + nombre, padre);
        E.Vertical(fila, 0, 0, 8, TextAnchor.UpperLeft);

        RectTransform textos = E.CrearUI("Textos", fila);
        E.Horizontal(textos, 0f, TextAnchor.MiddleLeft);

        TextMeshProUGUI nombreTexto = E.CrearTexto("Nombre", textos, etiqueta, 20f, E.TEXTO, TextAlignmentOptions.Left, 6f);
        E.Tamanio(nombreTexto, ANCHO - 70f, 28f);

        valor = E.CrearTexto("Valor", textos, "100%", 18f, E.ORO, TextAlignmentOptions.Right, 2f);
        E.Tamanio(valor, 70f, 28f);

        return E.CrearSlider("Slider", fila, ANCHO);
    }
}
