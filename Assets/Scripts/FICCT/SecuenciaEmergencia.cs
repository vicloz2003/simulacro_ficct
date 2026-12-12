using System.Collections;
using TMPro;
using UnityEngine;

// Guion del incendio, con corrutinas:
// 1. Unos segundos después de empezar, se prende el fuego y el humo empieza a llenar el edificio.
// 2. Si el jugador no usa el pulsador a tiempo, la alarma salta sola (y esa misión queda sin cumplir).
// 3. Un rato después de la alarma se derrumba la escalera principal: las personas recalculan la ruta.
public class SecuenciaEmergencia : MonoBehaviour
{
    [SerializeField] GestorSimulacion gestor;
    [SerializeField] PropagacionFuego fuego;
    [SerializeField] HumoAmbiente humo;
    [SerializeField] BloqueoRuta derrumbe;
    [SerializeField] SenalEstado[] senalesRutaPrincipal;   // pasan a "bloqueada" con el derrumbe
    [SerializeField] SenalEstado[] senalesEmergencia;      // laten en verde durante la emergencia
    [SerializeField] TMP_Text aviso;                       // mensajes en el centro de la pantalla

    [Header("Tiempos (segundos)")]
    [SerializeField] float hastaFuego = 8f;
    [SerializeField] float hastaAlarmaAutomatica = 20f;    // contados desde que empieza el fuego
    [SerializeField] float hastaDerrumbe = 15f;           // contados desde la alarma

    IEnumerator Start()
    {
        yield return new WaitUntil(() => gestor.Estado == EstadoSimulacion.Normal);
        yield return new WaitForSeconds(hastaFuego);
        fuego.Comenzar();
        humo.Activar();
        Avisar("¡Fuego en el pasillo! Activa la alarma", 4f);

        float limite = Time.time + hastaAlarmaAutomatica;
        yield return new WaitUntil(() => gestor.Estado != EstadoSimulacion.Normal || Time.time >= limite);
        if (gestor.Estado == EstadoSimulacion.Normal)
        {
            Debug.Log("Nadie activó el pulsador: la alarma salta sola.");
            gestor.ActivarAlarma(false);
            Avisar("La alarma se activó sola: nadie usó el pulsador", 4f);
        }

        yield return new WaitForSeconds(hastaDerrumbe);
        if (gestor.Estado != EstadoSimulacion.Emergencia)
        {
            yield break;
        }
        derrumbe.Bloquear();
        Avisar("¡Se derrumbó la escalera principal entre el piso 1 y la planta baja!\nDesde el piso 1 sal por la escalera de emergencia: puerta roja al fondo del pasillo", 7f);
        foreach (SenalEstado s in senalesRutaPrincipal)
        {
            s.MostrarBloqueada();
        }
    }

    void Avisar(string mensaje, float segundos)
    {
        if (aviso == null)
        {
            return;
        }
        StopCoroutine(nameof(Borrar));
        aviso.text = mensaje;
        StartCoroutine(nameof(Borrar), segundos);
    }

    IEnumerator Borrar(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        aviso.text = "";
    }

    // La llama el evento "Al Iniciar Emergencia": los letreros de salida empiezan a latir.
    public void SenalesEnEmergencia()
    {
        foreach (SenalEstado s in senalesEmergencia)
        {
            s.MostrarEmergencia();
        }
        foreach (SenalEstado s in senalesRutaPrincipal)
        {
            s.MostrarEmergencia();
        }
    }
}
