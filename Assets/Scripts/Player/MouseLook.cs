using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float sensibilidad = 100f;
    public Transform playerBody;

    float xRotation = 0f;

    const float FACTOR_SENSIBILIDAD = 1f / 60f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // En pausa o en la pantalla final la camara no gira
        // (antes lo frenaba Time.deltaTime = 0, ahora hay que cortarlo a mano)
        if (MenuPausa.InputBloqueado)
            return;

        // El movimiento del mouse YA es "cuanto se movio este frame": no se multiplica por
        // Time.deltaTime. Antes, con deltaTime, la camara giraba mas lento cuantos mas FPS
        // tenia el juego (ej: monitor de 144 Hz). El factor fijo equivale a 60 FPS, asi la
        // sensibilidad 100 que ya estaba ajustada se siente igual que antes, pero ahora
        // es la misma a cualquier cantidad de FPS.
        float mouseX = Input.GetAxis("Mouse X") * sensibilidad * FACTOR_SENSIBILIDAD;
        float mouseY = Input.GetAxis("Mouse Y") * sensibilidad * FACTOR_SENSIBILIDAD;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        playerBody.Rotate(Vector3.up * mouseX);
    }
}