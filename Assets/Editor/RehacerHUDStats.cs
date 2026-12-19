using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Arma el HUD de vida / comida / agua / stamina dentro de la escena abierta.
// Se usa desde el menu: Entre Árboles > Rehacer HUD de stats
//
// - Crea "HUD_Stats" abajo a la izquierda, con margen fijo, sin escalas raras:
//   el Canvas Scaler (1920x1080, match 0.5) se encarga de adaptarlo a cada resolucion.
// - Conecta las barras a PlayerStats (vida, stamina) y a los Stat de comida y agua.
// - DESACTIVA el panel viejo (HUD_StatsPanel), no lo borra.
// - Todo se puede deshacer con Ctrl+Z. Si lo corres de nuevo, reemplaza el HUD nuevo.
public static class RehacerHUDStats
{
    const string CARPETA = "Assets/extras/Imagenes/HUD/";
    const string NOMBRE_HUD = "HUD_Stats";
    const string NOMBRE_VIEJO = "HUD_StatsPanel";

    // Medidas en unidades de la resolucion de referencia (1920x1080)
    const float MARGEN = 32f;          // distancia al borde izquierdo e inferior
    const int PADDING_H = 16;
    const int PADDING_V = 14;
    const float SEPARACION_FILAS = 10f;
    const float SEPARACION_ICONO = 10f;
    const float TAMANIO_ICONO = 36f;
    const float ANCHO_BARRA = 240f;
    const float ALTO_BARRA = 20f;
    const float ALTO_STAMINA = 8f;

    static readonly Color COLOR_PANEL = new Color(0.06f, 0.055f, 0.05f, 0.6f);
    static readonly Color COLOR_FONDO_BARRA = new Color(0.1f, 0.09f, 0.08f, 0.9f);
    static readonly Color COLOR_RASTRO = new Color(1f, 0.95f, 0.85f, 0.55f);

    static readonly Color COLOR_VIDA = new Color(0.87f, 0.25f, 0.22f, 1f);
    static readonly Color COLOR_COMIDA = new Color(0.95f, 0.62f, 0.15f, 1f);
    static readonly Color COLOR_AGUA = new Color(0.2f, 0.62f, 0.95f, 1f);
    static readonly Color COLOR_STAMINA = new Color(0.93f, 0.88f, 0.45f, 1f);

