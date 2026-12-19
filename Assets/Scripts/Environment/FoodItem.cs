using UnityEngine;

public class FoodItem : MonoBehaviour
{
    public int cantidad = 1;

    public AudioSource audioSource;
    public AudioClip sonidoRecoger;

    private bool recogido = false;

    public void Recolectar(CraftingSystem crafting)
    {
        // El objeto se destruye con medio segundo de demora (para que termine el sonido):
        // mientras tanto no se puede volver a agarrar
        if (recogido || crafting == null || crafting.inventory == null)
            return;

        bool agregado = crafting.inventory.AddResource(PlayerInventory.TipoRecurso.LataComida, cantidad);

        if (agregado)
        {
            if (audioSource != null && sonidoRecoger != null)
                audioSource.PlayOneShot(sonidoRecoger);

            crafting.MostrarMensaje("Agarraste una lata de comida.");

            MochilaUI mochila = FindObjectOfType<MochilaUI>();
            if (mochila != null)
                mochila.ActualizarUI();

            recogido = true;
            OcultarYa();
            Destroy(gameObject, 0.5f);
        }
        else
        {
            crafting.MostrarMensaje("No puedo cargar más latas.");
        }
    }

    // Desaparece y deja de ser apuntable en el acto; el sonido sigue hasta que se destruye
    void OcultarYa()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
    }
}
