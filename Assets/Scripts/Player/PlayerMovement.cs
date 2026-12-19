using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public CharacterController controller;

    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float gravity = -9.8f;
    public float jumpForce = 2f;

    public Transform groundCheck;
    public float groundDistance = 0.7f;
    public LayerMask groundMask;

    Vector3 velocity;
    bool isGrounded;

    PlayerStats stats;

    void Start()
    {
        stats = GetComponent<PlayerStats>();
    }

    void OnDisable()
    {
        // Con la mochila o el libro abiertos este script se desactiva:
        // que no quede marcado como "corriendo" y siga gastando stamina
        if (stats != null)
            stats.isRunning = false;
    }

    void Update()
    {
        // En pausa o en la pantalla final el jugador no responde
        if (MenuPausa.InputBloqueado)
            return;

        CheckGround();
        Move();
        Jump();
        ApplyGravity();
    }

    void CheckGround()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
    }

    void Move()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        bool seMueve = Mathf.Abs(x) > 0.1f || Mathf.Abs(z) > 0.1f;
        bool quiereCorrer = Input.GetKey(KeyCode.LeftShift) && seMueve;

        // Sin PlayerStats corre como antes; con PlayerStats depende de la stamina
        bool corriendo = quiereCorrer && (stats == null || stats.PuedeCorrer());

        if (stats != null)
            stats.isRunning = corriendo;

        float speed = corriendo ? runSpeed : walkSpeed;

        Vector3 move = transform.right * x + transform.forward * z;

        controller.Move(move * speed * Time.deltaTime);
    }

    void Jump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
        }
    }

    void ApplyGravity()
    {
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
}