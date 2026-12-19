using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerStats : MonoBehaviour
{
    [Header("Stamina")]
    public float stamina = 100f;
    public float maxStamina = 100f;
    public float staminaDrain = 20f;
    public float staminaRegen = 15f;
    [Tooltip("Si la stamina llega a 0, no se puede volver a correr hasta recuperar este valor")]
    public float staminaParaVolverACorrer = 25f;
    [Tooltip("Imagen tipo Filled de la barra de stamina (la arma el menu Entre Árboles > Rehacer HUD de stats)")]
    public Image barraStamina;

    // Lo setea PlayerMovement cada frame: true solo si el jugador realmente esta corriendo
    [HideInInspector] public bool isRunning;

    private bool agotado = false;

    [Header("Stats")]
    public Stat food;
    public Stat water;

    [Header("Vida")]
    public float health = 100f;
    public float maxHealth = 100f;
    public Image barraVida;
    public Image pantallaDanio;

    [Header("Regeneracion")]
    public float healthRegen = 5f;

    private bool muerto = false;
    public string escenaMenu = "MainMenu";

    void Update()
    {
        HandleStamina();
        HandleHealth();
        UpdateUI();
    }

    void HandleHealth()
    {
        if (food != null && food.current <= 0)
            health -= food.healthDrain * Time.deltaTime;

        if (water != null && water.current <= 0)
            health -= water.healthDrain * Time.deltaTime;

        if (food != null && water != null && food.current > 80f && water.current > 80f)
        {
            health += healthRegen * Time.deltaTime;
        }

        health = Mathf.Clamp(health, 0, maxHealth);

        if (health <= 0 && !muerto)
        {
            muerto = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(escenaMenu);
        }
    }

    void UpdateUI()
    {
        if (barraVida != null)
            barraVida.fillAmount = health / maxHealth;

        if (pantallaDanio != null)
        {
            float healthPercent = health / maxHealth;
            float healthDanger = 0f;

            if (healthPercent <= 0.05f)
            {
                healthDanger = 1f - (healthPercent / 0.05f);
            }

            pantallaDanio.color = new Color(0.6f, 0f, 0f, healthDanger * 0.6f);
        }
    }

    // PlayerMovement pregunta esto antes de usar la velocidad de correr
    public bool PuedeCorrer()
    {
        return !agotado && stamina > 0f;
    }

    void HandleStamina()
    {
        // Solo se gasta si el jugador esta corriendo de verdad (Shift + moviendose),
        // no por tener Shift apretado estando quieto.
        if (isRunning)
        {
            stamina -= staminaDrain * Time.deltaTime;

            if (stamina <= 0f)
            {
                stamina = 0f;
                agotado = true;
            }
        }
        else
        {
            stamina += staminaRegen * Time.deltaTime;
        }

        stamina = Mathf.Clamp(stamina, 0, maxStamina);

        // Cuando se agota, hay que esperar a recuperar un poco antes de volver a correr
        // (si no, el jugador alterna correr/caminar en cada frame con stamina casi 0)
        if (agotado && stamina >= staminaParaVolverACorrer)
            agotado = false;

        if (barraStamina != null)
            barraStamina.fillAmount = stamina / maxStamina;
    }
}