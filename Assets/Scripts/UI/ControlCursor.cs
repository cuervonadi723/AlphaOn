using UnityEngine;

// UNICO lugar que decide si el cursor se ve o no durante el juego.
// Antes cada panel (mochila, libro, pausa, final) bloqueaba/desbloqueaba el cursor por su cuenta,
// y en el editor de Unity la tecla Escape libera el cursor DESPUES de que el panel lo bloqueaba,
// asi que al cerrar con Escape quedaba visible.
//
// Ahora MenuPausa llama a Actualizar() en cada LateUpdate:
// cuando cambia lo que se necesita (o al volver a la ventana), se aplica durante
// unos frames seguidos para ganarle al reset del editor.
// No se fuerza en todos los frames para que en el editor puedas sacar el mouse del juego
// (abriendo la pausa) y tocar el Inspector.
public static class ControlCursor
{
    const int FRAMES_A_FORZAR = 3;

    static bool estadoAnterior;
    static bool primeraVez = true;
    static int framesPendientes = 0;

    // Mochila, libro, pausa o pantalla final: el jugador necesita el mouse.
    // La nota y el mapa NO: se cierran con teclado y la camara sigue igual.
    public static bool NecesitaCursor()
    {
        return MenuPausa.JuegoPausado ||
               MenuPausa.JuegoTerminado ||
               MochilaUI.MochilaAbiertaGlobal ||
               LibroCrafteoUI.LibroAbiertoGlobal;
    }

    public static void Actualizar()
    {
        bool necesita = NecesitaCursor();

        if (primeraVez || necesita != estadoAnterior)
        {
            primeraVez = false;
            estadoAnterior = necesita;
            framesPendientes = FRAMES_A_FORZAR;
        }

        if (framesPendientes <= 0)
            return;

        framesPendientes--;
        Aplicar(necesita);
    }

    // Para cuando la ventana del juego recupera el foco (alt-tab, click en el Game view)
    public static void ForzarDeNuevo()
    {
        framesPendientes = FRAMES_A_FORZAR;
    }

    // Al cargar la escena de nuevo, empezar de cero
    public static void Reiniciar()
    {
        primeraVez = true;
        framesPendientes = 0;
    }

    static void Aplicar(bool visible)
    {
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = visible;
    }
}
