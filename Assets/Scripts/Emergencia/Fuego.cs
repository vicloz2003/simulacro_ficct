using UnityEngine;
using UnityEngine.AI;
 
// Un foco de fuego. Está apagado hasta que empieza la emergencia.
// Encendido, quema al jugador que entra en su zona.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
 
    [Header("Tamaño (agregado)")]
    [SerializeField] bool grande;                 // los grandes no se apagan con el extintor
    [SerializeField] float resistencia = 1.2f;    // segundos de extintor para apagarlo
    [SerializeField] float escalaInicial = 0.4f;
    [SerializeField] float escalaFinal = 1.2f;
    [SerializeField] float segundosCrecer = 15f;
    [SerializeField] GameObject zonaHumo;         // caja con ZonaRiesgo; aparece con el fuego

    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;
 
    bool encendido;
    NavMeshObstacle obstaculo;    // agregado: corta el paso de las personas solo mientras arde
    SaludJugador jugadorDentro;   // el jugador, mientras esté dentro de la zona del fuego
 
    public bool Encendido => encendido;
    public bool Grande => grande;

    void Awake()
    {
        luz.enabled = false;
        if (zonaHumo != null) zonaHumo.SetActive(false);
        obstaculo = GetComponent<NavMeshObstacle>();
        if (obstaculo != null) obstaculo.enabled = false;
    }
 
    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    public void Encender()
    {
        if (encendido)
        {
            return;
        }
        encendido = true;
        // las partículas siguen la escala del objeto para que el fuego pueda crecer
        var principal = llamas.main; principal.scalingMode = ParticleSystemScalingMode.Hierarchy;
        principal = humo.main; principal.scalingMode = ParticleSystemScalingMode.Hierarchy;
        transform.localScale = Vector3.one * escalaInicial;
        if (zonaHumo != null) zonaHumo.SetActive(true);
        if (obstaculo != null) obstaculo.enabled = true;
        StartCoroutine(Crecer());
        llamas.Play();
        humo.Play();
        luz.enabled = true;
        sonido.Play();
    }
 
    // El fuego crece poco a poco hasta su tamaño final (corrutina).
    System.Collections.IEnumerator Crecer()
    {
        float t = 0f;
        while (encendido && t < 1f)
        {
            t += Time.deltaTime / segundosCrecer;
            transform.localScale = Vector3.one * Mathf.Lerp(escalaInicial, escalaFinal, t);
            yield return null;
        }
    }

    // La llama el extintor mientras le apunta. Devuelve false si el fuego es demasiado grande.
    public bool Apagar(float segundos)
    {
        if (!encendido)
        {
            return true;
        }
        if (grande)
        {
            return false;
        }
        resistencia -= segundos;
        transform.localScale *= 1f - 0.8f * segundos;   // se achica mientras lo apagan
        if (resistencia <= 0f)
        {
            encendido = false;
            llamas.Stop();
            humo.Stop();
            luz.enabled = false;
            sonido.Stop();
            jugadorDentro = null;
            GetComponent<Collider>().enabled = false;
            if (zonaHumo != null) zonaHumo.SetActive(false);
            if (obstaculo != null) obstaculo.enabled = false;   // agregado: ya se puede pasar
            Debug.Log("Fuego apagado: " + name);
        }
        return true;
    }

    void Update()
    {
        if (!encendido)
        {
            return;
        }
 
        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
 
        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }
 
    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }
 
    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
