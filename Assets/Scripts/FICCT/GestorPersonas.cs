using UnityEngine;

// Lleva la cuenta de las personas del edificio: cuántas llegaron al punto de encuentro
// y cuántas salvó el jugador (heridas o atrapadas que lo siguieron hasta la salida).
// Al sonar la alarma manda evacuar a todas.
public class GestorPersonas : MonoBehaviour
{
    [SerializeField] GestorObjetivos objetivos;
    [SerializeField] int objetivoRescate = 1;   // número del objetivo "Rescata a todas las personas" en GestorObjetivos
    int meta;                                   // hay que salvar a todas las heridas y atrapadas (el enunciado pide al menos 3)
    [SerializeField] string pista = "";         // dónde están (se muestra junto al contador)

    PersonaFICCT[] todas;
    int necesitanAyuda;   // heridas + atrapadas
    int evacuados;
    int rescatadas;       // las que el jugador encontró y lo siguen (sube al pulsar E)
    int salvadas;         // las que llegaron siguiendo al jugador

    public int Salvadas => salvadas;
    public int Rescatadas => rescatadas;

    void Start()
    {
        todas = FindObjectsByType<PersonaFICCT>(FindObjectsSortMode.None);
        foreach (PersonaFICCT p in todas)
        {
            if (p.TipoPersona != PersonaFICCT.Tipo.Normal) necesitanAyuda++;
        }
        meta = necesitanAyuda;
        ActualizarObjetivo();
    }

    // La llama el evento "Al Iniciar Emergencia" del gestor de la simulación.
    public void EvacuarTodas()
    {
        foreach (PersonaFICCT p in todas)
        {
            p.Evacuar();
        }
    }

    // La llama el gestor de la simulación cuando el jugador entra a la zona segura:
    // cuenta a quienes lo venían siguiendo, porque la partida termina en ese momento.
    public void LlegaronConElJugador()
    {
        foreach (PersonaFICCT p in todas)
        {
            p.LlegarConElJugador();
        }
    }

    // La llama una persona herida o atrapada cuando el jugador pulsa E y empieza a seguirlo.
    public void Rescatar(PersonaFICCT persona)
    {
        rescatadas++;
        ActualizarObjetivo();
        if (rescatadas == meta)
        {
            objetivos.Cumplir(objetivoRescate);
        }
    }

    // La llama cada persona al llegar al punto de encuentro.
    public void Registrar(PersonaFICCT persona)
    {
        evacuados++;
        if (persona.TipoPersona == PersonaFICCT.Tipo.Normal)
        {
            return;
        }
        // heridas y atrapadas no salen solas: si llegaron, fue siguiendo al jugador
        salvadas++;
    }

    void ActualizarObjetivo()
    {
        objetivos.CambiarTexto(objetivoRescate, "Rescata a las " + meta + " personas heridas o atrapadas (" + Mathf.Min(rescatadas, meta) + "/" + meta + ")"
            + (pista != "" ? "\n      " + pista : ""));
    }

    public string Resumen()
    {
        return "Personas salvadas por ti: " + salvadas + " de " + meta
            + "\nPersonas evacuadas en total: " + evacuados + " de " + todas.Length;
    }
}
