using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Prueba en Play del rescate: activa la alarma, hace que las personas heridas y atrapadas sigan al jugador,
// lleva al jugador a la plaza y comprueba que el contador de personas salvadas llegue a 3.
// Se corre en batch (sin -quit): Unity.exe -batchmode -projectPath ... -executeMethod PruebaRescate.Ejecutar
[InitializeOnLoad]
public static class PruebaRescate
{
    const string Clave = "FICCT_PruebaRescate";

    static PruebaRescate()
    {
        // al entrar en Play se recarga el dominio: volver a engancharse si la prueba está en curso
        if (!SessionState.GetBool(Clave, false)) return;
        EditorApplication.playModeStateChanged += AlCambiar;
        if (EditorApplication.isPlaying) Empezar();
    }

    static void AlCambiar(PlayModeStateChange cambio)
    {
        if (cambio == PlayModeStateChange.EnteredPlayMode) Empezar();
    }

    static void Empezar()
    {
        EditorApplication.update -= Avanzar;
        inicio = EditorApplication.timeSinceStartup;
        paso = 0;
        EditorApplication.update += Avanzar;
    }

    static double inicio;
    static int paso;
    static GestorSimulacion gestor;
    static GestorPersonas personas;
    static ControladorPrimeraPersona jugador;
    static PersonaFICCT[] aRescatar;
    static double ultimoLog;

    public static void Ejecutar()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT_PlantaBaja.unity");
        SessionState.SetBool(Clave, true);
        EditorApplication.playModeStateChanged += AlCambiar;
        EditorApplication.EnterPlaymode();
    }

    static double T => EditorApplication.timeSinceStartup - inicio;

    static void Avanzar()
    {
        if (T > 200)
        {
            Terminar("tiempo agotado");
            return;
        }
        if (paso == 0 && T > 1.5)
        {
            gestor = Object.FindFirstObjectByType<GestorSimulacion>();
            personas = Object.FindFirstObjectByType<GestorPersonas>();
            jugador = Object.FindFirstObjectByType<ControladorPrimeraPersona>();
            typeof(GestorSimulacion).GetMethod("CambiarEstado", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(gestor, new object[] { EstadoSimulacion.Normal });
            gestor.ActivarAlarma(true);
            Debug.Log("PRUEBA: alarma activada, estado " + gestor.Estado);
            paso = 1;
        }
        else if (paso == 1 && T > 18)
        {
            // el fuego chico de la puerta del aula del piso 2 ya está encendido: apagarlo como con el extintor
            var puerta = GameObject.Find("Fuego_puerta_aula_piso2").GetComponent<Fuego>();
            Debug.Log("PRUEBA: fuego de la puerta encendido " + puerta.Encendido);
            for (int i = 0; i < 20 && puerta.Encendido; i++) puerta.Apagar(0.2f);
            Debug.Log("PRUEBA: fuego de la puerta apagado " + !puerta.Encendido
                      + ", obstáculo activo " + puerta.GetComponent<UnityEngine.AI.NavMeshObstacle>().enabled);
            aRescatar = System.Array.FindAll(Object.FindObjectsByType<PersonaFICCT>(FindObjectsSortMode.None),
                p => p.TipoPersona != PersonaFICCT.Tipo.Normal);
            foreach (var p in aRescatar)
            {
                Debug.Log("PRUEBA: " + p.name + " tipo " + p.TipoPersona + " estado " + p.EstadoActual + " puede " + p.PuedeInteractuar
                          + " en " + p.transform.position);
                if (p.PuedeInteractuar) p.Interactuar();
                Debug.Log("PRUEBA: contador del objetivo " + personas.Rescatadas + "/3");
            }
            // el jugador espera en la plaza, cerca de la zona segura pero fuera de ella
            var cc = jugador.GetComponent<CharacterController>();
            cc.enabled = false;
            jugador.transform.position = new Vector3(-7f, 0.1f, 19f);
            cc.enabled = true;
            paso = 2;
        }
        else if (paso == 2)
        {
            int cerca = 0;
            foreach (var p in aRescatar)
                if (Vector3.Distance(p.transform.position, jugador.transform.position) < 8f) cerca++;
            if (T - ultimoLog > 5)
            {
                ultimoLog = T;
                foreach (var p in aRescatar)
                    Debug.Log("PRUEBA t=" + T.ToString("0") + " " + p.name + " " + p.EstadoActual + " a "
                              + Vector3.Distance(p.transform.position, jugador.transform.position).ToString("0.0") + " m, pos " + p.transform.position
                              + Agente(p));
            }
            if (cerca == aRescatar.Length || T > 110)
            {
                Debug.Log("PRUEBA: " + cerca + " de " + aRescatar.Length + " llegaron junto al jugador; entra a la zona segura");
                gestor.LlegarZonaSegura();
                paso = 3;
            }
        }
        else if (paso == 3)
        {
            Debug.Log("PRUEBA: estado final " + gestor.Estado + ", salvadas " + personas.Salvadas);
            Debug.Log("PRUEBA: resumen\n" + personas.Resumen());
            Terminar("fin");
        }
    }

    static string Agente(PersonaFICCT p)
    {
        var a = p.GetComponent<UnityEngine.AI.NavMeshAgent>();
        return " | navmesh " + a.isOnNavMesh + ", ruta " + a.pathStatus + ", tiene " + a.hasPath + ", pend " + a.pathPending
               + ", resta " + a.remainingDistance.ToString("0.0") + ", vel " + a.velocity.magnitude.ToString("0.0")
               + ", esquinas " + a.path.corners.Length + (a.path.corners.Length > 0 ? ", fin " + a.path.corners[a.path.corners.Length - 1] : "");
    }

    static void Terminar(string motivo)
    {
        Debug.Log("PRUEBA terminada: " + motivo);
        EditorApplication.update -= Avanzar;
        SessionState.SetBool(Clave, false);
        EditorApplication.Exit(0);
    }
}
