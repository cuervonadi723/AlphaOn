using UnityEngine;
using TMPro;

public class PlayerInput : MonoBehaviour
{
    public HotbarUI hotbar;
    public CraftingSystem crafting;
    public float rango = 7f;

    public TextMeshProUGUI interactuarTexto;
    public GameObject lataVaciaPrefab;
    public GameObject botellaVaciaPrefab;
    public Transform puntoSoltar;

    [Header("Audios")]
    public AudioSource audioSource;
    public AudioClip sonidoComerLata;
    public AudioClip sonidoVenda;
    public AudioClip sonidoTomarAgua;


    RaycastHit hit;

    // true si el raycast esta apuntando a algo con lo que se interactua con E (lo setea Detectar)
    public static bool MirandoInteractuable { get; private set; }

    // Para los scripts que usan trigger + E (puerta, radio, mesa, libro):
    // solo responden si el jugador NO esta mirando otro interactuable
    // y no hay una nota, la mochila o el libro abiertos.
    // Asi una sola E no activa dos cosas a la vez.
    public static bool PuedeInteractuarPorTrigger()
    {
        return !MirandoInteractuable && !HayPanelAbierto();
    }

    // Mochila, libro de crafteo o una nota abiertos: el jugador no usa herramientas ni interactua
    public static bool HayPanelAbierto()
    {
        return NotaUI.NotaAbiertaGlobal ||
               MochilaUI.MochilaAbiertaGlobal ||
               LibroCrafteoUI.LibroAbiertoGlobal;
    }

    void OnDisable()
    {
        MirandoInteractuable = false;
        OutlineObjetivo = null;
    }

    void Update()
    {
        // En pausa, en la pantalla final o con la mochila abierta el jugador no responde:
        // se apagan juntos el texto y el outline para que no queden colgados
        if (MenuPausa.InputBloqueado || MochilaUI.MochilaAbiertaGlobal)
        {
            MostrarObjetivo("", false, null);
            return;
        }

        Detectar();

        // Con una nota abierta, la E sirve para cerrarla (lo maneja NotaUI), no para interactuar
        if (Input.GetKeyDown(KeyCode.E) && !NotaUI.NotaAbiertaGlobal)
        {
            Interactuar();
        }

        if (crafting == null) return;



        for (int i = 0; i < crafting.recetas.Length; i++)
        {
            CraftingSystem.Crafteos crafteo = (CraftingSystem.Crafteos)i;

            if (Input.GetKeyDown(crafting.TeclaDeCrafteo(crafteo)))
            {
                crafting.Craftear(crafteo);
            }
        }

        // Con una nota abierta el click no usa la herramienta
        if (Input.GetMouseButtonDown(0) && !NotaUI.NotaAbiertaGlobal)
            UsarHerramienta();
    }

    // ---------- DETECCION DEL OBJETIVO ----------
    // Un solo rayo decide a que apunta el jugador. De ese mismo resultado salen
    // el texto ("TOMAR", "TALAR"...), el outline, la E y el click.
    // Antes el outline (OutlineRaycast) tiraba su propio rayo con otras reglas,
    // y por eso a veces habia outline sin texto en objetos del piso.

    // Objeto con outline al que apunta el jugador (lo prende OutlineRaycast)
    public static Outline OutlineObjetivo { get; private set; }

    [Header("Deteccion")]
    [Tooltip("Si el rayo toca el terreno y justo detras (a esta distancia) hay un objeto, se toma el objeto. Sirve para ramas, latas o botellas medio enterradas.")]
    public float toleranciaSuelo = 0.35f;

    static readonly RaycastHit[] hitsBuffer = new RaycastHit[16];
    int capaSuelo = -1;

