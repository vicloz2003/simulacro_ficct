using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Va en el jugador. Con el extintor en la mano, el clic izquierdo lanza el chorro (partículas)
// y un rayo grueso desde la cámara apaga el fuego chico al que apunta. El fuego grande no se apaga.
public class UsoExtintor : MonoBehaviour
{
    [SerializeField] Camera camara;
    [SerializeField] InputActionReference accionUsar;
    [SerializeField] GameObject modeloEnMano;
    [SerializeField] ParticleSystem chorro;
    [SerializeField] TMP_Text texto;              // carga y avisos
    [SerializeField] float carga = 12f;          // segundos de chorro
    [SerializeField] float alcance = 4.5f;
    [SerializeField] float radio = 0.5f;
    [SerializeField] LayerMask paredes;          // lo que tapa el chorro

    bool equipado;
    float cargaMaxima;
    float avisoHasta;

    void Awake()
    {
        cargaMaxima = carga;
        modeloEnMano.SetActive(false);
        texto.text = "";
    }

    void OnEnable()
    {
        accionUsar.action.Enable();
    }

    public void Equipar()
    {
        equipado = true;
        modeloEnMano.SetActive(true);
        Avisar("Extintor listo: clic izquierdo para usarlo", 3f);
    }

    void Update()
    {
        if (!equipado)
        {
            return;
        }

        bool usando = accionUsar.action.IsPressed() && carga > 0f;
        if (usando && !chorro.isPlaying) chorro.Play();
        if (!usando && chorro.isPlaying) chorro.Stop();

        if (usando)
        {
            carga -= Time.deltaTime;
            Apuntar();
        }

        if (Time.time > avisoHasta)
        {
            texto.text = carga > 0f ? "Extintor: " + Mathf.CeilToInt(carga / cargaMaxima * 100f) + " %" : "Extintor vacío";
        }
    }

    void Apuntar()
    {
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        // la pared más cercana limita el alcance del chorro
        float distancia = alcance;
        if (Physics.Raycast(rayo, out RaycastHit pared, alcance, paredes, QueryTriggerInteraction.Ignore))
        {
            distancia = pared.distance + 0.3f;
        }
        // los fuegos tienen un collider trigger: el rayo grueso tiene que tocar triggers
        foreach (RaycastHit golpe in Physics.SphereCastAll(rayo, radio, distancia, ~0, QueryTriggerInteraction.Collide))
        {
            Fuego fuego = golpe.collider.GetComponentInParent<Fuego>();
            if (fuego == null || !fuego.Encendido)
            {
                continue;
            }
            if (!fuego.Apagar(Time.deltaTime))
            {
                Avisar("Este fuego es demasiado grande: ¡evacúa!", 2f);
            }
            else if (!fuego.Encendido)
            {
                Avisar("¡Fuego apagado!", 2f);
            }
        }
    }

    void Avisar(string mensaje, float segundos)
    {
        texto.text = mensaje;
        avisoHasta = Time.time + segundos;
    }
}
