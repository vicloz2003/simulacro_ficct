using TMPro;
using UnityEngine;

// Va en el jugador. Suma la exposición al humo mientras está dentro de una ZonaRiesgo.
// Si llega al máximo, la evacuación falla.
public class ExposicionJugador : MonoBehaviour
{
    [SerializeField] GestorSimulacion gestor;
    [SerializeField] RegistroPenalizaciones penalizaciones;
    [SerializeField] TMP_Text texto;
    [SerializeField] float maximo = 100f;

    [Header("Agregado: el humo resta vida, menos si va agachado")]
    [SerializeField] SaludJugador salud;                  // si está, el humo resta vida en vez de sumar exposición
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] float factorAgachado = 0.3f;

    bool penalizado;

    ZonaRiesgo zonaActual;
    float exposicion;

    public void Entrar(ZonaRiesgo zona)
    {
        zonaActual = zona;
        if (!penalizado)
        {
            penalizado = true;   // la penalización se cobra una sola vez
            penalizaciones.Agregar("Entraste en una zona con humo", 20);
        }
    }

    public void Salir(ZonaRiesgo zona)
    {
        if (zonaActual == zona)
        {
            zonaActual = null;
        }
    }

    void Update()
    {
        if (zonaActual == null || gestor.Estado != EstadoSimulacion.Emergencia)
        {
            if (salud != null) texto.text = "";
            return;
        }
        if (salud != null)
        {
            bool agachado = controlador != null && controlador.Agachado;
            salud.RecibirDanio(zonaActual.DanioPorSegundo * (agachado ? factorAgachado : 1f) * Time.deltaTime);
            texto.text = agachado ? "Humo: agachado respiras mejor" : "¡Humo! Agáchate (C)";
            return;
        }
        exposicion += zonaActual.DanioPorSegundo * Time.deltaTime;
        texto.text = "Humo: " + Mathf.RoundToInt(Mathf.Min(exposicion, maximo) / maximo * 100f) + " %";
        if (exposicion >= maximo)
        {
            gestor.Fallar("Respiraste demasiado humo.");
        }
    }
}
