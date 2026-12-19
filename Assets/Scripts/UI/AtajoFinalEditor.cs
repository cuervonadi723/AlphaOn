#if UNITY_EDITOR
using UnityEngine;

// SOLO EN EL EDITOR (no existe en la build): la tecla U salta directo al final del juego,
// para probar la pantalla final sin jugar todo. Se crea solo al dar Play.
public class AtajoFinalEditor : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        GameObject go = new GameObject("[Editor] Atajo U al final");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<AtajoFinalEditor>();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.U))
            return;

        DormirInteraccion dormir = FindObjectOfType<DormirInteraccion>(true);

        if (dormir == null)
        {
            Debug.Log("[U] No hay final en esta escena (abrí SampleScene).");
            return;
        }

        dormir.SaltarAlFinal(this);
    }
}
#endif
