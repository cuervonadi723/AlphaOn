using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;

// Estilo visual comun de los menus (pausa y menu principal): oscuro con dorado,
// igual que el HUD y la hotbar. Lo usan los scripts de editor que arman la UI.
public static class EstiloEntreArboles
{
    // ---------- Paleta ----------
    // Dorado de la hotbar (slot seleccionado: 180,160,90), un poco mas luminoso para texto
    public static readonly Color ORO = new Color(0.86f, 0.74f, 0.45f, 1f);
    public static readonly Color ORO_LINEA = new Color(0.86f, 0.74f, 0.45f, 0.55f);
    public static readonly Color ORO_BORDE = new Color(0.71f, 0.63f, 0.35f, 0.45f);
    public static readonly Color FONDO_TARJETA = new Color(0.06f, 0.055f, 0.05f, 0.94f);
    public static readonly Color FONDO_CONTROL = new Color(0.13f, 0.12f, 0.1f, 1f);
    public static readonly Color TEXTO = new Color(0.9f, 0.87f, 0.8f, 1f);
    public static readonly Color TEXTO_APAGADO = new Color(0.62f, 0.59f, 0.53f, 1f);
    public static readonly Color OSCURECER = new Color(0f, 0f, 0f, 0.45f);

    public const string CARPETA_UI = "Assets/extras/Imagenes/UI/";
    // OJO: Assets/fuente/OSWALD.otf NO sirve: tiene las letras con tilde, la ñ, ¿ y ¡
    // registradas pero con el dibujo vacio (se veia "SALIR AL MEN" sin la Ú).
    // Oswald-Bold.ttf (la de TextMeshPro, licencia OFL) esta completa.
    const string RUTA_FUENTE = "Assets/fuente/Oswald-Bold.ttf";
    const string RUTA_FUENTE_SDF = "Assets/fuente/Oswald SDF.asset";

    // Caracteres que tienen que verse si o si (los textos del juego estan en castellano)
    public const string CARACTERES_REQUERIDOS =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
        "ÁÉÍÓÚÑÜáéíóúñü¿?¡!.,;:%-()/'\"";
    const string RUTA_SONIDO = "Assets/Sonidos/Botton.mp3";

    // ---------- Recursos ----------

    // Fuente Oswald (la del proyecto) como TextMeshPro dinamico: agrega solas
    // las letras que hagan falta (tildes, ñ, ¿, ¡). Se crea una sola vez.
    public static TMP_FontAsset Fuente()
    {
        Font fuente = AssetDatabase.LoadAssetAtPath<Font>(RUTA_FUENTE);

        TMP_FontAsset existente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RUTA_FUENTE_SDF);
        if (existente != null)
        {
            // Si se habia generado desde otra fuente (el OSWALD.otf roto), se rehace
            if (fuente == null || existente.sourceFontFile == fuente)
                return existente;

            Debug.Log("[EstiloEntreArboles] Rehago " + RUTA_FUENTE_SDF + " desde " + RUTA_FUENTE + " (la anterior venía de una fuente sin tildes).");
            AssetDatabase.DeleteAsset(RUTA_FUENTE_SDF);
        }

        if (fuente == null)
        {
            Debug.LogWarning("[EstiloEntreArboles] No encontré " + RUTA_FUENTE + ": uso la fuente por defecto de TextMeshPro.");
            return TMP_Settings.defaultFontAsset;
        }