    // Devuelve el primer collider "real" que mira el jugador:
    // - ignora sus propios colliders
    // - ignora triggers que no son interactuables (zonas de la puerta, radio, casa...)
    // - si lo primero es el terreno y hay un objeto interactuable pegado detras, devuelve el objeto
    bool RaycastObjetivo(out RaycastHit resultado)
    {
        resultado = new RaycastHit();

        Camera cam = Camera.main;
        if (cam == null)
            return false;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        int cantidad = Physics.RaycastNonAlloc(ray, hitsBuffer, rango, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        if (cantidad == 0)
            return false;

        System.Array.Sort(hitsBuffer, 0, cantidad, Comparer.Instancia);

        for (int i = 0; i < cantidad; i++)
        {
            Collider col = hitsBuffer[i].collider;

            if (col == null || col.transform.IsChildOf(transform))
                continue;

            bool interactuable = EsInteractuable(col);

            if (col.isTrigger && !interactuable)
                continue;

            if (interactuable)
            {
                resultado = hitsBuffer[i];
                return true;
            }

            // Collider solido que no es interactuable: tapa todo lo que hay detras,
            // salvo que sea el suelo y el objeto este practicamente pegado
            if (EsSuelo(col))
            {
                for (int j = i + 1; j < cantidad; j++)
                {
                    if (hitsBuffer[j].distance - hitsBuffer[i].distance > toleranciaSuelo)
                        break;

                    Collider detras = hitsBuffer[j].collider;
                    if (detras != null && EsInteractuable(detras))
                    {
                        resultado = hitsBuffer[j];
                        return true;
                    }
                }
            }

            resultado = hitsBuffer[i];
            return true;
        }

        return false;
    }

    class Comparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly Comparer Instancia = new Comparer();
        public int Compare(RaycastHit a, RaycastHit b) { return a.distance.CompareTo(b.distance); }
    }

    bool EsSuelo(Collider col)
    {
        if (col is TerrainCollider)
            return true;

        if (capaSuelo == -1)
            capaSuelo = LayerMask.NameToLayer("Ground");

        return capaSuelo >= 0 && col.gameObject.layer == capaSuelo;
    }

    // Todo lo que el jugador puede usar con E o con click, mas lo que tiene outline
    // (puerta, radio, mesa... que se usan por trigger pero se resaltan igual)
    static bool EsInteractuable(Collider col)
    {
        return EsObjetivoDeJugador(col) || col.GetComponentInParent<Outline>() != null;
    }

    static bool EsObjetivoDeJugador(Collider col)
    {
        return col.GetComponentInParent<Recolectable>() != null ||
               col.GetComponentInParent<Tree>() != null ||
               col.GetComponentInParent<RockNode>() != null ||
               col.GetComponentInParent<UnlockObstacle>() != null ||
               col.GetComponentInParent<FoodItem>() != null ||
               col.GetComponentInParent<BotellaAguaItem>() != null ||
               col.GetComponentInParent<WaterSource>() != null ||
               col.GetComponentInParent<NotaInteraccion>() != null ||
               col.GetComponentInParent<GeneradorInteraccion>() != null ||
               col.GetComponentInParent<PanelElectricoInteraccion>() != null ||
               col.GetComponentInParent<BidonInteraccion>() != null ||
               col.GetComponentInParent<CamionetaInteraccion>() != null ||
               col.GetComponentInParent<DormirInteraccion>() != null ||
               col.GetComponentInParent<Animal>() != null;
    }

    // Texto que se muestra para el objetivo ("" si no hay que mostrar nada).
    // conE = true si se usa con la tecla E (false para talar/picar/romper, que van con click)
    static string TextoDelObjetivo(Collider col, out bool conE)
    {
        conE = true;

        if (col.GetComponentInParent<Recolectable>() != null) return "RECOLECTAR";

        conE = false;
        if (col.GetComponentInParent<Tree>() != null) return "TALAR";
        if (col.GetComponentInParent<RockNode>() != null) return "PICAR";
        if (col.GetComponentInParent<UnlockObstacle>() != null) return "ROMPER";

        conE = true;
        if (col.GetComponentInParent<FoodItem>() != null) return "TOMAR";
        if (col.GetComponentInParent<BotellaAguaItem>() != null) return "TOMAR";
        if (col.GetComponentInParent<WaterSource>() != null) return "BEBER";
        if (col.GetComponentInParent<NotaInteraccion>() != null) return "LEER";
        if (col.GetComponentInParent<GeneradorInteraccion>() != null) return "REVISAR";
        if (col.GetComponentInParent<PanelElectricoInteraccion>() != null) return "REVISAR";
        if (col.GetComponentInParent<BidonInteraccion>() != null) return "TOMAR";

        CamionetaInteraccion camioneta = col.GetComponentInParent<CamionetaInteraccion>();
        if (camioneta != null)
            return camioneta.GetTexto() != "" ? "REVISAR" : "";

        //MIMIR
        if (col.GetComponentInParent<DormirInteraccion>() != null) return "DORMIR";

        conE = false;
        return "";
    }

