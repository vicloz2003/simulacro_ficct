using System.Collections;
using UnityEngine;

// El incendio avanza: enciende un foco detrás de otro según su retraso (corrutina).
// Cada foco además crece solo (Fuego.Crecer).
public class PropagacionFuego : MonoBehaviour
{
    [SerializeField] Fuego[] focos;
    [SerializeField] float[] segundosDesdeInicio;   // cuándo aparece cada foco, contado desde que empieza el fuego

    public void Comenzar()
    {
        StartCoroutine(Propagar());
    }

    IEnumerator Propagar()
    {
        float transcurrido = 0f;
        for (int i = 0; i < focos.Length; i++)
        {
            float espera = segundosDesdeInicio[i] - transcurrido;
            if (espera > 0f)
            {
                yield return new WaitForSeconds(espera);
                transcurrido = segundosDesdeInicio[i];
            }
            focos[i].Encender();
            Debug.Log("El fuego llegó a " + focos[i].name);
        }
    }
}
