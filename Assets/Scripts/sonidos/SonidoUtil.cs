using UnityEngine;

public static class SonidoUtil
{
    // Reproduce un clip con un pitch y volumen propios SIN modificar el AudioSource original.
    // Antes Tree/RockNode cambiaban pitch y volumen del AudioSource del jugador y
    // quedaban asi, afectando a todos los sonidos que se reproducian despues por esa fuente.
    // Ahora se crea una fuente temporal (con la misma configuracion 3D que la original)
    // que se destruye sola cuando termina el sonido.
    public static void ReproducirVariado(AudioSource origen, AudioClip clip, float pitch, float volumen)
    {
        if (origen == null || clip == null)
            return;

        GameObject temporal = new GameObject("Sonido (" + clip.name + ")");
        temporal.transform.position = origen.transform.position;

        AudioSource fuente = temporal.AddComponent<AudioSource>();
        fuente.clip = clip;
        fuente.outputAudioMixerGroup = origen.outputAudioMixerGroup;
        fuente.spatialBlend = origen.spatialBlend;
        fuente.rolloffMode = origen.rolloffMode;
        fuente.minDistance = origen.minDistance;
        fuente.maxDistance = origen.maxDistance;
        fuente.dopplerLevel = origen.dopplerLevel;
        fuente.priority = origen.priority;
        fuente.playOnAwake = false;

        fuente.pitch = pitch;
        fuente.volume = volumen;
        fuente.Play();

        // Con pitch mas bajo el sonido dura mas
        float duracion = clip.length / Mathf.Max(0.01f, Mathf.Abs(pitch));
        Object.Destroy(temporal, duracion + 0.1f);
    }
}
