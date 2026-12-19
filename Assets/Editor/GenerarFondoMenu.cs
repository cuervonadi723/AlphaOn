using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Genera la escena "MenuFondo": una copia de SampleScene solo con lo visual
// (terreno, arboles, lago, casa, luces, cielo, niebla, post-procesado)
// y una camara que muestra varias tomas lentas con fundido. El menu principal
// la carga detras (FondoMenu).
// Se usa desde el menu: Entre Árboles > Generar escena de fondo del menú
//
// - Saca: jugador, UI, EventSystem, todos los sonidos y los scripts del juego.
// - Conserva solo scripts visuales: agua (MovimientoAgua), fuego (FireFlicker)
//   e iluminacion (ForzarLightingEscena). Sube un poco la niebla SOLO en esta escena.
// - Tomas: la cabaña junto al lago, la antena vista desde el bosque y la camioneta
//   chocada con su humo. Se eligen solas (ver DisenarTomas) para que el fondo quede
//   tapado por arboles, construcciones o niebla, y no se vean cerros pelados ni el
//   borde del mapa. Cada toma queda como objeto editable (Inicio y Fin).
// - Si ya existia MenuFondo con tomas ajustadas a mano, las conserva.
// - Agrega la escena a Build Settings. SampleScene NO se modifica.
public static class GenerarFondoMenu
{
    const string ESCENA_JUEGO = "Assets/Scenes/SampleScene.unity";
    const string ESCENA_FONDO = "Assets/Scenes/MenuFondo.unity";
    const string NOMBRE_TOMAS = "TomasCamara";
    const string NOMBRE_CAMARA = "CamaraMenu";

    // Niebla del menu (exponencial cuadrada). En el juego es 0.004.
    const float NIEBLA_MENU = 0.012f;

    // Scripts del proyecto que se conservan (todos los demas de Assets/Scripts se quitan)
    static readonly HashSet<string> SCRIPTS_VISUALES = new HashSet<string>
    {
        "MovimientoAgua", "FireFlicker", "ForzarLightingEscena"
    };

    struct TomaGuardada
    {
        public Vector3 inicioPos, finPos;
        public Quaternion inicioRot, finRot;
        public float duracion;
    }

    [MenuItem("Entre Árboles/Generar escena de fondo del menú")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Fondo del menú", "Salí del modo Play antes de generar el fondo.", "OK");
            return;
        }

        if (!System.IO.File.Exists(ESCENA_JUEGO))
        {
            EditorUtility.DisplayDialog("Fondo del menú", "No encontré " + ESCENA_JUEGO, "OK");
            return;
        }

        // Puede haber cambios sin guardar en las escenas abiertas
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        SceneSetup[] escenasAbiertas = EditorSceneManager.GetSceneManagerSetup();
        string resultado;

