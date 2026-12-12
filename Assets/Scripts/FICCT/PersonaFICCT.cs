using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Una persona del edificio. Antes de la alarma hace su rutina (camina entre aulas y pasillo);
// al sonar la alarma evacúa por el NavMesh hasta el punto de encuentro.
// Las heridas y la desorientada no se mueven solas: el jugador las guía con E y lo siguen.
// Amplía la idea de EvacuadoSimple del docente (pedir la ruta de nuevo cada medio segundo).
[RequireComponent(typeof(NavMeshAgent))]
public class PersonaFICCT : Interactuable
{
    public enum Tipo { Normal, Desorientada, Herida }
    public enum Estado { Rutina, Quieta, Evacuando, Siguiendo, ASalvo }

    [Header("Tipo")]
    [SerializeField] Tipo tipo;

    [Header("Rutina")]
    [SerializeField] Transform[] puntosRutina;
    [SerializeField] float velocidadRutina = 1.2f;
    [SerializeField] Vector2 esperaEnPunto = new Vector2(2f, 6f);

    [Header("Evacuación")]
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform puntoIntermedio;          // opcional: otra ruta (por ejemplo la escalera de emergencia)
    [SerializeField] float velocidadEvacuar = 3f;
    [SerializeField] float segundosReaccion = 1f;
    [SerializeField] float radioLlegada = 4f;            // ya está dentro del punto de encuentro
    [SerializeField] float segundosEntreRutas = 0.5f;

    [Header("Cartel")]
    [SerializeField] GameObject cartelAyuda;            // "¡AYUDA!" sobre la cabeza mientras espera al jugador
    [SerializeField] Transform flechaAyuda;             // flecha amarilla sobre la cabeza, sube y baja
    Vector3 alturaFlecha;

    [Header("Referencias")]
    [SerializeField] GestorSimulacion gestor;
    [SerializeField] GestorPersonas personas;

    public Estado EstadoActual { get; private set; }
    public Tipo TipoPersona => tipo;