    [MenuItem("Entre Árboles/Rehacer HUD de stats")]
    static void Rehacer()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Rehacer HUD", "Salí del modo Play antes de rehacer el HUD.", "OK");
            return;
        }

        PlayerStats stats = Object.FindObjectOfType<PlayerStats>();
        if (stats == null)
        {
            EditorUtility.DisplayDialog("Rehacer HUD", "No encontré PlayerStats en la escena abierta. Abrí SampleScene.", "OK");
            return;
        }

        ConfigurarSprites();

        Sprite spriteBarra = AssetDatabase.LoadAssetAtPath<Sprite>(CARPETA + "hud_barra.png");
        Sprite iconoVida = AssetDatabase.LoadAssetAtPath<Sprite>(CARPETA + "hud_icono_vida.png");
        Sprite iconoComida = AssetDatabase.LoadAssetAtPath<Sprite>(CARPETA + "hud_icono_comida.png");
        Sprite iconoAgua = AssetDatabase.LoadAssetAtPath<Sprite>(CARPETA + "hud_icono_agua.png");

        if (spriteBarra == null || iconoVida == null || iconoComida == null || iconoAgua == null)
        {
            EditorUtility.DisplayDialog("Rehacer HUD", "Faltan las imágenes en " + CARPETA, "OK");
            return;
        }

        GameObject viejo = BuscarEnEscena(NOMBRE_VIEJO);
        Transform canvas = BuscarCanvas(viejo, stats);

        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Rehacer HUD", "No encontré el Canvas del HUD.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Rehacer HUD de stats");
        int grupoUndo = Undo.GetCurrentGroup();

        // Mismo lugar en la jerarquia que el panel viejo: queda DEBAJO de mochila, pausa, etc.
        int indice = viejo != null ? viejo.transform.GetSiblingIndex() : 0;

        Transform existente = canvas.Find(NOMBRE_HUD);
        if (existente != null)
        {
            indice = existente.GetSiblingIndex();
            Undo.DestroyObjectImmediate(existente.gameObject);
        }

        // ---------- Panel contenedor ----------
        RectTransform hud = CrearUI(NOMBRE_HUD, canvas);
        hud.SetSiblingIndex(indice);
        hud.anchorMin = Vector2.zero;
        hud.anchorMax = Vector2.zero;
        hud.pivot = Vector2.zero;
        hud.anchoredPosition = new Vector2(MARGEN, MARGEN);

        Image panel = hud.gameObject.AddComponent<Image>();
        panel.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        panel.type = Image.Type.Sliced;
        panel.color = COLOR_PANEL;
        panel.raycastTarget = false;

        VerticalLayoutGroup vertical = hud.gameObject.AddComponent<VerticalLayoutGroup>();
        vertical.padding = new RectOffset(PADDING_H, PADDING_H, PADDING_V, PADDING_V);
        vertical.spacing = SEPARACION_FILAS;
        vertical.childAlignment = TextAnchor.UpperLeft;
        vertical.childControlWidth = true;
        vertical.childControlHeight = true;
        vertical.childForceExpandWidth = false;
        vertical.childForceExpandHeight = false;

        // El panel se ajusta solo al contenido
        ContentSizeFitter ajuste = hud.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ---------- Filas: vida, comida, agua, stamina ----------
        BarraHUD vida = CrearFila(hud, "Vida", iconoVida, spriteBarra, COLOR_VIDA, ALTO_BARRA);
        BarraHUD comida = CrearFila(hud, "Comida", iconoComida, spriteBarra, COLOR_COMIDA, ALTO_BARRA);
        BarraHUD agua = CrearFila(hud, "Agua", iconoAgua, spriteBarra, COLOR_AGUA, ALTO_BARRA);
        BarraHUD stamina = CrearFila(hud, "Stamina", null, spriteBarra, COLOR_STAMINA, ALTO_STAMINA);

        // La stamina no late (bajaria cada vez que corres) y se oculta cuando esta llena
        stamina.umbralBajo = 0f;
        stamina.ocultarCuandoLlena = true;
        stamina.grupo = stamina.transform.parent.gameObject.AddComponent<CanvasGroup>();
        stamina.grupo.blocksRaycasts = false;
        stamina.grupo.interactable = false;

        // ---------- Conectar con los scripts ----------
        AsignarReferencia(stats, "barraVida", vida.relleno);
        AsignarReferencia(stats, "barraStamina", stamina.relleno);

        if (stats.food != null)
            AsignarReferencia(stats.food, "barra", comida.relleno);

        if (stats.water != null)
            AsignarReferencia(stats.water, "barra", agua.relleno);

        // ---------- Panel viejo: se desactiva, no se borra ----------
        if (viejo != null && viejo.activeSelf)
        {
            Undo.RecordObject(viejo, "Desactivar HUD viejo");
            viejo.SetActive(false);
        }

        Undo.CollapseUndoOperations(grupoUndo);

        UnityEngine.SceneManagement.Scene escena = stats.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = hud.gameObject;

        string avisos = "";
        if (stats.food == null) avisos += "\n- PlayerStats no tiene asignado el Stat de comida.";
        if (stats.water == null) avisos += "\n- PlayerStats no tiene asignado el Stat de agua.";

        string resultadoGuardado = GuardarEscena(escena);

        EditorUtility.DisplayDialog(
            "Rehacer HUD",
            "HUD creado y conectado." +
            (viejo != null ? "\nEl panel viejo (" + NOMBRE_VIEJO + ") quedó desactivado." : "") +
            avisos +
            "\n\n" + resultadoGuardado,
            "OK");
    }

    // Guarda la escena y comprueba en disco que realmente se escribio.
    // Deja el resultado en la Console (y en Editor.log) para poder revisarlo despues.
    static string GuardarEscena(UnityEngine.SceneManagement.Scene escena)
    {
        string ruta = escena.path;

        if (string.IsNullOrEmpty(ruta))
        {
            string error = "NO se guardó: la escena no tiene archivo (es una escena sin título). Usá File > Save As.";
            Debug.LogError("[RehacerHUDStats] " + error);
            return error;
        }

        string rutaCompleta = System.IO.Path.GetFullPath(ruta);
        System.DateTime antes = System.IO.File.Exists(rutaCompleta)
            ? System.IO.File.GetLastWriteTime(rutaCompleta)
            : System.DateTime.MinValue;

        bool ok;
        try
        {
            ok = EditorSceneManager.SaveScene(escena);
        }
        catch (System.Exception e)
        {
            string error = "NO se guardó " + ruta + ": " + e.Message;
            Debug.LogError("[RehacerHUDStats] " + error);
            return error;
        }

        System.DateTime despues = System.IO.File.Exists(rutaCompleta)
            ? System.IO.File.GetLastWriteTime(rutaCompleta)
            : System.DateTime.MinValue;

        bool seEscribio = despues > antes;
        bool tieneHUD = false;
        if (seEscribio)
        {
            string contenido = System.IO.File.ReadAllText(rutaCompleta);
            tieneHUD = contenido.Contains("m_Name: " + NOMBRE_HUD + "\n") ||
                       contenido.Contains("m_Name: " + NOMBRE_HUD + "\r\n");
        }

        if (ok && seEscribio && tieneHUD)
        {
            string mensaje = "Escena guardada en:\n" + rutaCompleta + "\n(" + despues.ToString("dd/MM/yyyy HH:mm:ss") + ")";
            Debug.Log("[RehacerHUDStats] GUARDADO OK: " + rutaCompleta + " " + despues.ToString("dd/MM/yyyy HH:mm:ss"));
            return mensaje;
        }

        string problema =
            "NO se pudo confirmar el guardado de " + rutaCompleta +
            "\nSaveScene devolvió: " + ok +
            "\nArchivo modificado: " + (seEscribio ? "sí (" + despues.ToString("HH:mm:ss") + ")" : "no (sigue con fecha " + antes.ToString("dd/MM/yyyy HH:mm:ss") + ")") +
            "\nContiene " + NOMBRE_HUD + ": " + (tieneHUD ? "sí" : "no") +
            "\nRevisá la Console por errores.";

        Debug.LogError("[RehacerHUDStats] " + problema.Replace("\n", " | "));
        return problema;
    }

    // Una fila: [icono] [barra]. Sin icono (stamina) deja el hueco para que la barra quede alineada.
    static BarraHUD CrearFila(RectTransform padre, string nombre, Sprite icono, Sprite spriteBarra, Color color, float alto)
    {
        RectTransform fila = CrearUI("Fila_" + nombre, padre);

        HorizontalLayoutGroup horizontal = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
        horizontal.spacing = SEPARACION_ICONO;
        horizontal.childAlignment = TextAnchor.MiddleLeft;
        horizontal.childControlWidth = true;
        horizontal.childControlHeight = true;
        horizontal.childForceExpandWidth = false;
        horizontal.childForceExpandHeight = false;

        // Icono (o hueco del mismo ancho)
        RectTransform slotIcono = CrearUI(icono != null ? "Icono" : "Hueco", fila);
        LayoutElement layoutIcono = slotIcono.gameObject.AddComponent<LayoutElement>();
        layoutIcono.minWidth = TAMANIO_ICONO;
        layoutIcono.preferredWidth = TAMANIO_ICONO;
        layoutIcono.minHeight = icono != null ? TAMANIO_ICONO : alto;
        layoutIcono.preferredHeight = layoutIcono.minHeight;

        Image imagenIcono = null;
        if (icono != null)
        {
            imagenIcono = slotIcono.gameObject.AddComponent<Image>();
            imagenIcono.sprite = icono;
            imagenIcono.preserveAspect = true;
            imagenIcono.raycastTarget = false;
        }

        // Barra: fondo oscuro + rastro claro + relleno de color, los tres del mismo tamanio
        RectTransform barra = CrearUI("Barra", fila);
        LayoutElement layoutBarra = barra.gameObject.AddComponent<LayoutElement>();
        layoutBarra.minWidth = ANCHO_BARRA;
        layoutBarra.preferredWidth = ANCHO_BARRA;
        layoutBarra.minHeight = alto;
        layoutBarra.preferredHeight = alto;

        CrearImagenBarra("Fondo", barra, spriteBarra, COLOR_FONDO_BARRA, false);
        Image rastro = CrearImagenBarra("Rastro", barra, spriteBarra, COLOR_RASTRO, true);
        Image relleno = CrearImagenBarra("Relleno", barra, spriteBarra, color, true);

        BarraHUD efectos = barra.gameObject.AddComponent<BarraHUD>();
        efectos.relleno = relleno;
        efectos.rastro = rastro;
        efectos.latirConValorBajo = imagenIcono != null
            ? new Graphic[] { imagenIcono, relleno }
            : new Graphic[] { relleno };

        return efectos;
    }

    static Image CrearImagenBarra(string nombre, RectTransform padre, Sprite sprite, Color color, bool rellenable)
    {
        RectTransform rect = CrearUI(nombre, padre);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image imagen = rect.gameObject.AddComponent<Image>();
        imagen.sprite = sprite;
        imagen.color = color;
        imagen.raycastTarget = false;

        if (rellenable)
        {
            imagen.type = Image.Type.Filled;
            imagen.fillMethod = Image.FillMethod.Horizontal;
            imagen.fillOrigin = (int)Image.OriginHorizontal.Left;
            imagen.fillAmount = 1f;
        }

        return imagen;
    }

    static RectTransform CrearUI(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    // Asigna un campo por SerializedObject: queda registrado para Ctrl+Z
    // y como override del prefab del Player en la escena
    static void AsignarReferencia(Object objeto, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(objeto);
        SerializedProperty prop = so.FindProperty(campo);

        if (prop == null)
        {
            Debug.LogWarning("RehacerHUDStats: no existe el campo '" + campo + "' en " + objeto.name);
            return;
        }

        prop.objectReferenceValue = valor;
        so.ApplyModifiedProperties();
    }

    // Las imagenes recortadas tienen que importarse como Sprite
    static void ConfigurarSprites()
    {
        string[] archivos = { "hud_barra.png", "hud_icono_vida.png", "hud_icono_comida.png", "hud_icono_agua.png" };

        foreach (string archivo in archivos)
        {
            string ruta = CARPETA + archivo;
            AssetDatabase.ImportAsset(ruta);

            TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (importer == null)
                continue;

            int maximo = archivo == "hud_barra.png" ? 1024 : 256;

            if (importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                !importer.mipmapEnabled &&
                importer.alphaIsTransparency &&
                importer.wrapMode == TextureWrapMode.Clamp &&
                importer.maxTextureSize == maximo)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = maximo;
            importer.SaveAndReimport();
        }
    }

    static GameObject BuscarEnEscena(string nombre)
    {
        // Incluye objetos desactivados
        foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name == nombre && t.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(t))
                return t.gameObject;
        }

        return null;
    }

    static Transform BuscarCanvas(GameObject viejo, PlayerStats stats)
    {
        if (viejo != null && viejo.transform.parent != null)
            return viejo.transform.parent;

        if (stats.barraVida != null && stats.barraVida.canvas != null)
            return stats.barraVida.canvas.rootCanvas.transform;

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        return canvas != null ? canvas.transform : null;
    }
}