        try
        {
            EditorUtility.DisplayProgressBar("Fondo del menú", "Leyendo las tomas anteriores...", 0.05f);
            Dictionary<string, TomaGuardada> tomasAnteriores = LeerTomasAnteriores();

            EditorUtility.DisplayProgressBar("Fondo del menú", "Copiando SampleScene...", 0.15f);
            if (System.IO.File.Exists(ESCENA_FONDO))
            {
                // Sobrescribo el contenido y conservo el .meta (mismo GUID: Build Settings sigue valido)
                System.IO.File.Copy(ESCENA_JUEGO, ESCENA_FONDO, true);
                AssetDatabase.ImportAsset(ESCENA_FONDO, ImportAssetOptions.ForceUpdate);
            }
            else if (!AssetDatabase.CopyAsset(ESCENA_JUEGO, ESCENA_FONDO))
            {
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("Fondo del menú", "No pude copiar " + ESCENA_JUEGO + " a " + ESCENA_FONDO, "OK");
                return;
            }

            Scene escena = EditorSceneManager.OpenScene(ESCENA_FONDO, OpenSceneMode.Single);

            EditorUtility.DisplayProgressBar("Fondo del menú", "Separando la cámara del jugador...", 0.25f);
            Camera camara = PrepararCamara(escena);

            EditorUtility.DisplayProgressBar("Fondo del menú", "Quitando jugador, UI y sonidos...", 0.35f);
            int borrados = BorrarObjetosDeJuego(escena, camara);

            EditorUtility.DisplayProgressBar("Fondo del menú", "Quitando scripts del juego...", 0.45f);
            int scriptsQuitados = QuitarScripts(escena);

            EditorUtility.DisplayProgressBar("Fondo del menú", "Subiendo la niebla del menú...", 0.5f);
            SubirNiebla(escena);

            EditorUtility.DisplayProgressBar("Fondo del menú", "Buscando las mejores tomas...", 0.6f);
            string informeTomas;
            TomaCamara[] tomas = CrearTomas(escena, tomasAnteriores, out informeTomas);

            string avisoCamara = "";
            if (camara != null)
            {
                CamaraTomas director = camara.gameObject.AddComponent<CamaraTomas>();
                director.tomas = tomas;

                // Arranca ubicada en la primera toma
                if (tomas.Length > 0 && tomas[0].inicio != null)
                    camara.transform.SetPositionAndRotation(tomas[0].inicio.position, tomas[0].inicio.rotation);
            }
            else
            {
                avisoCamara = "\nATENCIÓN: no encontré la cámara del jugador.";
            }

            EditorUtility.DisplayProgressBar("Fondo del menú", "Guardando...", 0.9f);
            EditorSceneManager.MarkSceneDirty(escena);
            string guardado = EstiloEntreArboles.GuardarEscena(escena, NOMBRE_TOMAS, "GenerarFondoMenu");

            bool enBuild = AgregarABuildSettings();

            resultado =
                "Escena de fondo generada: " + ESCENA_FONDO +
                "\n- Objetos de juego quitados: " + borrados +
                "\n- Scripts de juego quitados: " + scriptsQuitados +
                "\n- Niebla del menú: " + NIEBLA_MENU + " (en el juego no cambia)" +
                (enBuild ? "\n- Agregada a Build Settings." : "") +
                "\n\nTomas:" + informeTomas +
                avisoCamara +
                "\n\n" + guardado;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        // Vuelvo a abrir lo que estaba abierto antes
        if (escenasAbiertas != null && escenasAbiertas.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(escenasAbiertas);

        Debug.Log("[GenerarFondoMenu] " + resultado.Replace("\n", " | "));
        EditorUtility.DisplayDialog("Fondo del menú", resultado, "OK");
    }

    // ---------- Tomas anteriores (ajustadas a mano) ----------

    static Dictionary<string, TomaGuardada> LeerTomasAnteriores()
    {
        Dictionary<string, TomaGuardada> tomas = new Dictionary<string, TomaGuardada>();

        if (!System.IO.File.Exists(ESCENA_FONDO))
            return tomas;

        Scene anterior = EditorSceneManager.OpenScene(ESCENA_FONDO, OpenSceneMode.Additive);

        foreach (GameObject raiz in anterior.GetRootGameObjects())
        {
            if (raiz.name != NOMBRE_TOMAS)
                continue;

            foreach (TomaCamara toma in raiz.GetComponentsInChildren<TomaCamara>(true))
            {
                if (toma.inicio == null || toma.fin == null)
                    continue;

                tomas[toma.name] = new TomaGuardada
                {
                    inicioPos = toma.inicio.position,
                    inicioRot = toma.inicio.rotation,
                    finPos = toma.fin.position,
                    finRot = toma.fin.rotation,
                    duracion = toma.duracion
                };
            }
        }

        EditorSceneManager.CloseScene(anterior, true);
        return tomas;
    }

    // ---------- Camara: la del jugador, con su post-procesado ----------

    static Camera PrepararCamara(Scene escena)
    {
        PlayerStats jugador = BuscarEnEscena<PlayerStats>(escena);
        Camera camara = null;

        if (jugador != null)
            camara = jugador.GetComponentInChildren<Camera>(true);

        if (camara == null)
        {
            foreach (Camera c in TodosEnEscena<Camera>(escena))
            {
                if (c.CompareTag("MainCamera"))
                {
                    camara = c;
                    break;
                }
            }
        }

        if (camara == null)
            return null;

        DesempaquetarSiHaceFalta(camara.gameObject);

        camara.transform.SetParent(null, true);
        camara.gameObject.name = NOMBRE_CAMARA;
        camara.gameObject.SetActive(true);
        camara.enabled = true;

        // La musica del menu la escucha el AudioListener del propio menu
        foreach (AudioListener oido in camara.GetComponents<AudioListener>())
            Object.DestroyImmediate(oido);

        // Hijos de la camara (manos, herramientas): afuera
        for (int i = camara.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(camara.transform.GetChild(i).gameObject);

        return camara;
    }

    // ---------- Limpieza ----------

    static int BorrarObjetosDeJuego(Scene escena, Camera camaraMenu)
    {
        List<GameObject> borrar = new List<GameObject>();

        PlayerStats jugador = BuscarEnEscena<PlayerStats>(escena);
        if (jugador != null)
            borrar.Add(jugador.gameObject);

        // UI en pantalla (HUD, menus). Los carteles 3D (World Space) son parte del escenario.
        foreach (Canvas c in TodosEnEscena<Canvas>(escena))
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace)
                borrar.Add(c.gameObject);

        foreach (UnityEngine.EventSystems.EventSystem e in TodosEnEscena<UnityEngine.EventSystems.EventSystem>(escena))
            borrar.Add(e.gameObject);

        foreach (Camera c in TodosEnEscena<Camera>(escena))
            if (c != camaraMenu)
                borrar.Add(c.gameObject);

        int cantidad = 0;
        foreach (GameObject go in borrar)
        {
            if (go == null)
                continue;

            DesempaquetarSiHaceFalta(go);
            Object.DestroyImmediate(go);
            cantidad++;
        }

        // Sonidos: el menu ya tiene su ambiente y su musica
        foreach (AudioSource s in TodosEnEscena<AudioSource>(escena))
            Quitar(s);

        foreach (AudioListener l in TodosEnEscena<AudioListener>(escena))
            Quitar(l);

        return cantidad;
    }

    static int QuitarScripts(Scene escena)
    {
        int cantidad = 0;

        // Varias pasadas por si algun script depende de otro (RequireComponent)
        for (int pasada = 0; pasada < 3; pasada++)
        {
            foreach (MonoBehaviour mb in TodosEnEscena<MonoBehaviour>(escena))
            {
                if (mb == null)
                    continue;

                MonoScript script = MonoScript.FromMonoBehaviour(mb);
                string ruta = script != null ? AssetDatabase.GetAssetPath(script) : "";

                if (!ruta.StartsWith("Assets/Scripts/"))
                    continue;

                if (SCRIPTS_VISUALES.Contains(script.name))
                    continue;

                if (Quitar(mb))
                    cantidad++;
            }
        }

        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

        return cantidad;
    }

    // ---------- Niebla (solo en esta escena) ----------

    static void SubirNiebla(Scene escena)
    {
        foreach (ForzarLightingEscena luz in TodosEnEscena<ForzarLightingEscena>(escena))
        {
            luz.usarNiebla = true;
            luz.densidadNiebla = Mathf.Max(luz.densidadNiebla, NIEBLA_MENU);
        }

        // Tambien en los ajustes de iluminacion guardados en la escena
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = Mathf.Max(RenderSettings.fogDensity, NIEBLA_MENU);
    }

    static float DensidadNiebla(Scene escena)
    {
        foreach (ForzarLightingEscena luz in TodosEnEscena<ForzarLightingEscena>(escena))
            if (luz.usarNiebla)
                return luz.densidadNiebla;

        return RenderSettings.fog ? RenderSettings.fogDensity : 0f;
    }

    // ---------- Tomas ----------

    static TomaCamara[] CrearTomas(Scene escena, Dictionary<string, TomaGuardada> anteriores, out string informe)
    {
        informe = "";

        GameObject raiz = new GameObject(NOMBRE_TOMAS);
        SceneManager.MoveGameObjectToScene(raiz, escena);

        // Datos para elegir tomas automaticamente
        Terrain terreno = BuscarEnEscena<Terrain>(escena);
        GameObject agua = BuscarPorNombre(escena, "Water");
        GameObject montania = BuscarPorNombreQueEmpiece(escena, "FondoMonta");

        bool puedeDisenar = terreno != null;
        if (puedeDisenar)
        {
            Physics.SyncTransforms();
            DisenarTomas.Preparar(
                terreno,
                agua != null ? agua.transform.position.y : float.MinValue,
                DensidadNiebla(escena),
                montania != null ? montania.transform : null,
                agua != null ? agua.transform : null);
        }

        List<TomaCamara> tomas = new List<TomaCamara>();

        // 1) La cabaña junto al lago
        GameObject cabania = BuscarPorNombre(escena, "mainHouse") ?? BuscarPorNombreQueEmpiece(escena, "House_Prefab") ?? BuscarPorNombre(escena, "Casa");
        AgregarToma(tomas, raiz, "Toma_Cabana", "la cabaña", cabania, null, anteriores, puedeDisenar,
            new float[] { 14f, 20f, 28f }, new float[] { 1.8f, 3.2f }, false, 0f, ref informe);

        // 2) La antena vista desde el bosque (mas lejos, entre los arboles)
        GameObject antena = BuscarPorNombre(escena, "antena") ?? BuscarPorNombre(escena, "shed");
        AgregarToma(tomas, raiz, "Toma_Antena", "la antena", antena, null, anteriores, puedeDisenar,
            new float[] { 30f, 45f, 60f }, new float[] { 1.8f, 3f }, true, 0.25f, ref informe);

        // 3) La camioneta chocada con su humo
        GameObject camioneta = BuscarPorNombreQueEmpiece(escena, "crashed-abondoned-truck") ?? BuscarPorNombreQueEmpiece(escena, "crashed");
        GameObject humo = BuscarPorNombre(escena, "Smoke");
        AgregarToma(tomas, raiz, "Toma_Camioneta", "la camioneta", camioneta, humo, anteriores, puedeDisenar,
            new float[] { 8f, 12f, 17f }, new float[] { 1.7f, 2.6f }, false, 0f, ref informe);

        if (tomas.Count == 0)
            informe += "\n  ATENCIÓN: no se pudo armar ninguna toma.";

        return tomas.ToArray();
    }

    static void AgregarToma(List<TomaCamara> tomas, GameObject raiz, string nombre, string descripcion,
        GameObject objeto, GameObject humo, Dictionary<string, TomaGuardada> anteriores, bool puedeDisenar,
        float[] distancias, float[] alturas, bool desdeElBosque, float mirarMasArriba, ref string informe)
    {
        TomaGuardada guardada;
        bool hayAnterior = anteriores.TryGetValue(nombre, out guardada);

        Vector3 inicioPos, finPos;
        Quaternion inicioRot, finRot;
        float duracion = 10f;
        string detalle;

        if (hayAnterior)
        {
            inicioPos = guardada.inicioPos; inicioRot = guardada.inicioRot;
            finPos = guardada.finPos; finRot = guardada.finRot;
            duracion = guardada.duracion;
            detalle = "se conservó la que ajustaste a mano";
        }
        else
        {
            Bounds limites;
            if (objeto == null || !DisenarTomas.Limites(objeto, out limites))
            {
                informe += "\n  - " + descripcion + ": NO encontré el objeto en la escena (se omite).";
                return;
            }

            if (!puedeDisenar)
            {
                informe += "\n  - " + descripcion + ": no hay terreno para calcular la toma (se omite).";
                return;
            }

            // Hacia donde mira: el centro del objeto, un poco mas arriba si se pide,
            // y para la camioneta, un poco hacia el humo
            Vector3 mirar = limites.center + Vector3.up * (limites.extents.y * mirarMasArriba);
            if (humo != null)
                mirar = Vector3.Lerp(mirar, humo.transform.position + Vector3.up * 2f, 0.35f);

            DisenarTomas.Resultado r = DisenarTomas.Elegir(new DisenarTomas.Sujeto
            {
                nombre = descripcion,
                raiz = objeto.transform,
                limites = limites,
                mirarA = mirar,
                distancias = distancias,
                alturas = alturas,
                premiarArbolesCerca = desdeElBosque
            });

            if (!r.ok)
            {
                informe += "\n  - " + descripcion + ": no encontré ningún lugar con el objeto a la vista (se omite).";
                return;
            }

            inicioPos = r.inicio.posicion; inicioRot = r.inicio.rotacion;
            finPos = r.fin.posicion; finRot = r.fin.rotacion;

            string calidad = r.puntaje >= 0.5f ? "muy buena" : r.puntaje >= 0.2f ? "buena" : r.puntaje >= 0f ? "aceptable" : "floja, conviene ajustarla a mano";
            detalle = "calculada (fondo " + calidad + ", puntaje " + r.puntaje.ToString("0.00") + ")";
        }

        GameObject go = new GameObject(nombre);
        go.transform.SetParent(raiz.transform, false);

        GameObject inicio = new GameObject("Inicio");
        inicio.transform.SetParent(go.transform, false);
        inicio.transform.SetPositionAndRotation(inicioPos, inicioRot);

        GameObject fin = new GameObject("Fin");
        fin.transform.SetParent(go.transform, false);
        fin.transform.SetPositionAndRotation(finPos, finRot);

        TomaCamara toma = go.AddComponent<TomaCamara>();
        toma.inicio = inicio.transform;
        toma.fin = fin.transform;
        toma.duracion = duracion;

        tomas.Add(toma);
        informe += "\n  - " + descripcion + ": " + detalle;
    }

    static GameObject BuscarPorNombreQueEmpiece(Scene escena, string inicio)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name.Trim().StartsWith(inicio, System.StringComparison.OrdinalIgnoreCase))
                    return t.gameObject;

