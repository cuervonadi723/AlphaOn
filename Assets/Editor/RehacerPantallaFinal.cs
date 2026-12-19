using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using E = EstiloEntreArboles;

// Arma la pantalla final nueva ("Gracias por jugar") dentro de SampleScene.
// Se usa desde el menu: Entre Árboles > Rehacer pantalla final
//
// - Crea "PantallaFinal_UI": fondo negro + vineta, "FIN" en dorado, "GRACIAS POR JUGAR",
//   linea dorada, una frase de cierre y el boton "Volver al menú".
// - Le agrega PantallaFinal (animacion de entrada y salida) y la conecta a DormirInteraccion.
// - El panel viejo (PanelFinal) queda desactivado, no se borra.
// - Guarda la escena y verifica el archivo. Si lo corres de nuevo, reemplaza la pantalla nueva.
public static class RehacerPantallaFinal
{
    const string NOMBRE = "PantallaFinal_UI";
    const string NOMBRE_VIEJO = "PanelFinal";

    [MenuItem("Entre Árboles/Rehacer pantalla final")]
    static void Rehacer()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Rehacer pantalla final", "Salí del modo Play antes de rehacer la pantalla.", "OK");
            return;
        }

        DormirInteraccion dormir = Object.FindObjectOfType<DormirInteraccion>(true);
        if (dormir == null)
        {
            EditorUtility.DisplayDialog("Rehacer pantalla final", "No encontré DormirInteraccion en la escena abierta. Abrí SampleScene.", "OK");
            return;
        }

        GameObject viejo = E.BuscarEnEscena(NOMBRE_VIEJO);
        Transform canvas = viejo != null ? viejo.transform.parent
            : (dormir.panelFinal != null ? dormir.panelFinal.transform.parent : null);

        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Rehacer pantalla final", "No encontré el Canvas de la pantalla final.", "OK");
            return;
        }

        TMP_FontAsset fuente = E.Fuente();
        Sprite vineta = E.Vineta();

        Undo.SetCurrentGroupName("Rehacer pantalla final");
        int grupoUndo = Undo.GetCurrentGroup();

        Transform existente = canvas.Find(NOMBRE);
        if (existente != null)
            Undo.DestroyObjectImmediate(existente.gameObject);

        // ---------- Raiz: toda la pantalla, encima de todo (incluido el fundido negro) ----------
        RectTransform raiz = E.CrearUI(NOMBRE, canvas);
        raiz.SetAsLastSibling();
        E.Estirar(raiz);

        CanvasGroup grupo = raiz.gameObject.AddComponent<CanvasGroup>();
        AudioSource audio = E.CrearAudioUI(raiz);

        Image fondo = E.CrearImagen("Fondo", raiz, null, new Color(0.02f, 0.02f, 0.018f, 1f), true);
        E.Estirar(fondo.rectTransform);

        Image imagenVineta = E.CrearImagen("Vineta", raiz, vineta, Color.white);
        E.Estirar(imagenVineta.rectTransform);

        // ---------- Textos (posiciones fijas desde el centro: se animan subiendo) ----------
        CanvasGroup fin = Elemento(raiz, "Fin", 150f, 600f, 40f);
        Texto(fin.transform, "FIN", 22f, E.ORO, 28f);

        CanvasGroup titulo = Elemento(raiz, "Titulo", 72f, 1400f, 110f);
        Texto(titulo.transform, "GRACIAS POR JUGAR", 88f, E.TEXTO, 10f);

        // La linea se abre desde el centro (PantallaFinal anima su ancho)
        RectTransform contenedorLinea = E.CrearUI("Linea", raiz);
        Centrar(contenedorLinea, 4f, 460f, 2f);
        Image linea = E.CrearImagen("Trazo", contenedorLinea, null, E.ORO_LINEA);
        RectTransform rectLinea = linea.rectTransform;
        rectLinea.anchorMin = rectLinea.anchorMax = rectLinea.pivot = new Vector2(0.5f, 0.5f);
        rectLinea.sizeDelta = new Vector2(460f, 2f);
        rectLinea.anchoredPosition = Vector2.zero;

        CanvasGroup frase = Elemento(raiz, "Frase", -44f, 1200f, 44f);
        TextMeshProUGUI textoFrase = Texto(frase.transform, "Lograste salir del bosque.", 28f, E.TEXTO_APAGADO, 2f);
        textoFrase.fontStyle = FontStyles.Italic;

        CanvasGroup nombreJuego = Elemento(raiz, "NombreJuego", -92f, 800f, 30f);
        Texto(nombreJuego.transform, "ENTRE ÁRBOLES", 17f, E.ORO_LINEA, 22f);

        // ---------- Boton ----------
        CanvasGroup grupoBoton = Elemento(raiz, "Boton", -210f, 360f, 60f);
        PantallaFinal pantalla = raiz.gameObject.AddComponent<PantallaFinal>();
        Button boton = E.CrearBoton("BotonVolver", grupoBoton.transform, "VOLVER AL MENÚ", 360f, 60f, 26f, audio,
            pantalla.VolverAlMenu, TextAlignmentOptions.Center);
        E.Estirar((RectTransform)boton.transform);

        // Marco fino dorado alrededor del boton, para que se lea como boton en una pantalla vacia
        Image marco = E.CrearImagen("Marco", grupoBoton.transform, E.SpriteRedondeado(), E.ORO_BORDE);
        E.Estirar(marco.rectTransform);
        marco.transform.SetAsFirstSibling();
        Image interior = E.CrearImagen("Interior", marco.transform, E.SpriteRedondeado(), new Color(0.04f, 0.035f, 0.03f, 0.9f));
        E.Estirar(interior.rectTransform, 1.5f);

        // ---------- Cortina para la salida (fundido a negro) ----------
        Image cortina = E.CrearImagen("Cortina", raiz, null, new Color(0f, 0f, 0f, 0f));
        E.Estirar(cortina.rectTransform);

        // ---------- Conectar ----------
        pantalla.grupo = grupo;
        pantalla.elementos = new CanvasGroup[] { fin, titulo, frase, nombreJuego };
        pantalla.linea = rectLinea;
        pantalla.boton = grupoBoton;
        pantalla.cortina = cortina;
        pantalla.audioFinal = dormir.audioSource;

        raiz.gameObject.SetActive(false);

        E.AsignarReferencia(dormir, "panelFinal", raiz.gameObject);

        if (viejo != null && viejo.activeSelf)
        {
            Undo.RecordObject(viejo, "Desactivar pantalla final vieja");
            viejo.SetActive(false);
        }

        Undo.CollapseUndoOperations(grupoUndo);

        UnityEngine.SceneManagement.Scene escena = dormir.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = raiz.gameObject;

        string resultadoGuardado = E.GuardarEscena(escena, NOMBRE, "RehacerPantallaFinal");

        string noSeVen = E.CaracteresQueNoSeVen(fuente);
        string resultadoFuente = noSeVen == ""
            ? "Fuente OK: se ven todas las tildes, la ñ, ¿ y ¡."
            : "ATENCIÓN: estos caracteres NO se van a ver: " + noSeVen;

        EditorUtility.DisplayDialog(
            "Rehacer pantalla final",
            "Pantalla final creada y conectada a DormirInteraccion." +
            (viejo != null ? "\nEl panel viejo (" + NOMBRE_VIEJO + ") quedó desactivado." : "") +
            (dormir.audioSource == null ? "\nAviso: DormirInteraccion no tiene audioSource (el helicóptero no se va a apagar con fundido)." : "") +
            "\n" + resultadoFuente +
            "\n\nPara probarla: dale Play y apretá U (solo funciona en el editor)." +
            "\n\n" + resultadoGuardado,
            "OK");
    }

    // Bloque centrado con CanvasGroup (para el fundido), a una altura fija desde el centro
    static CanvasGroup Elemento(Transform padre, string nombre, float y, float ancho, float alto)
    {
        RectTransform rect = E.CrearUI(nombre, padre);
        Centrar(rect, y, ancho, alto);
        CanvasGroup g = rect.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 1f;
        return g;
    }

    static void Centrar(RectTransform rect, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(ancho, alto);
        rect.anchoredPosition = new Vector2(0f, y);
    }

    static TextMeshProUGUI Texto(Transform padre, string texto, float tamanio, Color color, float espaciado)
    {
        TextMeshProUGUI tmp = E.CrearTexto("Texto", padre, texto, tamanio, color, TextAlignmentOptions.Center, espaciado);
        E.Estirar(tmp.rectTransform);
        return tmp;
    }
}
