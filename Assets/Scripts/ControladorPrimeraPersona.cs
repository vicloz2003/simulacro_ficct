using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;
    [SerializeField] InputActionReference accionAgachar;   // agregado: en el humo se respira mejor agachado

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float gravedad = -20f;

    [Header("Agacharse")]
    [SerializeField] float velocidadAgachado = 1.6f;
    [SerializeField] float alturaAgachado = 1.0f;
    [SerializeField] float alturaOjosAgachado = 0.85f;
    [SerializeField] float velocidadTransicion = 6f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    float alturaDePie, alturaOjosDePie;

    // Lo leen el humo y otros peligros.
    public bool Agachado { get; private set; }

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaDePie = controlador.height;
        alturaOjosDePie = camara.localPosition.y;
    }

    void OnEnable()
    {
        accionMover.action.Enable();
        accionMirar.action.Enable();
        accionCorrer.action.Enable();
        if (accionAgachar != null) accionAgachar.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Mirar();
        Agacharse();
        Mover();
    }

    void Mirar()
    {
        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        Vector2 entrada = accionMover.action.ReadValue<Vector2>();
        float velocidad = Agachado ? velocidadAgachado : accionCorrer.action.IsPressed() ? velocidadCorrer : velocidadCaminar;

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    // Mientras se mantiene C el jugador va agachado. Al soltarla solo se para si no hay techo encima.
    void Agacharse()
    {
        bool quiere = accionAgachar != null && accionAgachar.action.IsPressed();
        if (!quiere && Agachado)
        {
            Vector3 cabeza = transform.position + Vector3.up * (controlador.height - controlador.radius);
            quiere = Physics.SphereCast(cabeza, controlador.radius * 0.9f, Vector3.up, out _, alturaDePie - controlador.height + 0.05f, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
        }
        Agachado = quiere;

        float altura = Agachado ? alturaAgachado : alturaDePie;
        controlador.height = Mathf.MoveTowards(controlador.height, altura, velocidadTransicion * Time.deltaTime);
        controlador.center = new Vector3(0f, controlador.height / 2f, 0f);
        Vector3 ojos = camara.localPosition;
        ojos.y = Mathf.MoveTowards(ojos.y, Agachado ? alturaOjosAgachado : alturaOjosDePie, velocidadTransicion * Time.deltaTime);
        camara.localPosition = ojos;
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}