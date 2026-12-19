using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using E = EstiloEntreArboles;

// Rehace la UI del menu principal (escena MainMenu) con el mismo estilo que la pausa
// y el HUD, y le pone de fondo el bosque del juego (escena MenuFondo, via FondoMenu).
// Se usa desde el menu: Entre Árboles > Rehacer menú principal
//
// - Desactiva (no borra) lo viejo: imagen de fondo, cartel del titulo, botones de
//   madera, panel de opciones y el submenu de partida.
// - Crea "MenuPrincipal_UI": sombras para que se lea el texto sobre el bosque,
//   titulo, botones Jugar / Opciones / Salir y una tarjeta de opciones
//   (musica, efectos, brillo y calidad grafica).
// - Conecta MenuManager, AudioSettings y OpcionesBrillo a los controles nuevos.
// - Guarda la escena verificando el archivo.
public static class RehacerMenuPrincipal
{
    const string NOMBRE = "MenuPrincipal_UI";
    const string NOMBRE_FONDO = "FondoMenu";

    // Volumen maximo del ambiente del menu (slider de musica al 100%)
    const float VOLUMEN_AMBIENTE_MENU = 0.35f;

    // Lo viejo que se desactiva
    static readonly string[] VIEJOS = { "Fondo", "OverlayOscuro", "Titulo", "Overlay", "Botonera", "Opciones", "MenuPartida" };

    const float MARGEN_IZQUIERDO = 150f;
    const float ANCHO_BOTON = 340f;
    const float ANCHO_OPCIONES = 460f;

