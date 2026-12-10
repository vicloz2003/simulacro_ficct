using UnityEngine;
using UnityEngine.AI;

// La figura de una persona armada con primitivas: torso, cabeza, pelo, brazos y piernas.
// Balancea brazos y piernas según la velocidad del NavMeshAgent y tiene poses para heridos y desorientados.
[ExecuteAlways]   // también pinta los colores en el editor
public class FiguraPersona : MonoBehaviour
{
    public enum Pose { Normal, Herida, Desorientada }

    [Header("Partes")]
    [SerializeField] Transform cuerpo;          // todo lo visible; se mueve para el rebote y las poses
    [SerializeField] Transform brazoIzquierdo, brazoDerecho, piernaIzquierda, piernaDerecha;
    [SerializeField] Renderer[] ropa, pantalon, piel, pelo;

    [Header("Colores")]
    [SerializeField] Color colorRopa = Color.blue;
    [SerializeField] Color colorPantalon = Color.black;
    [SerializeField] Color colorPiel = new Color(0.8f, 0.6f, 0.45f);
    [SerializeField] Color colorPelo = new Color(0.1f, 0.07f, 0.05f);

    [Header("Paso")]
    [SerializeField] float pasosPorMetro = 1.4f;
    [SerializeField] float anguloMaximo = 35f;

    NavMeshAgent agente;
    Pose pose;
    float fase;
    Vector3 posicionCuerpo;

    static readonly int idColor = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (cuerpo != null) posicionCuerpo = cuerpo.localPosition;
    }

    void OnEnable()
    {
        if (ropa == null)
        {
            return;   // recién agregado en el editor, todavía sin partes
        }
        // Un solo material para todos; el color de cada persona va en un MaterialPropertyBlock.
        var bloque = new MaterialPropertyBlock();
        Pintar(ropa, colorRopa, bloque);
        Pintar(pantalon, colorPantalon, bloque);
        Pintar(piel, colorPiel, bloque);
        Pintar(pelo, colorPelo, bloque);
    }

    static void Pintar(Renderer[] partes, Color color, MaterialPropertyBlock bloque)
    {
        bloque.SetColor(idColor, color);
        foreach (Renderer r in partes)
        {
            r.SetPropertyBlock(bloque);
        }
    }

    public void CambiarPose(Pose nueva)
    {
        pose = nueva;
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
            return;
        }
        if (pose == Pose.Herida)
        {
            // Sentada en el suelo con las piernas estiradas hacia adelante.
            cuerpo.localPosition = posicionCuerpo + Vector3.down * 0.75f;
            Girar(piernaIzquierda, -85f);
            Girar(piernaDerecha, -85f);
            Girar(brazoIzquierdo, -20f);
            Girar(brazoDerecho, -20f);
            return;
        }

        float rapidez = agente != null ? agente.velocity.magnitude : 0f;
        fase += rapidez * pasosPorMetro * Time.deltaTime * Mathf.PI;
        float factor = Mathf.Clamp01(rapidez / 2f);
        float angulo = Mathf.Sin(fase) * anguloMaximo * factor;

        Girar(piernaIzquierda, angulo);
        Girar(piernaDerecha, -angulo);
        Girar(brazoIzquierdo, -angulo * 0.8f);
        Girar(brazoDerecho, angulo * 0.8f);

        float rebote = Mathf.Abs(Mathf.Sin(fase)) * 0.06f * factor;
        cuerpo.localPosition = posicionCuerpo + Vector3.up * rebote;

        // Desorientada: se queda en su lugar girando la cabeza (todo el cuerpo) a un lado y al otro.
        float giro = pose == Pose.Desorientada ? Mathf.Sin(Time.time * 1.3f) * 50f : 0f;
        cuerpo.localRotation = Quaternion.Euler(0f, giro, 0f);
    }

    static void Girar(Transform parte, float grados)
    {
        parte.localRotation = Quaternion.Euler(grados, 0f, 0f);
    }
}
