// Animacion de golpe de una herramienta (hacha, pico, lanza).
// Ya no lee el mouse: PlayerInput decide cuando se golpea (tiempo entre golpes, stamina)
// y le pide a la herramienta que tiene en la mano que haga la animacion.
public interface IAnimacionGolpe
{
    // Arranca la animacion. velocidad = 1 normal, menos de 1 = mas lento (cansado).
    // Devuelve cuantos segundos faltan para el momento del impacto.
    float Golpear(float velocidad);
}

// Guarda cual es la herramienta que esta en la mano ahora.
// Cada herramienta se registra al activarse (HotbarUI activa el objeto en mano).
public static class HerramientaEnMano
{
    static IAnimacionGolpe actual;

    public static void Registrar(IAnimacionGolpe animacion)
    {
        actual = animacion;
    }

    public static void Quitar(IAnimacionGolpe animacion)
    {
        if (actual == animacion)
            actual = null;
    }

    // Devuelve los segundos hasta el impacto (0 si no hay herramienta con animacion)
    public static float Golpear(float velocidad)
    {
        if (actual == null)
            return 0f;

        return actual.Golpear(velocidad);
    }
}