    void Detectar()  //coloco los objetos interactuables, medio logico el comentario pero me sirve p futuro.
    {
        string texto = "";
        bool conE = false;
        Outline outline = null;

        if (RaycastObjetivo(out hit))
        {
            texto = TextoDelObjetivo(hit.collider, out conE);

            Outline o = hit.collider.GetComponentInParent<Outline>();

            // El outline va siempre junto con el texto. Excepcion: objetos que se usan
            // por trigger (puerta, radio, mesa...) muestran su propio cartel, asi que se
            // resaltan aunque el texto del centro no aparezca.
            if (o != null && (texto != "" || !EsObjetivoDeJugador(hit.collider)))
                outline = o;
        }

        MostrarObjetivo(texto, conE && texto != "", outline);
    }

    void MostrarObjetivo(string texto, bool conE, Outline outline)
    {
        MirandoInteractuable = conE;
        OutlineObjetivo = outline;

        if (interactuarTexto == null)
            return;

        bool mostrar = texto != "";
        if (interactuarTexto.gameObject.activeSelf != mostrar)
            interactuarTexto.gameObject.SetActive(mostrar);

        if (mostrar)
            interactuarTexto.text = texto;
    }

    void Interactuar() //coloco los objetos interactuables, medio logico el comentario pero me sirve p futuro.
    {
        Debug.Log("APRETE E");
        // Mismo rayo que Detectar: lo que tiene texto y outline es lo que se usa
        if (RaycastObjetivo(out hit))
        {
            Recolectable r = hit.collider.GetComponentInParent<Recolectable>();
            if (r != null)
            {
                r.Recolectar(crafting);
                return;
            }

            FoodItem comida = hit.collider.GetComponentInParent<FoodItem>();
            if (comida != null)
            {
                comida.Recolectar(crafting);
                return;
            }

            BotellaAguaItem botella = hit.collider.GetComponentInParent<BotellaAguaItem>();
            if (botella != null)
            {
                botella.Recolectar(crafting);
                return;
            }

            WaterSource agua = hit.collider.GetComponentInParent<WaterSource>();
            if (agua != null)
            {
                agua.Beber(GetComponent<PlayerStats>());
                return;
            }

            NotaInteraccion nota = hit.collider.GetComponentInParent<NotaInteraccion>();
            if (nota != null)
            {
                nota.Leer();
                return;
            }

            GeneradorInteraccion generador = hit.collider.GetComponentInParent<GeneradorInteraccion>();

            if (generador != null)
            {
                generador.Revisar(crafting);
                return;
            }

            PanelElectricoInteraccion panel = hit.collider.GetComponentInParent<PanelElectricoInteraccion>();
            if (panel != null)
            {
                panel.Revisar(crafting);
                return;
            }

            BidonInteraccion bidon = hit.collider.GetComponentInParent<BidonInteraccion>();
            if (bidon != null)
            {
                bidon.Tomar(crafting);
                return;
            }

            CamionetaInteraccion camioneta = hit.collider.GetComponentInParent<CamionetaInteraccion>();
            if (camioneta != null)
            {
                camioneta.Revisar(crafting);
                return;
            }
            //MIMIR
            DormirInteraccion cama = hit.collider.GetComponentInParent<DormirInteraccion>();
            if (cama != null)
            {
                cama.Dormir();
                return;
            }


        }
    }

