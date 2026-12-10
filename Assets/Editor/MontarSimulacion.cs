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
        so.FindProperty("objetivoAlarma").intValue = 0;
        so.FindProperty("objetivoZonaSegura").intValue = 2;
        so.ApplyModifiedPropertiesWithoutUndo();
        so = new SerializedObject(objetivos);
        var textos = so.FindProperty("objetivos");
        string[] listaObjetivos = { "Activa la alarma con el pulsador", "Rescata a los heridos (0/3)", "Llega al punto de encuentro" };
        textos.arraySize = listaObjetivos.Length;
        for (int i = 0; i < listaObjetivos.Length; i++) textos.GetArrayElementAtIndex(i).stringValue = listaObjetivos[i];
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

        // ---------- Personas ----------
        var punto = new GameObject("Punto_encuentro").transform;
        punto.SetParent(raiz.transform, false);
        punto.position = PuntoEncuentro;
        var gestorPersonas = raiz.AddComponent<GestorPersonas>();
        Asignar(gestorPersonas, "objetivos", objetivos);
        Asignar(gestor, "personas", gestorPersonas);
        UnityEventTools.AddPersistentListener(Evento(gestor), gestorPersonas.EvacuarTodas);
        Personas(raiz.transform, gestor, gestorPersonas, punto, nivelPiso, pisos);
    }

    // Puntos de rutina de cada piso (pasillo y aulas) y las 22 personas repartidas en ellos.
    static void Personas(Transform raiz, GestorSimulacion gestor, GestorPersonas gestorPersonas, Transform punto, System.Func<int, float> nivelPiso, int pisos)
    {
        var contenedor = new GameObject("Personas").transform;
        contenedor.SetParent(raiz, false);
        var rutas = new GameObject("Puntos_rutina").transform;
        rutas.SetParent(raiz, false);
        var material = MaterialFigura();
        var azar = new System.Random(236);   // semilla fija: la misma escena cada vez que se genera
        float R(float a, float b) => a + (float)azar.NextDouble() * (b - a);

        // puntos por piso; se ajustan al NavMesh recién horneado
        Transform[] Puntos(int k, params Vector2[] xz)
        {
            float y = nivelPiso(k);
            var lista = new System.Collections.Generic.List<Transform>();
            foreach (var p in xz)
            {
                if (!NavMesh.SamplePosition(new Vector3(p.x, y + 0.2f, p.y), out var h, 1.5f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - y) > 0.5f)
                {
                    Debug.LogWarning("FICCT: punto de rutina fuera del NavMesh en piso " + k + " " + p);
                    continue;
                }
                var t = new GameObject("Punto_p" + k).transform;
                t.SetParent(rutas, false);
                t.position = h.position;
                lista.Add(t);
            }
            return lista.ToArray();
        }
        var puntos = new Transform[pisos + 1][];
        puntos[0] = Puntos(0, new Vector2(20.5f, 26f), new Vector2(20.5f, 40f), new Vector2(20.5f, 52f), new Vector2(17f, 7f),
                           new Vector2(11f, 9f), new Vector2(11f, 21f), new Vector2(5f, 44f), new Vector2(14f, 47f));
        for (int k = 1; k <= pisos; k++)
        {
            var xz = new System.Collections.Generic.List<Vector2>
            {
                new Vector2(11f, 29f), new Vector2(11f, 39f), new Vector2(11f, 50f), new Vector2(11f, 60f),
                new Vector2(4.5f, 30.7f), new Vector2(4.5f, 40.8f), new Vector2(4.5f, 50.9f),
                new Vector2(18f, 32f), new Vector2(18f, 41.6f), new Vector2(18f, 51.2f),
            };
            if (k == 1) xz.Add(new Vector2(11f, 9f));            // terraza
            if (k == 2 || k == 3) xz.Add(new Vector2(11f, 12f)); // pasillo de las oficinas del frente
            if (k == 4) { xz.Add(new Vector2(8f, 6f)); xz.Add(new Vector2(12f, 10f)); }   // auditorio
            puntos[k] = Puntos(k, xz.ToArray());
        }

        // escalera de emergencia: algunas personas de arriba salen por ahí (otra ruta)
        Transform Intermedio(int k)
        {
            var t = new GameObject("Paso_emergencia_p" + k).transform;
            t.SetParent(rutas, false);
            t.position = new Vector3(9.4f, nivelPiso(k), 71.2f);
            return t;
        }
        var intermedios = new Transform[pisos + 1];
        for (int k = 1; k <= pisos; k++) intermedios[k] = Intermedio(k);

        Color[] ropas = { new Color(0.15f, 0.3f, 0.65f), new Color(0.75f, 0.15f, 0.15f), new Color(0.9f, 0.9f, 0.9f), new Color(0.2f, 0.5f, 0.25f),
                          new Color(0.95f, 0.75f, 0.2f), new Color(0.35f, 0.35f, 0.38f), new Color(0.55f, 0.25f, 0.55f), new Color(0.1f, 0.1f, 0.12f), new Color(0.95f, 0.5f, 0.2f) };
        Color[] pantalones = { new Color(0.12f, 0.16f, 0.3f), new Color(0.08f, 0.08f, 0.09f), new Color(0.4f, 0.33f, 0.25f), new Color(0.3f, 0.32f, 0.35f) };
        Color[] pieles = { new Color(0.87f, 0.68f, 0.52f), new Color(0.72f, 0.52f, 0.37f), new Color(0.55f, 0.38f, 0.25f), new Color(0.93f, 0.78f, 0.65f) };
        Color[] pelos = { new Color(0.08f, 0.06f, 0.05f), new Color(0.25f, 0.15f, 0.08f), new Color(0.5f, 0.35f, 0.15f), new Color(0.15f, 0.12f, 0.1f) };
        T Elegir<T>(T[] a) => a[azar.Next(a.Length)];

        int n = 0;
        void Crear(int piso, PersonaFICCT.Tipo tipo, Vector3? lugar = null)
        {
            var go = new GameObject("Persona_" + (++n) + "_p" + piso + (tipo == PersonaFICCT.Tipo.Normal ? "" : "_" + tipo));
            go.layer = CapaInteractuable;
            go.transform.SetParent(contenedor, false);
            Vector3 inicio = lugar ?? puntos[piso][azar.Next(puntos[piso].Length)].position;
            if (lugar.HasValue && NavMesh.SamplePosition(inicio + Vector3.up * 0.2f, out var h, 1.5f, NavMesh.AllAreas)) inicio = h.position;
            go.transform.position = inicio;
            go.transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);

            var figura = ArmarFigura(go.transform, material, out var partes);
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = 0.3f; agente.height = 1.8f; agente.speed = 1.2f; agente.angularSpeed = 360f; agente.acceleration = 10f;
            agente.stoppingDistance = 0.3f;
            agente.avoidancePriority = azar.Next(30, 70);
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = 0.3f; cap.height = 1.8f; cap.center = new Vector3(0f, 0.9f, 0f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var fp = go.AddComponent<FiguraPersona>();
            var so = new SerializedObject(fp);
            so.FindProperty("cuerpo").objectReferenceValue = figura;
            so.FindProperty("brazoIzquierdo").objectReferenceValue = partes[0];
            so.FindProperty("brazoDerecho").objectReferenceValue = partes[1];
            so.FindProperty("piernaIzquierda").objectReferenceValue = partes[2];
            so.FindProperty("piernaDerecha").objectReferenceValue = partes[3];
            void Lista(string campo, params string[] nombres)
            {
                var rs = figura.GetComponentsInChildren<Renderer>().Where(r => nombres.Contains(r.name)).ToArray();
                var l = so.FindProperty(campo);
                l.arraySize = rs.Length;
                for (int i = 0; i < rs.Length; i++) l.GetArrayElementAtIndex(i).objectReferenceValue = rs[i];
            }
            Lista("ropa", "Torso", "Brazo");
            Lista("pantalon", "Pierna", "Cadera");
            Lista("piel", "Cabeza", "Mano");
            Lista("pelo", "Pelo");
            so.FindProperty("colorRopa").colorValue = Elegir(ropas);
            so.FindProperty("colorPantalon").colorValue = Elegir(pantalones);
            so.FindProperty("colorPiel").colorValue = Elegir(pieles);
            so.FindProperty("colorPelo").colorValue = Elegir(pelos);
            so.ApplyModifiedPropertiesWithoutUndo();

            var persona = go.AddComponent<PersonaFICCT>();
            so = new SerializedObject(persona);
            so.FindProperty("tipo").enumValueIndex = (int)tipo;
            var rutina = so.FindProperty("puntosRutina");
            rutina.arraySize = puntos[piso].Length;
            for (int i = 0; i < puntos[piso].Length; i++) rutina.GetArrayElementAtIndex(i).objectReferenceValue = puntos[piso][i];
            so.FindProperty("puntoEncuentro").objectReferenceValue = punto;
            // una de cada tres personas de los pisos sale por la escalera de emergencia
            if (piso > 0 && tipo == PersonaFICCT.Tipo.Normal && azar.Next(3) == 0)
                so.FindProperty("puntoIntermedio").objectReferenceValue = intermedios[piso];
            so.FindProperty("velocidadRutina").floatValue = R(0.9f, 1.5f);
            so.FindProperty("velocidadEvacuar").floatValue = R(2f, 3.8f);
            so.FindProperty("segundosReaccion").floatValue = R(0f, 2.5f);
            so.FindProperty("gestor").objectReferenceValue = gestor;
            so.FindProperty("personas").objectReferenceValue = gestorPersonas;
            so.FindProperty("textoIndicacion").stringValue = "";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 22 personas: PB 4, piso 1 5, piso 2 5, piso 3 4, piso 4 4 (con 3 heridas y 1 desorientada)
        for (int i = 0; i < 4; i++) Crear(0, PersonaFICCT.Tipo.Normal);
        for (int i = 0; i < 3; i++) Crear(1, PersonaFICCT.Tipo.Normal);
        Crear(1, PersonaFICCT.Tipo.Desorientada, new Vector3(11f, nivelPiso(1), 35f));
        Crear(1, PersonaFICCT.Tipo.Herida, new Vector3(17.5f, nivelPiso(1), 33f));
        for (int i = 0; i < 3; i++) Crear(2, PersonaFICCT.Tipo.Normal);
        Crear(2, PersonaFICCT.Tipo.Herida, new Vector3(5.5f, nivelPiso(2), 32f));
        Crear(2, PersonaFICCT.Tipo.Herida, new Vector3(11.2f, nivelPiso(2), 66.4f));
        for (int i = 0; i < 4; i++) Crear(3, PersonaFICCT.Tipo.Normal);
        for (int i = 0; i < 4; i++) Crear(4, PersonaFICCT.Tipo.Normal);
    }

    // Material compartido de las figuras (el color de cada parte va por MaterialPropertyBlock)
    static Material MaterialFigura()
    {
        const string ruta = "Assets/Materiales/FICCT/Mat_Figura.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(m, ruta);
        }
        return m;
    }

    // Figura de 1,8 m con los pies en el origen. Devuelve el "Cuerpo" y los pivotes de brazos y piernas.
    static Transform ArmarFigura(Transform padre, Material material, out Transform[] partes)
    {
        var cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(padre, false);
        Transform Pieza(Transform p, string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.layer = CapaInteractuable;
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go.transform;
        }
        Transform Pivote(string nombre, Vector3 pos)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(cuerpo, false);
            t.localPosition = pos;
            return t;
        }
        Pieza(cuerpo, "Cadera", PrimitiveType.Cube, new Vector3(0f, 0.92f, 0f), new Vector3(0.4f, 0.16f, 0.22f));
        Pieza(cuerpo, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.24f, 0f), new Vector3(0.44f, 0.52f, 0.24f));
        Pieza(cuerpo, "Cabeza", PrimitiveType.Sphere, new Vector3(0f, 1.63f, 0f), new Vector3(0.24f, 0.28f, 0.25f));
        Pieza(cuerpo, "Pelo", PrimitiveType.Sphere, new Vector3(0f, 1.69f, -0.02f), new Vector3(0.26f, 0.2f, 0.27f));
        var brazoI = Pivote("Hombro_izq", new Vector3(-0.28f, 1.46f, 0f));
        var brazoD = Pivote("Hombro_der", new Vector3(0.28f, 1.46f, 0f));
        var piernaI = Pivote("Cadera_izq", new Vector3(-0.11f, 0.9f, 0f));
        var piernaD = Pivote("Cadera_der", new Vector3(0.11f, 0.9f, 0f));
        foreach (var b in new[] { brazoI, brazoD })
        {
            Pieza(b, "Brazo", PrimitiveType.Cube, new Vector3(0f, -0.28f, 0f), new Vector3(0.12f, 0.56f, 0.14f));
            Pieza(b, "Mano", PrimitiveType.Sphere, new Vector3(0f, -0.6f, 0f), new Vector3(0.1f, 0.11f, 0.1f));
        }
        foreach (var l in new[] { piernaI, piernaD })
            Pieza(l, "Pierna", PrimitiveType.Cube, new Vector3(0f, -0.45f, 0f), new Vector3(0.17f, 0.9f, 0.19f));
        partes = new[] { brazoI, brazoD, piernaI, piernaD };
        return cuerpo;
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