        TMP_FontAsset sdf = TMP_FontAsset.CreateFontAsset(fuente, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        sdf.name = "Oswald SDF";
        AssetDatabase.CreateAsset(sdf, RUTA_FUENTE_SDF);

        sdf.atlasTextures[0].name = "Oswald SDF Atlas";
        AssetDatabase.AddObjectToAsset(sdf.atlasTextures[0], sdf);

        sdf.material.name = "Oswald SDF Material";
        AssetDatabase.AddObjectToAsset(sdf.material, sdf);

        // Respaldo: si algun caracter no esta en Oswald, se usa LiberationSans (completa)
        TMP_FontAsset respaldo = TMP_Settings.defaultFontAsset;
        if (respaldo != null)
            sdf.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { respaldo };

        // Precargo los caracteres del castellano (el atlas igual agrega solo los que falten)
        sdf.TryAddCharacters(" " + CARACTERES_REQUERIDOS);

        EditorUtility.SetDirty(sdf);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(RUTA_FUENTE_SDF);

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RUTA_FUENTE_SDF);
    }

    // Devuelve los caracteres requeridos que NO se van a ver con esta fuente
    // (ni en el atlas con dibujo, ni en su respaldo). Vacio = todo bien.
    public static string CaracteresQueNoSeVen(TMP_FontAsset fuente)
    {
        if (fuente == null)
            return CARACTERES_REQUERIDOS;

        string faltan = "";

        foreach (char c in CARACTERES_REQUERIDOS)
        {
            if (!SeVe(fuente, c, 0))
                faltan += c;
        }

        return faltan;
    }

    static bool SeVe(TMP_FontAsset fuente, char c, int profundidad)
    {
        if (fuente == null || profundidad > 3)
            return false;

        // HasCharacter con tryAddCharacter = true: si es dinamica, lo intenta agregar al atlas
        if (fuente.HasCharacter(c, false, true))
        {
            TMP_Character caracter;
            if (fuente.characterLookupTable.TryGetValue(c, out caracter) &&
                caracter.glyph != null &&
                caracter.glyph.glyphRect.width > 0 &&
                caracter.glyph.glyphRect.height > 0)
                return true;

            // Esta registrado pero sin dibujo (lo que pasaba con OSWALD.otf):
            // el respaldo no entra en juego, asi que cuenta como que no se ve
            return false;
        }

        if (fuente.fallbackFontAssetTable != null)
        {
            foreach (TMP_FontAsset respaldo in fuente.fallbackFontAssetTable)
                if (SeVe(respaldo, c, profundidad + 1))
                    return true;
        }

        return false;
    }

    public static AudioClip SonidoBoton()
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(RUTA_SONIDO);
    }

    public static Sprite SpriteRedondeado()
    {
        return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }

    public static Sprite SpriteCirculo()
    {
        return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    }

    // Vineta: negro transparente en el centro y mas oscuro hacia los bordes.
    // Se genera una sola vez como PNG.
    public static Sprite Vineta()
    {
        return GenerarSprite("vineta.png", 256, 256, (x, y) =>
        {
            float dx = (x / 255f - 0.5f) * 2f;
            float dy = (y / 255f - 0.5f) * 2f;
            float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f;
            float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, r));
            return new Color(0f, 0f, 0f, a * 0.85f);
        });
    }

    // Degradado horizontal: negro a la izquierda que se desvanece hacia la derecha
    public static Sprite DegradadoIzquierda()
    {
        return GenerarSprite("degradado_izquierda.png", 256, 4, (x, y) =>
        {
            float t = x / 255f;
            float a = 1f - Mathf.SmoothStep(0f, 1f, t);
            return new Color(0f, 0f, 0f, a);
        });
    }

    // Degradado vertical: negro abajo que se desvanece hacia arriba
    public static Sprite DegradadoAbajo()
    {
        return GenerarSprite("degradado_abajo.png", 4, 256, (x, y) =>
        {
            float t = y / 255f;
            float a = 1f - Mathf.SmoothStep(0f, 1f, t);
            return new Color(0f, 0f, 0f, a);
        });
    }

    static Sprite GenerarSprite(string archivo, int ancho, int alto, System.Func<int, int, Color> pixel)
    {
        string ruta = CARPETA_UI + archivo;

        if (!System.IO.File.Exists(ruta))
        {
            System.IO.Directory.CreateDirectory(CARPETA_UI);

            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            for (int y = 0; y < alto; y++)
                for (int x = 0; x < ancho; x++)
                    tex.SetPixel(x, y, pixel(x, y));

            System.IO.File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta);
        }

        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    // ---------- Construccion de UI ----------

    public static RectTransform CrearUI(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    public static void Estirar(RectTransform rect, float margen = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(margen, margen);
        rect.offsetMax = new Vector2(-margen, -margen);
    }

    public static Image CrearImagen(string nombre, Transform padre, Sprite sprite, Color color, bool recibeClicks = false)
    {
        RectTransform rect = CrearUI(nombre, padre);
        Image imagen = rect.gameObject.AddComponent<Image>();
        imagen.sprite = sprite;
        imagen.color = color;
        imagen.raycastTarget = recibeClicks;

        if (sprite != null && sprite.border != Vector4.zero)
            imagen.type = Image.Type.Sliced;

        return imagen;
    }

    public static TextMeshProUGUI CrearTexto(string nombre, Transform padre, string texto, float tamanio, Color color,
        TextAlignmentOptions alineacion = TextAlignmentOptions.Center, float espaciado = 0f)
    {
        RectTransform rect = CrearUI(nombre, padre);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = Fuente();
        tmp.text = texto;
        tmp.fontSize = tamanio;
        tmp.color = color;
        tmp.alignment = alineacion;
        tmp.characterSpacing = espaciado;
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static LayoutElement Tamanio(Component c, float ancho, float alto)
    {
        LayoutElement le = c.gameObject.GetComponent<LayoutElement>();
        if (le == null)
            le = c.gameObject.AddComponent<LayoutElement>();

        if (ancho >= 0f) { le.minWidth = ancho; le.preferredWidth = ancho; }
        if (alto >= 0f) { le.minHeight = alto; le.preferredHeight = alto; }
        return le;
    }

    public static VerticalLayoutGroup Vertical(Component c, int padH, int padV, float separacion, TextAnchor alineacion = TextAnchor.UpperCenter)
    {
        VerticalLayoutGroup v = c.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(padH, padH, padV, padV);
        v.spacing = separacion;
        v.childAlignment = alineacion;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;
        return v;
    }

    public static HorizontalLayoutGroup Horizontal(Component c, float separacion, TextAnchor alineacion = TextAnchor.MiddleCenter)
    {
        HorizontalLayoutGroup h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = separacion;
        h.childAlignment = alineacion;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return h;
    }

    // Boton de menu: fondo transparente que se aclara apenas, barra dorada a la izquierda
    // y texto que se pone dorado (lo anima BotonEstilo). Le conecta el click.
    public static Button CrearBoton(string nombre, Transform padre, string texto, float ancho, float alto,
        float tamanioTexto, AudioSource audio, UnityAction alHacerClick, TextAlignmentOptions alineacion = TextAlignmentOptions.Left)
    {
        RectTransform rect = CrearUI(nombre, padre);
        Tamanio(rect, ancho, alto);

        // Zona de click (invisible pero recibe el mouse)
        Image zona = rect.gameObject.AddComponent<Image>();
        zona.color = new Color(0f, 0f, 0f, 0f);

        Image resaltado = CrearImagen("Resaltado", rect, null, new Color(1f, 0.95f, 0.8f, 0f));
        Estirar(resaltado.rectTransform);

        Image barra = CrearImagen("Barra", rect, null, new Color(ORO.r, ORO.g, ORO.b, 0f));
        barra.rectTransform.anchorMin = new Vector2(0f, 0.18f);
        barra.rectTransform.anchorMax = new Vector2(0f, 0.82f);
        barra.rectTransform.pivot = new Vector2(0f, 0.5f);
        barra.rectTransform.sizeDelta = new Vector2(3f, 0f);
        barra.rectTransform.anchoredPosition = Vector2.zero;

        TextMeshProUGUI tmp = CrearTexto("Texto", rect, texto, tamanioTexto, TEXTO, alineacion, 6f);
        Estirar(tmp.rectTransform);
        bool centrado = alineacion == TextAlignmentOptions.Center;
        tmp.rectTransform.offsetMin = new Vector2(centrado ? 0f : 24f, 0f);
        tmp.rectTransform.offsetMax = new Vector2(centrado ? 0f : -12f, 0f);

        Button boton = rect.gameObject.AddComponent<Button>();
        boton.targetGraphic = zona;
        boton.transition = Selectable.Transition.None;
        Navigation nav = boton.navigation;
        nav.mode = Navigation.Mode.None;
        boton.navigation = nav;

        if (alHacerClick != null)
            UnityEventTools.AddVoidPersistentListener(boton.onClick, alHacerClick);

        BotonEstilo estilo = rect.gameObject.AddComponent<BotonEstilo>();
        estilo.texto = tmp;
        estilo.barra = barra;
        estilo.resaltado = resaltado;
        estilo.colorTexto = TEXTO;
        estilo.colorTextoHover = ORO;
        estilo.desplazamientoTexto = centrado ? 0f : 8f;
        estilo.audioSource = audio;
        estilo.sonido = SonidoBoton();

        return boton;
    }

    // Slider fino: riel oscuro, relleno dorado y perilla redonda clara
    public static Slider CrearSlider(string nombre, Transform padre, float ancho)
    {
        RectTransform rect = CrearUI(nombre, padre);
        Tamanio(rect, ancho, 24f);

        Image fondo = CrearImagen("Fondo", rect, SpriteRedondeado(), FONDO_CONTROL);
        fondo.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        fondo.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        fondo.rectTransform.sizeDelta = new Vector2(0f, 6f);

        RectTransform areaRelleno = CrearUI("Area Relleno", rect);
        areaRelleno.anchorMin = new Vector2(0f, 0.5f);
        areaRelleno.anchorMax = new Vector2(1f, 0.5f);
        areaRelleno.sizeDelta = new Vector2(0f, 6f);

        Image relleno = CrearImagen("Relleno", areaRelleno, SpriteRedondeado(), ORO);
        relleno.rectTransform.anchorMin = Vector2.zero;
        relleno.rectTransform.anchorMax = new Vector2(0f, 1f);
        relleno.rectTransform.sizeDelta = Vector2.zero;

        RectTransform areaPerilla = CrearUI("Area Perilla", rect);
        Estirar(areaPerilla);
        areaPerilla.offsetMin = new Vector2(8f, 0f);
        areaPerilla.offsetMax = new Vector2(-8f, 0f);

        Image perilla = CrearImagen("Perilla", areaPerilla, SpriteCirculo(), new Color(0.95f, 0.9f, 0.78f, 1f), true);
        perilla.rectTransform.anchorMin = new Vector2(0f, 0f);
        perilla.rectTransform.anchorMax = new Vector2(0f, 1f);
        perilla.rectTransform.sizeDelta = new Vector2(16f, -8f);

        Slider slider = rect.gameObject.AddComponent<Slider>();
        slider.fillRect = relleno.rectTransform;
        slider.handleRect = perilla.rectTransform;
        slider.targetGraphic = perilla;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        ColorBlock colores = slider.colors;
        colores.normalColor = new Color(0.95f, 0.9f, 0.78f, 1f);
        colores.highlightedColor = ORO;
        colores.pressedColor = ORO;
        colores.selectedColor = new Color(0.95f, 0.9f, 0.78f, 1f);
        colores.fadeDuration = 0.08f;
        slider.colors = colores;

        Navigation nav = slider.navigation;
        nav.mode = Navigation.Mode.None;
        slider.navigation = nav;

        // La zona de click del riel
        Image zona = rect.gameObject.AddComponent<Image>();
        zona.color = new Color(0f, 0f, 0f, 0f);

        return slider;
    }

    // Tarjeta oscura con borde dorado fino que se ajusta a su contenido.
    // La imagen de la raiz es el borde; el fondo oscuro va adentro, 1.5 px mas chico.
    public static RectTransform CrearTarjeta(string nombre, Transform padre, int padH, int padV, float separacion,
        TextAnchor alineacion = TextAnchor.UpperCenter)
    {
        Image borde = CrearImagen(nombre, padre, SpriteRedondeado(), ORO_BORDE);
        RectTransform tarjeta = borde.rectTransform;

        Vertical(tarjeta, padH, padV, separacion, alineacion);
        ContentSizeFitter ajuste = tarjeta.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image fondo = CrearImagen("Fondo", tarjeta, SpriteRedondeado(), FONDO_TARJETA);
        Estirar(fondo.rectTransform, 1.5f);
        fondo.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        return tarjeta;
    }

    // Fila de opcion:  NOMBRE ............ 80%
    //                  ━━━━━━━━━━━━━━━●───
    // Con ValorSlider: el porcentaje se actualiza solo.
    public static Slider CrearFilaSlider(Transform padre, string nombre, string etiqueta, float ancho)
    {
        RectTransform fila = CrearUI("Fila_" + nombre, padre);
        Vertical(fila, 0, 0, 8, TextAnchor.UpperLeft);

        RectTransform textos = CrearUI("Textos", fila);
        Horizontal(textos, 0f, TextAnchor.MiddleLeft);

        TextMeshProUGUI nombreTexto = CrearTexto("Nombre", textos, etiqueta, 20f, TEXTO, TextAlignmentOptions.Left, 6f);
        Tamanio(nombreTexto, ancho - 70f, 28f);

        TextMeshProUGUI valor = CrearTexto("Valor", textos, "100%", 18f, ORO, TextAlignmentOptions.Right, 2f);
        Tamanio(valor, 70f, 28f);

        Slider slider = CrearSlider("Slider", fila, ancho);

        ValorSlider mostrar = fila.gameObject.AddComponent<ValorSlider>();
        mostrar.slider = slider;
        mostrar.texto = valor;

        return slider;
    }

    // Linea dorada fina (separadores del titulo)
    public static Image CrearLinea(string nombre, Transform padre, float ancho, float alto = 1.5f)
    {
        Image linea = CrearImagen(nombre, padre, null, ORO_LINEA);
        Tamanio(linea, ancho, alto);
        return linea;
    }

    // AudioSource para los sonidos de la interfaz (suena aunque el juego este en pausa)
    public static AudioSource CrearAudioUI(Transform padre)
    {
        AudioSource audio = Undo.AddComponent<AudioSource>(padre.gameObject);
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;
        audio.ignoreListenerPause = true;
        return audio;
    }

    public static void AsignarReferencia(Object objeto, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(objeto);
        SerializedProperty prop = so.FindProperty(campo);

        if (prop == null)
        {
            Debug.LogWarning("[EstiloEntreArboles] No existe el campo '" + campo + "' en " + objeto.name);
            return;
        }

        prop.objectReferenceValue = valor;
        so.ApplyModifiedProperties();
    }

    public static GameObject BuscarEnEscena(string nombre)
    {
        // Incluye objetos desactivados
        foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name == nombre && t.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(t))
                return t.gameObject;
        }

        return null;
    }

    // ---------- Guardado verificado ----------

    // Guarda la escena y comprueba en disco que realmente se escribio y que
    // contiene el objeto creado. Deja el resultado en la Console (y en Editor.log).
    public static string GuardarEscena(UnityEngine.SceneManagement.Scene escena, string objetoQueDebeEstar, string etiqueta)
    {
        string ruta = escena.path;

        if (string.IsNullOrEmpty(ruta))
        {
            string error = "NO se guardó: la escena no tiene archivo (es una escena sin título). Usá File > Save As.";
            Debug.LogError("[" + etiqueta + "] " + error);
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
            Debug.LogError("[" + etiqueta + "] " + error);
            return error;
        }

        System.DateTime despues = System.IO.File.Exists(rutaCompleta)
            ? System.IO.File.GetLastWriteTime(rutaCompleta)
            : System.DateTime.MinValue;

        bool seEscribio = despues > antes;
        bool tieneObjeto = false;
        if (seEscribio)
        {
            string contenido = System.IO.File.ReadAllText(rutaCompleta);
            tieneObjeto = contenido.Contains("m_Name: " + objetoQueDebeEstar + "\n") ||
                          contenido.Contains("m_Name: " + objetoQueDebeEstar + "\r\n");
        }

        if (ok && seEscribio && tieneObjeto)
        {
            string mensaje = "Escena guardada en:\n" + rutaCompleta + "\n(" + despues.ToString("dd/MM/yyyy HH:mm:ss") + ")";
            Debug.Log("[" + etiqueta + "] GUARDADO OK: " + rutaCompleta + " " + despues.ToString("dd/MM/yyyy HH:mm:ss"));
            return mensaje;
        }

        string problema =
            "NO se pudo confirmar el guardado de " + rutaCompleta +
            "\nSaveScene devolvió: " + ok +
            "\nArchivo modificado: " + (seEscribio ? "sí (" + despues.ToString("HH:mm:ss") + ")" : "no (sigue con fecha " + antes.ToString("dd/MM/yyyy HH:mm:ss") + ")") +
            "\nContiene " + objetoQueDebeEstar + ": " + (tieneObjeto ? "sí" : "no") +
            "\nRevisá la Console por errores.";

        Debug.LogError("[" + etiqueta + "] " + problema.Replace("\n", " | "));
        return problema;
    }
}
