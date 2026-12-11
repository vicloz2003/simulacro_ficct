using UnityEngine;

// Lleva la cuenta de las personas del edificio: cuántas llegaron al punto de encuentro
// y cuántos heridos rescató el jugador. Al sonar la alarma manda evacuar a todas.
public class GestorPersonas : MonoBehaviour
{
    [SerializeField] GestorObjetivos objetivos;
    [SerializeField] int objetivoHeridos = 1;   // número del objetivo "Rescata a los heridos" en GestorObjetivos
    [SerializeField] string pistaHeridos = "";  // dónde están (se muestra junto al contador)

    PersonaFICCT[] todas;
    int totalHeridos;
    int evacuados;
    int heridosSalvados;
    bool desorientadaGuiada;

    public int HeridosSalvados => heridosSalvados;
    public int TotalHeridos => totalHeridos;

    void Start()
    {
        todas = FindObjectsByType<PersonaFICCT>();
        foreach (PersonaFICCT p in todas)
        {
            if (p.TipoPersona == PersonaFICCT.Tipo.Herida) totalHeridos++;
        }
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

    // La llama cada persona al llegar al punto de encuentro.
    public void Registrar(PersonaFICCT persona)
    {
        evacuados++;
        if (persona.TipoPersona == PersonaFICCT.Tipo.Herida)
        {
            heridosSalvados++;
            ActualizarObjetivo();
            if (heridosSalvados == totalHeridos) objetivos.Cumplir(objetivoHeridos);
        }
        else if (persona.TipoPersona == PersonaFICCT.Tipo.Desorientada)
        {
            desorientadaGuiada = true;
        }
    }

    void ActualizarObjetivo()
    {
        objetivos.CambiarTexto(objetivoHeridos, "Rescata a los heridos (" + heridosSalvados + "/" + totalHeridos + ")" + (pistaHeridos != "" ? "\n      " + pistaHeridos : ""));
    }

    public string Resumen()
    {
        return "Personas evacuadas: " + evacuados + " de " + todas.Length
            + "\nHeridos rescatados: " + heridosSalvados + " de " + totalHeridos
            + "\nPersona desorientada: " + (desorientadaGuiada ? "guiada a la salida" : "se quedó adentro");
    }
}
