using UnityEngine;

public class Tree : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip sonidoGolpe;

    [Header("Particulas")]
    public ParticleSystem particulasMadera;
    public ParticleSystem particulasHojas;

    [Header("Recursos")]
    public int golpesNecesarios = 8;
    private int golpesActuales = 0;

    public int maderaQueDa = 4;
    public int hojasQueDa = 5;

    private AudioSource audioSource;

    void Start()
    {
        PlayerInput player = FindObjectOfType<PlayerInput>();

        if (player != null)
            audioSource = player.GetComponent<AudioSource>();
    }

    public void Golpear(CraftingSystem crafting, RaycastHit hit)
    {
        if (crafting == null || crafting.inventory == null)
            return;

        if (!crafting.EstaCrafteado(CraftingSystem.Crafteos.Hacha))
        {
            crafting.MostrarMensaje("Falta hacha");
            return;
        }

        // Sonido con variacion, sin modificar el AudioSource del jugador
        SonidoUtil.ReproducirVariado(
            audioSource,
            sonidoGolpe,
            Random.Range(0.7f, 1.3f),
            Random.Range(0.5f, 0.7f)
        );

        if (particulasMadera != null)
        {
            ParticleSystem p = Instantiate(
                particulasMadera,
                hit.point,
                Quaternion.LookRotation(hit.normal)
            );

            Destroy(p.gameObject, 2f);
        }

        if (particulasHojas != null)
        {
            ParticleSystem p2 = Instantiate(
                particulasHojas,
                hit.point,
                Quaternion.identity
            );

            Destroy(p2.gameObject, 2f);
        }

        golpesActuales++;

        if (golpesActuales >= golpesNecesarios)
        {
            PlayerInventory inv = crafting.inventory;

            // Si no entra nada, el arbol no se cae: queda a un golpe de caerse
            // para cuando el jugador haga lugar (antes se destruia y se perdia todo)
            if (inv.EspacioDisponible(PlayerInventory.TipoRecurso.Madera) == 0 &&
                inv.EspacioDisponible(PlayerInventory.TipoRecurso.Hojas) == 0)
            {
                golpesActuales = golpesNecesarios - 1;
                crafting.MostrarMensaje("No puedo cargar más madera ni hojas.");
                return;
            }

            int madera = inv.AgregarRecurso(PlayerInventory.TipoRecurso.Madera, maderaQueDa);
            int hojas = inv.AgregarRecurso(PlayerInventory.TipoRecurso.Hojas, hojasQueDa);

            string mensaje = "Recolectaste " + madera + " de madera y " + hojas + " hojas";

            if (madera < maderaQueDa || hojas < hojasQueDa)
                mensaje += " (no me entró todo)";

            crafting.MostrarMensaje(mensaje);

            MochilaUI mochila = FindObjectOfType<MochilaUI>();
            if (mochila != null)
                mochila.ActualizarUI();

            Destroy(gameObject);
        }
    }

    public string GetTexto(CraftingSystem crafting)
    {
        if (!crafting.EstaCrafteado(CraftingSystem.Crafteos.Hacha))
            return "Necesitás hacha";

        return "E: talar (" + golpesActuales + "/" + golpesNecesarios + ")";
    }
}