    [MenuItem("Entre Árboles/Rehacer menú principal")]
    static void Rehacer()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Rehacer menú principal", "Salí del modo Play antes de rehacer el menú.", "OK");
            return;
        }

        MenuManager menu = Object.FindObjectOfType<MenuManager>(true);
        if (menu == null)
        {
            EditorUtility.DisplayDialog("Rehacer menú principal", "No encontré MenuManager en la escena abierta. Abrí MainMenu.", "OK");
            return;
        }

        GameObject fondoViejo = E.BuscarEnEscena("Fondo");
        Canvas canvas = fondoViejo != null ? fondoViejo.GetComponentInParent<Canvas>() : null;
        if (canvas == null)
        {
            foreach (Canvas c in Object.FindObjectsOfType<Canvas>(true))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.scene == menu.gameObject.scene)
                {
                    canvas = c;
                    break;
                }
        }

        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Rehacer menú principal", "No encontré el Canvas del menú.", "OK");
            return;
        }

        AudioSettings audioSettings = Object.FindObjectOfType<AudioSettings>(true);
        OpcionesBrillo opcionesBrillo = Object.FindObjectOfType<OpcionesBrillo>(true);

        TMP_FontAsset fuente = E.Fuente();
        Sprite sombraIzquierda = E.DegradadoIzquierda();
        Sprite sombraAbajo = E.DegradadoAbajo();
        Sprite vineta = E.Vineta();

        Undo.SetCurrentGroupName("Rehacer menú principal");
        int grupoUndo = Undo.GetCurrentGroup();

        Transform existente = canvas.transform.Find(NOMBRE);
        if (existente != null)
            Undo.DestroyObjectImmediate(existente.gameObject);

        // Mismo criterio de escalado que el juego: se adapta parejo a 16:10, 4:3 y ultrawide
        CanvasScaler escalador = canvas.GetComponent<CanvasScaler>();
        if (escalador != null)
        {
            Undo.RecordObject(escalador, "Ajustar Canvas Scaler");
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1920f, 1080f);
            escalador.matchWidthOrHeight = 0.5f;
        }

        // Sonido de los botones: el AudioSource de efectos del menu (lo controla el slider de efectos)
        AudioSource audio = null;
        GameObject audioEfectos = E.BuscarEnEscena("AudioEfectos");
        if (audioEfectos != null)
            audio = audioEfectos.GetComponent<AudioSource>();
        if (audio == null && audioSettings != null)
            audio = audioSettings.efectos;

        // ---------- Raiz: debajo del panel de brillo y del fundido (quedan encima) ----------
        RectTransform raiz = E.CrearUI(NOMBRE, canvas.transform);
        E.Estirar(raiz);
        raiz.SetSiblingIndex(fondoViejo != null ? fondoViejo.transform.GetSiblingIndex() : 0);

        if (audio == null)
            audio = E.CrearAudioUI(raiz);

        // Cortina negra: tapa hasta que carga el bosque y se desvanece (FondoMenu)
        Image cortina = E.CrearImagen("CortinaFondo", raiz, null, Color.black);
        E.Estirar(cortina.rectTransform);

        // Sombras para que el texto se lea sobre el bosque
        Image sombraIzq = E.CrearImagen("SombraIzquierda", raiz, sombraIzquierda, new Color(1f, 1f, 1f, 0.85f));
        sombraIzq.rectTransform.anchorMin = Vector2.zero;
        sombraIzq.rectTransform.anchorMax = new Vector2(0.62f, 1f);
        sombraIzq.rectTransform.offsetMin = Vector2.zero;
        sombraIzq.rectTransform.offsetMax = Vector2.zero;

        Image sombraAba = E.CrearImagen("SombraAbajo", raiz, sombraAbajo, new Color(1f, 1f, 1f, 0.55f));
        sombraAba.rectTransform.anchorMin = Vector2.zero;
        sombraAba.rectTransform.anchorMax = new Vector2(1f, 0.32f);
        sombraAba.rectTransform.offsetMin = Vector2.zero;
        sombraAba.rectTransform.offsetMax = Vector2.zero;

        Image imagenVineta = E.CrearImagen("Vineta", raiz, vineta, new Color(1f, 1f, 1f, 0.6f));
        E.Estirar(imagenVineta.rectTransform);

        // ---------- Bloque izquierdo: titulo + botones / opciones ----------
        RectTransform bloque = E.CrearUI("Bloque", raiz);
        bloque.anchorMin = new Vector2(0f, 0.5f);
        bloque.anchorMax = new Vector2(0f, 0.5f);
        bloque.pivot = new Vector2(0f, 0.5f);
        bloque.anchoredPosition = new Vector2(MARGEN_IZQUIERDO, 10f);
        E.Vertical(bloque, 0, 0, 0, TextAnchor.UpperLeft);
        ContentSizeFitter ajusteBloque = bloque.gameObject.AddComponent<ContentSizeFitter>();
        ajusteBloque.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ajusteBloque.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform cabecera = E.CrearUI("Cabecera", bloque);
        E.Vertical(cabecera, 0, 0, 16, TextAnchor.UpperLeft);
        E.CrearTexto("Titulo", cabecera, "ENTRE ÁRBOLES", 104f, E.TEXTO, TextAlignmentOptions.Left, 6f);
        E.CrearLinea("Linea", cabecera, 160f, 2f);

        RectTransform espacio = E.CrearUI("Espacio", bloque);
        E.Tamanio(espacio, -1f, 56f);

        // Zona de contenido de tamanio fijo: los botones y las opciones se superponen
        // (se cruzan con un fundido) sin que se mueva el titulo
        RectTransform contenido = E.CrearUI("Contenido", bloque);
        E.Tamanio(contenido, 620f, 470f);

        // Botones (corridos a la izquierda para que el texto quede alineado con el titulo)
        RectTransform botonera = E.CrearUI("Botonera", contenido);
        AnclarArribaIzquierda(botonera, new Vector2(-24f, 0f));
        E.Vertical(botonera, 0, 0, 4, TextAnchor.UpperLeft);
        ContentSizeFitter ajusteBotonera = botonera.gameObject.AddComponent<ContentSizeFitter>();
        ajusteBotonera.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ajusteBotonera.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        E.CrearBoton("BotonJugar", botonera, "JUGAR", ANCHO_BOTON, 62f, 32f, audio, menu.NuevaPartida);
        E.CrearBoton("BotonOpciones", botonera, "OPCIONES", ANCHO_BOTON, 62f, 32f, audio, menu.AbrirOpciones);
        E.CrearBoton("BotonSalir", botonera, "SALIR", ANCHO_BOTON, 62f, 32f, audio, menu.Salir);

        // ---------- Tarjeta de opciones ----------
        RectTransform opciones = E.CrearTarjeta("Opciones", contenido, 36, 30, 18, TextAnchor.UpperLeft);
        AnclarArribaIzquierda(opciones, new Vector2(-24f, 0f));
        CanvasGroup grupoOpciones = opciones.gameObject.AddComponent<CanvasGroup>();

        RectTransform encabezado = E.CrearUI("Encabezado", opciones);
        E.Horizontal(encabezado, 16f, TextAnchor.MiddleLeft);
        E.CrearTexto("Titulo", encabezado, "OPCIONES", 26f, E.ORO, TextAlignmentOptions.Left, 10f);
        E.CrearLinea("Linea", encabezado, 120f);

        Slider sliderMusica = E.CrearFilaSlider(opciones, "Musica", "MÚSICA", ANCHO_OPCIONES);
        Slider sliderEfectos = E.CrearFilaSlider(opciones, "Efectos", "EFECTOS", ANCHO_OPCIONES);
        Slider sliderBrillo = E.CrearFilaSlider(opciones, "Brillo", "BRILLO", ANCHO_OPCIONES);

        // Calidad grafica: BAJA / MEDIA / ALTA
        RectTransform filaCalidad = E.CrearUI("Fila_Calidad", opciones);
        E.Vertical(filaCalidad, 0, 0, 8, TextAnchor.UpperLeft);
        TextMeshProUGUI textoCalidad = E.CrearTexto("Nombre", filaCalidad, "CALIDAD GRÁFICA", 20f, E.TEXTO, TextAlignmentOptions.Left, 6f);
        E.Tamanio(textoCalidad, ANCHO_OPCIONES, 28f);

        RectTransform botonesCalidad = E.CrearUI("Botones", filaCalidad);
        E.Horizontal(botonesCalidad, 8f, TextAnchor.MiddleLeft);
        OpcionesCalidad calidad = filaCalidad.gameObject.AddComponent<OpcionesCalidad>();

        string[] nombresCalidad = { "BAJA", "MEDIA", "ALTA" };
        float anchoCalidad = (ANCHO_OPCIONES - 16f) / 3f;
        calidad.botones = new BotonEstilo[nombresCalidad.Length];

        for (int i = 0; i < nombresCalidad.Length; i++)
        {
            Button b = E.CrearBoton("Calidad_" + nombresCalidad[i], botonesCalidad, nombresCalidad[i], anchoCalidad, 44f, 20f, audio, null, TextAlignmentOptions.Center);

            // Marco fino para que se lean como opciones
            Image marco = E.CrearImagen("Marco", b.transform, E.SpriteRedondeado(), new Color(E.ORO.r, E.ORO.g, E.ORO.b, 0.18f));
            E.Estirar(marco.rectTransform);
            marco.transform.SetAsFirstSibling();

            UnityEventTools.AddIntPersistentListener(b.onClick, calidad.Elegir, i);
            calidad.botones[i] = b.GetComponent<BotonEstilo>();
        }

        RectTransform espacioVolver = E.CrearUI("Espacio", opciones);
        E.Tamanio(espacioVolver, -1f, 4f);
        E.CrearBoton("BotonVolver", opciones, "VOLVER", ANCHO_OPCIONES, 50f, 22f, audio, menu.CerrarOpciones);

        opciones.gameObject.SetActive(false);

        // ---------- Conectar ----------
        E.AsignarReferencia(menu, "Opciones", opciones.gameObject);
        E.AsignarReferencia(menu, "Botonera", botonera.gameObject);
        E.AsignarReferencia(menu, "opcionesCanvasGroup", grupoOpciones);
        E.AsignarReferencia(menu, "MenuPartida", null);
        E.AsignarReferencia(menu, "partidaCanvasGroup", null);

        if (audioSettings != null)
        {
            E.AsignarReferencia(audioSettings, "sliderMusica", sliderMusica);
            E.AsignarReferencia(audioSettings, "sliderEfectos", sliderEfectos);

            // Ambiente del menu mas bajo (antes 0.8): es un fondo, no tiene que tapar nada
            Undo.RecordObject(audioSettings, "Volumen ambiente menú");
            audioSettings.volumenMaximoMusica = VOLUMEN_AMBIENTE_MENU;
            EditorUtility.SetDirty(audioSettings);

            UnityEventTools.AddPersistentListener(sliderMusica.onValueChanged, audioSettings.CambiarVolumenMusica);
            UnityEventTools.AddPersistentListener(sliderEfectos.onValueChanged, audioSettings.CambiarVolumenEfectos);
            sliderMusica.value = AjustesGuardados.VolumenMusica;
            sliderEfectos.value = AjustesGuardados.VolumenEfectos;
        }

        if (opcionesBrillo != null)
        {
            E.AsignarReferencia(opcionesBrillo, "sliderBrillo", sliderBrillo);
            UnityEventTools.AddPersistentListener(sliderBrillo.onValueChanged, opcionesBrillo.CambiarBrillo);
            sliderBrillo.value = AjustesGuardados.Brillo;
        }

        // ---------- Fondo: el bosque del juego ----------
        FondoMenu fondo = Object.FindObjectOfType<FondoMenu>(true);
        if (fondo == null)
        {
            GameObject go = new GameObject(NOMBRE_FONDO);
            Undo.RegisterCreatedObjectUndo(go, "Crear " + NOMBRE_FONDO);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, menu.gameObject.scene);
            fondo = go.AddComponent<FondoMenu>();
        }

        Undo.RecordObject(fondo, "Configurar FondoMenu");
        fondo.cortina = cortina;

        GameObject camaraMenu = E.BuscarEnEscena("Main Camera");
        if (camaraMenu != null)
            fondo.camaraMenu = camaraMenu.GetComponent<Camera>();

        GameObject luzMenu = E.BuscarEnEscena("Directional Light");
        if (luzMenu != null)
            fondo.luzMenu = luzMenu.GetComponent<Light>();

        EditorUtility.SetDirty(fondo);

        // ---------- Lo viejo: se desactiva, no se borra ----------
        int desactivados = 0;
        foreach (string nombre in VIEJOS)
        {
            Transform viejo = canvas.transform.Find(nombre);
            if (viejo != null && viejo.gameObject.activeSelf)
            {
                Undo.RecordObject(viejo.gameObject, "Desactivar " + nombre);
                viejo.gameObject.SetActive(false);
                desactivados++;
            }
        }

        Undo.CollapseUndoOperations(grupoUndo);

        UnityEngine.SceneManagement.Scene escena = menu.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = raiz.gameObject;

        string guardado = E.GuardarEscena(escena, NOMBRE, "RehacerMenuPrincipal");

        string noSeVen = E.CaracteresQueNoSeVen(fuente);
        string resultadoFuente = noSeVen == ""
            ? "Fuente OK: se ven todas las tildes, la ñ, ¿ y ¡."
            : "ATENCIÓN: estos caracteres NO se van a ver: " + noSeVen;

        bool fondoEnBuild = false;
        foreach (EditorBuildSettingsScene e in EditorBuildSettings.scenes)
            if (e.enabled && e.path.EndsWith("/" + fondo.escenaFondo + ".unity"))
                fondoEnBuild = true;

        EditorUtility.DisplayDialog(
            "Rehacer menú principal",
            "Menú principal creado y conectado." +
            "\n- Elementos viejos desactivados: " + desactivados +
            (audioSettings == null ? "\n- Aviso: no encontré AudioSettings (sliders de volumen sin conectar)." : "") +
            (opcionesBrillo == null ? "\n- Aviso: no encontré OpcionesBrillo (slider de brillo sin conectar)." : "") +
            (fondoEnBuild ? "" : "\n- Falta generar el fondo: usá Entre Árboles > Generar escena de fondo del menú.") +
            "\n" + resultadoFuente +
            "\n\n" + guardado,
            "OK");
    }

    static void AnclarArribaIzquierda(RectTransform rect, Vector2 posicion)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = posicion;
    }
}
