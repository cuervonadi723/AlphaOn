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
    [Tooltip("Imagen tipo Filled para mostrar la stamina. Si queda vacia y 'Crear Barra Automatica' esta tildado, se crea sola copiando la barra de vida.")]
    public Image barraStamina;
    public bool crearBarraStaminaAutomatica = true;
    public Color colorStamina = new Color(0.95f, 0.85f, 0.2f, 1f);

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

    void Start()
    {
        if (barraStamina == null && crearBarraStaminaAutomatica)
            CrearBarraStamina();
    }

    // Copia el grupo de la barra de vida (fondo + relleno + icono) y lo pone justo debajo,
    // asi la barra de stamina queda con el mismo estilo que las otras.
    void CrearBarraStamina()
    {
        if (barraVida == null)
            return;

        RectTransform grupoVida = barraVida.transform.parent as RectTransform;
        if (grupoVida == null)
            return;

        GameObject grupo = Instantiate(grupoVida.gameObject, grupoVida.parent);
        grupo.name = "StaminaGroup (auto)";

        // Las barras estan apiladas una debajo de la otra, separadas por su propio alto
        RectTransform rect = (RectTransform)grupo.transform;
        rect.anchoredPosition = grupoVida.anchoredPosition - new Vector2(0f, grupoVida.rect.height);

        Transform relleno = grupo.transform.Find(barraVida.name);
        if (relleno == null)
        {
            Destroy(grupo);
            return;
        }

        barraStamina = relleno.GetComponent<Image>();
        barraStamina.color = colorStamina;
        barraStamina.fillAmount = stamina / maxStamina;

        // El icono (corazon) no corresponde a la stamina: lo escondo.
        // El fondo y el relleno usan el mismo sprite que la barra de vida; el icono no.
        foreach (Transform hijo in grupo.transform)
        {
            Image img = hijo.GetComponent<Image>();

            if (img != null && img.sprite != barraVida.sprite)
                hijo.gameObject.SetActive(false);
        }
    }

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