        return null;
    }

    // ---------- Build Settings ----------

    static bool AgregarABuildSettings()
    {
        List<EditorBuildSettingsScene> escenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        for (int i = 0; i < escenas.Count; i++)
        {
            if (escenas[i].path == ESCENA_FONDO)
            {
                // La rehago para que el GUID quede al dia
                escenas[i] = new EditorBuildSettingsScene(ESCENA_FONDO, true);
                EditorBuildSettings.scenes = escenas.ToArray();
                return true;
            }
        }

        escenas.Add(new EditorBuildSettingsScene(ESCENA_FONDO, true));
        EditorBuildSettings.scenes = escenas.ToArray();
        return true;
    }

    // ---------- Utilidades ----------

    // Quita un componente. Si es parte de un prefab y Unity no deja, desempaqueta y reintenta.
    // Devuelve false si no se pudo (por ejemplo, otro componente lo necesita: se reintenta en otra pasada).
    static bool Quitar(Component c)
    {
        if (c == null)
            return false;

        try
        {
            Object.DestroyImmediate(c);
        }
        catch (System.Exception)
        {
        }

        if (c == null)
            return true;

        try
        {
            DesempaquetarSiHaceFalta(c.gameObject);
            Object.DestroyImmediate(c);
        }
        catch (System.Exception)
        {
        }

        return c == null;
    }

    static void DesempaquetarSiHaceFalta(GameObject go)
    {
        if (!PrefabUtility.IsPartOfPrefabInstance(go))
            return;

        GameObject raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
        if (raiz != null)
            PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    }

    static List<T> TodosEnEscena<T>(Scene escena) where T : Component
    {
        List<T> lista = new List<T>();
        foreach (GameObject raiz in escena.GetRootGameObjects())
            lista.AddRange(raiz.GetComponentsInChildren<T>(true));
        return lista;
    }

    static T BuscarEnEscena<T>(Scene escena) where T : Component
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            T c = raiz.GetComponentInChildren<T>(true);
            if (c != null)
                return c;
        }
        return null;
    }

    static GameObject BuscarPorNombre(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            if (raiz.name == nombre)
                return raiz;

            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre)
                    return t.gameObject;
        }
        return null;
    }
}
