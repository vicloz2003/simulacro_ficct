using UnityEngine;

// Al empezar la emergencia se corta la luz: se apagan las luces normales del edificio
// y los focos del techo dejan de brillar. Solo quedan las luces de emergencia.
public class CorteLuces : MonoBehaviour
{
    [SerializeField] Light[] lucesNormales;
    [SerializeField] Renderer[] focos;
    [SerializeField] Material focoApagado;
    [SerializeField] float intensidadAmbiente = 0.25f;

    // La llama el evento "Al Iniciar Emergencia" del gestor.
    public void Cortar()
    {
        foreach (Light luz in lucesNormales)
        {
            luz.enabled = false;
        }
        foreach (Renderer foco in focos)
        {
            foco.sharedMaterial = focoApagado;
        }
        RenderSettings.ambientIntensity = intensidadAmbiente;
        Debug.Log("Corte de luz: quedan solo las luces de emergencia.");
    }
}