    void UsarHerramienta()
    {

        if (hotbar != null && hotbar.SlotTieneItem(MochilaUI.ItemID.Venda))
        {
            UsarVenda();
            return;
        }

        if (hotbar != null && hotbar.SlotTieneItem(MochilaUI.ItemID.LataComida))
        {
            UsarLataComida();
            return;
        }

        if (hotbar != null && hotbar.SlotTieneItem(MochilaUI.ItemID.BotellaAgua))
        {
            UsarBotellaAgua();
            return;
        }



        // Mismo rayo que Detectar: lo que tiene texto y outline es lo que se usa
        if (RaycastObjetivo(out hit))
        {
            

            RockNode roca = hit.collider.GetComponentInParent<RockNode>();
            if (roca != null)
            {
                if (hotbar != null && hotbar.SlotTieneItem(MochilaUI.ItemID.Pico))
                    roca.Golpear(crafting, hit);
                else
                    crafting.MostrarMensaje("Necesito tener el pico en la mano");

                return;
            }

            Tree arbol = hit.collider.GetComponentInParent<Tree>();
            if (arbol != null)
            {
                if (hotbar != null && hotbar.SlotTieneItem(MochilaUI.ItemID.Hacha))
                    arbol.Golpear(crafting, hit);
                else
                    crafting.MostrarMensaje("Necesito tener el hacha en la mano");

                return;
            }

            Animal animal = hit.collider.GetComponentInParent<Animal>();
            if (animal != null)
            {
                if (crafting.EstaCrafteado(CraftingSystem.Crafteos.Lanza))
                    animal.RecibirGolpe(GetComponent<PlayerInventory>());

                return;
            }

            UnlockObstacle obstaculo = hit.collider.GetComponentInParent<UnlockObstacle>();

            if (obstaculo != null)
            {
                if (hotbar != null && hotbar.SlotTieneItem(MochilaUI.ItemID.Hacha))
                    obstaculo.IntentarDesbloquear(crafting, hit);
                else
                    crafting.MostrarMensaje("Necesito tener el hacha en la mano");

                return;
            }
        }
    }
    void UsarVenda()
    {
        PlayerStats stats = GetComponent<PlayerStats>();
        PlayerInventory inventario = GetComponent<PlayerInventory>();

        if (stats == null || inventario == null)
            return;

        if (!inventario.HasResource(PlayerInventory.TipoRecurso.Venda, 1))
        {
            crafting.MostrarMensaje("No tengo vendas.");
            return;
        }

        if (stats.health >= stats.maxHealth)
        {
            crafting.MostrarMensaje("Ya estoy bien.");
            return;
        }

        stats.health = stats.maxHealth;

        inventario.RemoveResource(PlayerInventory.TipoRecurso.Venda, 1);

        if (audioSource != null && sonidoVenda != null)
            audioSource.PlayOneShot(sonidoVenda);

        MochilaUI mochila = FindObjectOfType<MochilaUI>();
        if (mochila != null)
            mochila.ActualizarUI();

        crafting.MostrarMensaje("Usaste una venda.");
    }

    void UsarLataComida()
    {
        PlayerStats stats = GetComponent<PlayerStats>();
        PlayerInventory inventario = GetComponent<PlayerInventory>();

        if (stats == null || inventario == null)
            return;

        if (!inventario.HasResource(PlayerInventory.TipoRecurso.LataComida, 1))
        {
            crafting.MostrarMensaje("No tengo comida.");
            return;
        }

        if (stats.food.current >= 100f)
        {
            crafting.MostrarMensaje("No tengo hambre.");
            return;
        }

        stats.food.Add(30f);

        inventario.RemoveResource(PlayerInventory.TipoRecurso.LataComida, 1);

        if (lataVaciaPrefab != null && puntoSoltar != null)
        {
            Instantiate(
                lataVaciaPrefab,
                puntoSoltar.position,
                puntoSoltar.rotation
            );
        }

        if (audioSource != null && sonidoComerLata != null)
            audioSource.PlayOneShot(sonidoComerLata);

        MochilaUI mochila = FindObjectOfType<MochilaUI>();
        if (mochila != null)
            mochila.ActualizarUI();

        crafting.MostrarMensaje("Comiste una lata de comida.");
    }

    void UsarBotellaAgua()
    {
        PlayerStats stats = GetComponent<PlayerStats>();
        PlayerInventory inventario = GetComponent<PlayerInventory>();

        if (stats == null || inventario == null)
            return;

        if (!inventario.HasResource(PlayerInventory.TipoRecurso.BotellaAgua, 1))
        {
            crafting.MostrarMensaje("No tengo agua.");
            return;
        }

        if (stats.water.current >= 100f)
        {
            crafting.MostrarMensaje("No tengo sed.");
            return;
        }

        stats.water.Add(30f);

        inventario.RemoveResource(PlayerInventory.TipoRecurso.BotellaAgua, 1);

        if (botellaVaciaPrefab != null && puntoSoltar != null)
        {
            Instantiate(
                botellaVaciaPrefab,
                puntoSoltar.position,
                puntoSoltar.rotation
            );
        }

        if (audioSource != null && sonidoTomarAgua != null)
            audioSource.PlayOneShot(sonidoTomarAgua);

        MochilaUI mochila = FindObjectOfType<MochilaUI>();
        if (mochila != null)
            mochila.ActualizarUI();

        crafting.MostrarMensaje("Tomaste agua.");
    }
}