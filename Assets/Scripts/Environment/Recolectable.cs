using UnityEngine;

public class Recolectable : MonoBehaviour
{
    public PlayerInventory.TipoRecurso tipo;
    public int cantidad = 1;

    public void Recolectar(CraftingSystem crafting)
    {
        PlayerInventory inv = crafting.inventory;

        bool agregado = inv.AddResource(tipo, cantidad);

        if (agregado)
        {
            crafting.MostrarMensaje("Recolectaste " + Nombre(tipo, cantidad) + ".");

           //agrego sonido
            PlayerAudio audio = FindObjectOfType<PlayerAudio>();

            if (audio != null)
                audio.ReproducirRecolectar();

            // Para que la cantidad se vea enseguida en la hotbar/mochila
            MochilaUI mochila = FindObjectOfType<MochilaUI>();
            if (mochila != null)
                mochila.ActualizarUI();

            Destroy(gameObject);
        }
        else
        {
            crafting.MostrarMensaje("No puedo cargar más " + Plural(tipo) + ".");
        }
    }

    // "una rama" / "3 ramas"
    public static string Nombre(PlayerInventory.TipoRecurso tipo, int cantidad)
    {
        if (cantidad > 1)
            return cantidad + " " + Plural(tipo);

        switch (tipo)
        {
            case PlayerInventory.TipoRecurso.Piedra: return "una piedra";
            case PlayerInventory.TipoRecurso.Rama: return "una rama";
            case PlayerInventory.TipoRecurso.Madera: return "madera";
            case PlayerInventory.TipoRecurso.Tela: return "un trozo de tela";
            case PlayerInventory.TipoRecurso.Aloe: return "aloe";
            case PlayerInventory.TipoRecurso.Venda: return "una venda";
            case PlayerInventory.TipoRecurso.BidonVacio: return "un bidón vacío";
            case PlayerInventory.TipoRecurso.BidonLleno: return "un bidón con combustible";
            case PlayerInventory.TipoRecurso.Fusibles: return "unos fusibles";
            case PlayerInventory.TipoRecurso.Hojas: return "hojas";
            case PlayerInventory.TipoRecurso.LataComida: return "una lata de comida";
            case PlayerInventory.TipoRecurso.BotellaAgua: return "una botella de agua";
            default: return tipo.ToString().ToLower();
        }
    }

    public static string Plural(PlayerInventory.TipoRecurso tipo)
    {
        switch (tipo)
        {
            case PlayerInventory.TipoRecurso.Piedra: return "piedras";
            case PlayerInventory.TipoRecurso.Rama: return "ramas";
            case PlayerInventory.TipoRecurso.Madera: return "madera";
            case PlayerInventory.TipoRecurso.Tela: return "tela";
            case PlayerInventory.TipoRecurso.Aloe: return "aloe";
            case PlayerInventory.TipoRecurso.Venda: return "vendas";
            case PlayerInventory.TipoRecurso.BidonVacio:
            case PlayerInventory.TipoRecurso.BidonLleno: return "bidones";
            case PlayerInventory.TipoRecurso.Fusibles: return "fusibles";
            case PlayerInventory.TipoRecurso.Hojas: return "hojas";
            case PlayerInventory.TipoRecurso.LataComida: return "latas";
            case PlayerInventory.TipoRecurso.BotellaAgua: return "botellas";
            default: return tipo.ToString().ToLower();
        }
    }
}
