using UnityEngine;

public class RockNode : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip sonidoGolpe;

    [Header("Particulas")]
    public ParticleSystem particulasPiedra;
    public ParticleSystem particulasPolvo;

    [Header("Recursos")]
    public int golpesNecesarios = 3;
    private int golpesActuales = 0;

    public int piedrasQueDa = 3;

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

        if (!crafting.EstaCrafteado(CraftingSystem.Crafteos.Pico))
        {
            crafting.MostrarMensaje("Falta pico");
            return;
        }

        // sonido
        // Sonido con variacion, sin modificar el AudioSource del jugador
        SonidoUtil.ReproducirVariado(
            audioSource,
            sonidoGolpe,
            Random.Range(0.7f, 1.3f),
            Random.Range(0.5f, 0.7f)
        );

        // particulkas de piedra
        if (particulasPiedra != null)
        {
            ParticleSystem p = Instantiate(
                particulasPiedra,
                hit.point,
                Quaternion.LookRotation(hit.normal)
            );

            Destroy(p.gameObject, 2f);
        }

        // particulas de polvo
        if (particulasPolvo != null)
        {
            ParticleSystem p2 = Instantiate(
                particulasPolvo,
                hit.point,
                Quaternion.identity
            );

            Destroy(p2.gameObject, 2f);
        }

        golpesActuales++;

        if (golpesActuales >= golpesNecesarios)
        {
            // Si no entra ninguna piedra, la roca no se rompe: queda a un golpe
            // para cuando el jugador haga lugar (antes se destruia y se perdia todo)
            if (crafting.inventory.EspacioDisponible(PlayerInventory.TipoRecurso.Piedra) == 0)
            {
                golpesActuales = golpesNecesarios - 1;
                crafting.MostrarMensaje("No puedo cargar más piedras.");
                return;
            }

            int piedras = crafting.inventory.AgregarRecurso(
                PlayerInventory.TipoRecurso.Piedra,
                piedrasQueDa
            );

            string mensaje = "Recolectaste " + piedras + " piedras";

            if (piedras < piedrasQueDa)
                mensaje += " (no me entraron todas)";

            crafting.MostrarMensaje(mensaje);

            // Para que la cantidad se vea enseguida en la hotbar/mochila
            MochilaUI mochila = FindObjectOfType<MochilaUI>();
            if (mochila != null)
                mochila.ActualizarUI();

            Destroy(gameObject);
        }
    }

    public string GetTexto(CraftingSystem crafting)
    {
        if (!crafting.EstaCrafteado(CraftingSystem.Crafteos.Pico))
            return "Necesitás pico";

        return "E: picar (" + golpesActuales + "/" + golpesNecesarios + ")";
    }
}