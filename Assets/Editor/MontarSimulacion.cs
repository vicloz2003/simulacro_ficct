using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Coloca en la escena de la FICCT las piezas del simulacro (scripts del docente y propios):
// jugador con interacción, HUD, gestor de la simulación, pulsador de alarma, zona segura en la plaza
// e iluminación de emergencia. Lo llama GeneradorFICCT.Generar después de hornear el NavMesh,
// así al regenerar el edificio la simulación se vuelve a armar sola.
public static class MontarSimulacion
{
    const int CapaInteractuable = 8;

    // Punto de encuentro: en la plaza de ladrillo, frente a la fachada oeste
    public static readonly Vector3 PuntoEncuentro = new Vector3(-7f, 0f, 30f);

    public static void Montar(float largoEdificio, float anchoEdificio, System.Func<int, float> nivelPiso, int pisos)
    {
        var jugador = GameObject.Find("Jugador");
        var controlador = jugador.GetComponent<ControladorPrimeraPersona>();
        var camara = jugador.GetComponentInChildren<Camera>();
        var hud = GameObject.Find("HUD").transform;

        var raiz = new GameObject("Simulacion");

        // ---------- HUD (el panel va al final para que tape a los demás textos) ----------
        var indicacion = Texto(hud, "Indicacion", new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(700f, 50f), 30, TextAlignmentOptions.Center);
        var textoObjetivos = Texto(hud, "Objetivos", new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(520f, 220f), 24, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f));
        var reloj = Texto(hud, "Reloj", new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(300f, 50f), 34, TextAlignmentOptions.Top, new Vector2(0.5f, 1f));
        var humo = Texto(hud, "Humo", new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(300f, 50f), 26, TextAlignmentOptions.TopRight, new Vector2(1f, 1f));
        humo.text = "";
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.layer = 5;
        panel.transform.SetParent(hud, false);
        var rp = (RectTransform)panel.transform;
        rp.anchorMin = Vector2.zero; rp.anchorMax = Vector2.one; rp.offsetMin = rp.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
        var titulo = Texto(panel.transform, "Titulo", new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1200f, 90f), 56, TextAlignmentOptions.Center);
        var detalle = Texto(panel.transform, "Detalle", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1100f, 420f), 28, TextAlignmentOptions.Top);

        var hudIndicacion = hud.gameObject.AddComponent<IndicacionHUD>();
        Asignar(hudIndicacion, "texto", indicacion);

        // ---------- Jugador: interacción con E ----------
        var interactor = jugador.AddComponent<InteractorJugador>();
        Asignar(interactor, "camara", camara);
        Asignar(interactor, "accionInteractuar", Accion("Player/Interact"));
        Asignar(interactor, "indicacion", hudIndicacion);
        var so = new SerializedObject(interactor);
        so.FindProperty("capas").intValue = (1 << 0) | (1 << 6) | (1 << CapaInteractuable);
        so.ApplyModifiedPropertiesWithoutUndo();
        Asignar(controlador, "accionAgachar", Accion("Player/Crouch"));

        // ---------- Gestor de la simulación ----------
        var gestor = raiz.AddComponent<GestorSimulacion>();
        var penalizaciones = raiz.AddComponent<RegistroPenalizaciones>();
        var objetivos = raiz.AddComponent<GestorObjetivos>();
        var pantalla = raiz.AddComponent<PantallaResultados>();
        Asignar(objetivos, "texto", textoObjetivos);
        Asignar(pantalla, "panel", panel);
        Asignar(pantalla, "titulo", titulo);
        Asignar(pantalla, "detalle", detalle);
        Asignar(pantalla, "reloj", reloj);
        Asignar(gestor, "jugador", controlador);
        Asignar(gestor, "interactor", interactor);
        Asignar(gestor, "pantalla", pantalla);
        Asignar(gestor, "objetivos", objetivos);
        Asignar(gestor, "penalizaciones", penalizaciones);
        so = new SerializedObject(gestor);
        so.FindProperty("tiempoLimite").floatValue = 60f;    // un minuto para evacuar
        so.FindProperty("tiempoIdeal").floatValue = 30f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Sirena: suena en bucle al empezar la emergencia
        var sirena = raiz.AddComponent<AudioSource>();
        sirena.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Alarma.wav");
        sirena.playOnAwake = false; sirena.loop = true; sirena.volume = 0.35f;
        UnityEventTools.AddPersistentListener(Evento(gestor), sirena.Play);

        // ---------- Pulsador de alarma: en la pared oeste del pasillo de aulas del piso 2, cerca del jugador ----------
        var pulsador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pulsador.name = "Pulsador_alarma";
        pulsador.layer = CapaInteractuable;
        pulsador.transform.SetParent(raiz.transform, false);
        pulsador.transform.position = new Vector3(9.15f, nivelPiso(2) + 1.4f, 30f);
        pulsador.transform.localScale = new Vector3(0.1f, 0.3f, 0.25f);
        pulsador.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Alarma.mat");
        var componentePulsador = pulsador.AddComponent<PulsadorAlarma>();
        Asignar(componentePulsador, "gestor", gestor);
        so = new SerializedObject(componentePulsador);
        so.FindProperty("textoIndicacion").stringValue = "E: Activar alarma de incendio";
        so.FindProperty("motivoBloqueo").stringValue = "La alarma ya está sonando";
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---------- Zona segura (punto de encuentro) en la plaza ----------
        var zona = new GameObject("Zona_segura");
        zona.transform.SetParent(raiz.transform, false);
        zona.transform.position = PuntoEncuentro + Vector3.up;
        var trigger = zona.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(8f, 2f, 12f);
        Asignar(zona.AddComponent<ZonaSegura>(), "gestor", gestor);
        var marca = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marca.name = "Zona_segura_piso";
        Object.DestroyImmediate(marca.GetComponent<Collider>());
        marca.transform.SetParent(zona.transform, false);
        marca.transform.localPosition = new Vector3(0f, -0.97f, 0f);
        marca.transform.localScale = new Vector3(8f, 0.02f, 12f);
        marca.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_ZonaSegura.mat");

        // ---------- Iluminación de emergencia: luces rojas en los pasillos y un Volume ----------
        var iluminacion = new GameObject("Iluminacion_emergencia");
        iluminacion.transform.SetParent(raiz.transform, false);
        var luces = new System.Collections.Generic.List<Light>();
        void LuzRoja(Vector3 p)
        {
            var l = new GameObject("Luz_emergencia").AddComponent<Light>();
            l.transform.SetParent(iluminacion.transform, false);
            l.transform.position = p;
            l.type = LightType.Point; l.color = new Color(1f, 0.15f, 0.1f); l.range = 9f; l.intensity = 4f; l.shadows = LightShadows.None;
            luces.Add(l);
        }
        LuzRoja(new Vector3(11f, 3.4f, 10f));
        LuzRoja(new Vector3(11f, 3.4f, 24f));
        LuzRoja(new Vector3(20.5f, 3.4f, 40f));
        LuzRoja(new Vector3(11f, 3.4f, 63f));
        for (int k = 1; k <= pisos; k++)
            foreach (float z in new[] { 30f, 45f, 60f })
                LuzRoja(new Vector3(11f, nivelPiso(k) + 3.2f, z));
        var volumen = iluminacion.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.priority = 10f;
        volumen.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/VP_Emergencia.asset");
        var controlLuz = iluminacion.AddComponent<ControladorIluminacion>();
        Asignar(controlLuz, "luzPrincipal", Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional));
        Asignar(controlLuz, "volumenEmergencia", volumen);
        so = new SerializedObject(controlLuz);
        var lista = so.FindProperty("lucesEmergencia");
        lista.arraySize = luces.Count;
        for (int i = 0; i < luces.Count; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = luces[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(Evento(gestor), controlLuz.ActivarEmergencia);
    }

    // Prueba en batch: desde distintos lugares de cada piso, ¿hay ruta completa hasta el punto de encuentro?
    public static void Verificar()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/FICCT_PlantaBaja.unity");
        var lugares = new (string, Vector3)[]
        {
            ("PB sala docentes", new Vector3(4f, 0f, 10f)), ("PB biblioteca", new Vector3(5f, 0f, 45f)), ("PB kiosko", new Vector3(14f, 0f, 58f)),
            ("Piso1 aula oeste", new Vector3(4f, 4.3f, 40f)), ("Piso1 aula este", new Vector3(17f, 4.3f, 40f)), ("Piso1 terraza", new Vector3(11f, 4.3f, 8f)),
            ("Piso2 aula", new Vector3(4f, 8.3f, 45f)), ("Piso2 oficina", new Vector3(3f, 8.3f, 8f)), ("Piso2 baños", new Vector3(11f, 8.3f, 66f)),
            ("Piso3 aula", new Vector3(17f, 12.3f, 50f)), ("Piso4 auditorio", new Vector3(8f, 16.3f, 8f)), ("Piso4 aula", new Vector3(4f, 16.3f, 35f)),
            ("Escalera emergencia piso3", new Vector3(9f, 12.3f, 71f)),
        };
        NavMesh.SamplePosition(PuntoEncuentro, out var destino, 3f, NavMesh.AllAreas);
        var ruta = new NavMeshPath();
        foreach (var (nombre, p) in lugares)
        {
            if (!NavMesh.SamplePosition(p + Vector3.up * 0.2f, out var origen, 2f, NavMesh.AllAreas))
            {
                Debug.Log("FICCT ruta: " + nombre + " -> SIN NAVMESH en " + p);
                continue;
            }
            NavMesh.CalculatePath(origen.position, destino.position, NavMesh.AllAreas, ruta);
            float largo = 0f;
            for (int i = 1; i < ruta.corners.Length; i++) largo += Vector3.Distance(ruta.corners[i - 1], ruta.corners[i]);
            Debug.Log("FICCT ruta: " + nombre + " -> " + ruta.status + ", " + largo.ToString("0") + " m");
        }
    }

    static UnityEngine.Events.UnityEvent Evento(GestorSimulacion gestor)
    {
        // el evento es privado: se lee por reflexión para conectar acciones como en el Inspector
        var campo = typeof(GestorSimulacion).GetField("alIniciarEmergencia", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return (UnityEngine.Events.UnityEvent)campo.GetValue(gestor);
    }

    static InputActionReference Accion(string nombre)
    {
        return AssetDatabase.LoadAllAssetsAtPath("Assets/InputSystem_Actions.inputactions")
            .OfType<InputActionReference>()
            .First(r => r.name.Replace(" ", "") == nombre || r.action.name == nombre.Split('/')[1] && r.action.actionMap.name == nombre.Split('/')[0]);
    }

    static void Asignar(Object componente, string campo, Object valor)
    {
        var so = new SerializedObject(componente);
        var p = so.FindProperty(campo);
        if (p == null) { Debug.LogError("FICCT: no existe el campo " + campo + " en " + componente.GetType().Name); return; }
        p.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static TMP_Text Texto(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, float tamLetra, TextAlignmentOptions alineacion, Vector2? pivote = null)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(padre, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = ancla;
        r.pivot = pivote ?? new Vector2(0.5f, 0f);
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.fontSize = tamLetra;
        t.alignment = alineacion;
        t.color = Color.white;
        t.outlineWidth = 0.15f;
        t.outlineColor = Color.black;
        return t;
    }
}