    NavMeshAgent agente;
    FiguraPersona figura;
    Transform jugador;
    float espera;
    float proximaRuta;
    bool pasoIntermedio;
    Vector3 lugarEnElPunto;   // cada uno se para en un lugar distinto del punto de encuentro

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        figura = GetComponent<FiguraPersona>();
        jugador = FindAnyObjectByType<ControladorPrimeraPersona>().transform;
        Vector2 azar = Random.insideUnitCircle * (radioLlegada - 1f);
        lugarEnElPunto = new Vector3(azar.x, 0f, azar.y);
    }

    void Start()
    {
        if (tipo == Tipo.Herida)
        {
            CambiarEstado(Estado.Quieta);
            figura.CambiarPose(FiguraPersona.Pose.Herida);
            return;
        }
        agente.speed = velocidadRutina;
        CambiarEstado(Estado.Rutina);
        espera = Random.Range(0f, esperaEnPunto.y);
    }

    // Textos del jugador al mirarla
    public override string TextoIndicacion => tipo == Tipo.Herida ? "E: Ayudar a salir" : "E: Guiar a la salida";
    public override bool PuedeInteractuar => tipo != Tipo.Normal && EstadoActual == Estado.Quieta && gestor.Estado == EstadoSimulacion.Emergencia;
    public override string MotivoBloqueo
    {
        get
        {
            if (EstadoActual == Estado.Siguiendo) return "Te está siguiendo";
            if (tipo == Tipo.Herida && EstadoActual == Estado.Quieta) return "Persona herida";
            return "";
        }
    }

    // La llama GestorPersonas cuando suena la alarma.
    public void Evacuar()
    {
        if (EstadoActual != Estado.Rutina)
        {
            return;
        }
        if (tipo == Tipo.Desorientada)
        {
            // Se paraliza: no sabe a dónde ir hasta que el jugador la guía.
            agente.ResetPath();
            CambiarEstado(Estado.Quieta);
            figura.CambiarPose(FiguraPersona.Pose.Desorientada);
            return;
        }
        StartCoroutine(ReaccionarYSalir());
    }

    IEnumerator ReaccionarYSalir()
    {
        // No todos reaccionan igual de rápido.
        yield return new WaitForSeconds(segundosReaccion);
        agente.speed = velocidadEvacuar;
        pasoIntermedio = puntoIntermedio == null;
        proximaRuta = 0f;
        CambiarEstado(Estado.Evacuando);
    }

    public override void Interactuar()
    {
        figura.CambiarPose(FiguraPersona.Pose.Normal);
        agente.speed = tipo == Tipo.Herida ? 3.4f : 4.2f;
        agente.stoppingDistance = 1.8f;
        proximaRuta = 0f;
        CambiarEstado(Estado.Siguiendo);
        personas.Rescatar(this);   // el contador del objetivo sube apenas empieza a seguir al jugador
    }

    void LateUpdate()
    {
        if (cartelAyuda == null)
        {
            return;
        }
        // la herida pide ayuda desde el inicio; la desorientada, cuando se paraliza con la alarma
        bool mostrar = tipo != Tipo.Normal && EstadoActual == Estado.Quieta;
        if (cartelAyuda.activeSelf != mostrar) cartelAyuda.SetActive(mostrar);
        if (flechaAyuda != null)
        {
            if (alturaFlecha == Vector3.zero) alturaFlecha = flechaAyuda.localPosition;
            if (flechaAyuda.gameObject.activeSelf != mostrar) flechaAyuda.gameObject.SetActive(mostrar);
            if (mostrar)
            {
                flechaAyuda.localPosition = alturaFlecha + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.12f);
                flechaAyuda.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            }
        }
        if (mostrar && Camera.main != null)
        {
            cartelAyuda.transform.rotation = Quaternion.LookRotation(cartelAyuda.transform.position - Camera.main.transform.position);
        }
    }

    void Update()
    {
        Apartarse();
        if (EstadoActual == Estado.Rutina)
        {
            Rutina();
        }
        else if (EstadoActual == Estado.Evacuando)
        {
            Vector3 destino = pasoIntermedio ? puntoEncuentro.position + lugarEnElPunto : puntoIntermedio.position;
            PedirRuta(destino);
            // si el punto intermedio quedó cortado (por ejemplo, la salida de emergencia derrumbada), ir directo al punto de encuentro
            bool cortado = !agente.pathPending && agente.hasPath && agente.pathStatus != UnityEngine.AI.NavMeshPathStatus.PathComplete;
            if (!pasoIntermedio && (cortado || Vector3.Distance(transform.position, puntoIntermedio.position) < 1.5f))
            {
                pasoIntermedio = true;
                proximaRuta = 0f;
            }
            RevisarLlegada();
        }
        else if (EstadoActual == Estado.Siguiendo)
        {
            // Si el jugador ya está en el punto de encuentro, la persona entra hasta su lugar.
            Vector3 destino = EnPuntoEncuentro(jugador.position) ? puntoEncuentro.position + lugarEnElPunto : jugador.position;
            PedirRuta(destino);
            RevisarLlegada();
        }
    }

    void Rutina()
    {
        if (puntosRutina == null || puntosRutina.Length == 0 || agente.pathPending)
        {
            return;
        }
        if (agente.hasPath && agente.remainingDistance > agente.stoppingDistance + 0.2f)
        {
            return;
        }
        espera -= Time.deltaTime;
        if (espera <= 0f)
        {
            agente.SetDestination(puntosRutina[Random.Range(0, puntosRutina.Length)].position);
            espera = Random.Range(esperaEnPunto.x, esperaEnPunto.y);
        }
    }

    void PedirRuta(Vector3 destino)
    {
        // Pedir la ruta de nuevo cada medio segundo: si un derrumbe corta el paso (NavMeshObstacle con carve),
        // el agente encuentra otro camino.
        if (Time.time < proximaRuta)
        {
            return;
        }
        agente.SetDestination(destino);
        proximaRuta = Time.time + (EstadoActual == Estado.Siguiendo ? 0.25f : segundosEntreRutas);
    }

    bool EnPuntoEncuentro(Vector3 p)
    {
        Vector3 d = p - puntoEncuentro.position;
        d.y = 0f;
        return d.magnitude < radioLlegada && p.y < 1.5f;
    }

    void RevisarLlegada()
    {
        if (!EnPuntoEncuentro(transform.position))
        {
            return;
        }
        // Ya en el punto de encuentro: camina hasta su lugar y se queda ahí.
        agente.stoppingDistance = 0.3f;
        agente.SetDestination(puntoEncuentro.position + lugarEnElPunto);
        CambiarEstado(Estado.ASalvo);
        personas.Registrar(this);
    }

    // Si el jugador se le pega, la persona se hace a un lado (el NavMeshAgent no esquiva al jugador por sí solo).
    void Apartarse()
    {
        if (!agente.enabled || !agente.isOnNavMesh || EstadoActual == Estado.Quieta)   // las heridas sentadas no se deslizan
        {
            return;
        }
        Vector3 lejos = transform.position - jugador.position;
        lejos.y = 0f;
        if (Mathf.Abs(transform.position.y - jugador.position.y) > 1.5f || lejos.sqrMagnitude > 0.9f * 0.9f)
        {
            return;
        }
        if (lejos.sqrMagnitude < 0.0001f)
        {
            lejos = transform.right;
        }
        agente.Move(lejos.normalized * 2.5f * Time.deltaTime);
    }

    // El jugador entró a la zona segura: si esta persona lo venía siguiendo, llega con él.
    public void LlegarConElJugador()
    {
        if (EstadoActual != Estado.Siguiendo)
        {
            return;
        }
        agente.stoppingDistance = 0.3f;
        agente.SetDestination(puntoEncuentro.position + lugarEnElPunto);
        CambiarEstado(Estado.ASalvo);
        personas.Registrar(this);
    }

    void CambiarEstado(Estado nuevo)
    {
        EstadoActual = nuevo;
    }
}
