using TMPro;
using UnityEngine;

// Letrero que cambia de color, de texto y de ritmo. Su material usa el Shader Graph SG_Senal:
// _ColorBase es el color y _Pulso dice cuánto parpadea (0 = luz fija, 1 = parpadeo completo).
public class SenalEstado : MonoBehaviour
{
    [SerializeField] Renderer panel;
    [SerializeField] TMP_Text texto;
    [SerializeField] Color colorCerrada = new Color(0.85f, 0.1f, 0.1f);
    [SerializeField] Color colorLibre = new Color(0.1f, 0.7f, 0.25f);
    [SerializeField] bool empezarComoSalida;          // agregado: letrero de salida (normal / emergencia / bloqueada)
    [SerializeField] string textoSalida = "SALIDA";
    [SerializeField] string textoBloqueada = "SALIDA BLOQUEADA";   // agregado: por ejemplo "ESCALERA BLOQUEADA"

    static readonly int idColor = Shader.PropertyToID("_ColorBase");
    static readonly int idPulso = Shader.PropertyToID("_Pulso");
    MaterialPropertyBlock bloque;

    void Awake()
    {
        bloque = new MaterialPropertyBlock();
        if (empezarComoSalida)
        {
            MostrarNormal();
        }
        else
        {
            MostrarCerrada();
        }
    }

    // Agregado: los tres estados de un letrero de salida.
    public void MostrarNormal()
    {
        Aplicar(colorLibre, 0f, textoSalida);
    }

    public void MostrarEmergencia()
    {
        Aplicar(colorLibre, 1f, textoSalida);
    }

    public void MostrarBloqueada()
    {
        Aplicar(colorCerrada, 1f, textoBloqueada);
    }

    public void MostrarCerrada()
    {
        Aplicar(colorCerrada, 1f, "CERRADA");
    }

    public void MostrarPasoLibre()
    {
        Aplicar(colorLibre, 0f, "PASO LIBRE");
    }

    void Aplicar(Color color, float pulso, string mensaje)
    {
        panel.GetPropertyBlock(bloque);
        bloque.SetColor(idColor, color);
        bloque.SetFloat(idPulso, pulso);
        panel.SetPropertyBlock(bloque);
        texto.text = mensaje;
    }
}
