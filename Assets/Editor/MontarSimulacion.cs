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
        var textoObjetivos = Texto(hud, "Objetivos", new Vector2(0f, 1f), new Vector2(20f, -80f), new Vector2(760f, 260f), 24, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f));
        var reloj = Texto(hud, "Reloj", new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(300f, 50f), 34, TextAlignmentOptions.Top, new Vector2(0.5f, 1f));
        var humo = Texto(hud, "Humo", new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(460f, 50f), 26, TextAlignmentOptions.TopRight, new Vector2(1f, 1f));
        humo.text = "";
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.layer = 5;
        panel.transform.SetParent(hud, false);
        var rp = (RectTransform)panel.transform;
        rp.anchorMin = Vector2.zero; rp.anchorMax = Vector2.one; rp.offsetMin = rp.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
        // título arriba y el detalle debajo, sin encimarse
        var titulo = Texto(panel.transform, "Titulo", new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1600f, 100f), 64, TextAlignmentOptions.Center, new Vector2(0.5f, 1f));
        var detalle = Texto(panel.transform, "Detalle", new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(1500f, 760f), 32, TextAlignmentOptions.Top, new Vector2(0.5f, 1f));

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
        so.FindProperty("tiempoLimite").floatValue = 180f;   // tres minutos para evacuar
        so.FindProperty("tiempoIdeal").floatValue = 90f;
        so.FindProperty("objetivoAlarma").intValue = 0;
        so.FindProperty("objetivoZonaSegura").intValue = 2;
        so.ApplyModifiedPropertiesWithoutUndo();
        so = new SerializedObject(objetivos);
        var textos = so.FindProperty("objetivos");
        string[] listaObjetivos = { "Activa la alarma con el pulsador", "Rescata a las 4 personas heridas o atrapadas (0/4)", "Llega al punto de encuentro (plaza)" };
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
        so = new SerializedObject(gestorPersonas);
        so.FindProperty("pista").stringValue = "Tienen una flecha amarilla sobre la cabeza:\n      piso 2: aula detrás del pulsador y segunda aula del otro lado del pasillo;\n      piso 1: primera aula a la derecha al salir de la escalera principal, y puerta de la terraza";
        so.ApplyModifiedPropertiesWithoutUndo();
        Asignar(gestor, "personas", gestorPersonas);
        UnityEventTools.AddPersistentListener(Evento(gestor), gestorPersonas.EvacuarTodas);
        Personas(raiz.transform, gestor, gestorPersonas, punto, nivelPiso, pisos);

        // ---------- Emergencia: fuego, humo, derrumbe, señales, corte de luz y extintor ----------
        Emergencia(raiz.transform, gestor, penalizaciones, objetivos, jugador, controlador, camara, hud, humo, luces, nivelPiso, pisos);

        // texto de bienvenida
        so = new SerializedObject(pantalla);
        so.FindProperty("instrucciones").stringValue =
            "Hay un incendio en la FICCT. Tienes 3 minutos desde la alarma para llegar al punto de encuentro en la plaza.\n"
            + "Activa el pulsador del pasillo (E). Rescata a las 4 personas heridas o atrapadas: acércate y pulsa E para que te sigan hasta la plaza.\n"
            + "Con el extintor (E para recogerlo, clic para usarlo) apagas fuegos chicos; los grandes no.\n"
            + "En el humo agáchate (C): pierdes vida más lento. Si la escalera principal se derrumba, desde el piso 1 sal por la puerta roja de emergencia al fondo del pasillo.";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Emergencia(Transform raiz, GestorSimulacion gestor, RegistroPenalizaciones penalizaciones, GestorObjetivos objetivos,
                           GameObject jugador, ControladorPrimeraPersona controlador, Camera camara, Transform hud, TMP_Text textoHumo,
                           System.Collections.Generic.List<Light> lucesEmergencia, System.Func<int, float> nivelPiso, int pisos)
    {
        var contenedor = new GameObject("Emergencia_FICCT").transform;
        contenedor.SetParent(raiz, false);
        var salud = jugador.GetComponent<SaludJugador>();
        Asignar(salud, "gestor", gestor);
        var ss = new SerializedObject(salud);
        ss.FindProperty("danoPorSegundo").floatValue = 12f;     // tocar la llama quema, pero se puede cruzar
        ss.FindProperty("segundosEnLlamas").floatValue = 1f;
        ss.ApplyModifiedPropertiesWithoutUndo();

        // humo en el jugador: resta vida, menos agachado
        var exposicion = jugador.AddComponent<ExposicionJugador>();
        Asignar(exposicion, "gestor", gestor);
        Asignar(exposicion, "penalizaciones", penalizaciones);
        Asignar(exposicion, "texto", textoHumo);
        Asignar(exposicion, "salud", salud);
        Asignar(exposicion, "controlador", controlador);

        // niebla de humo que se espesa poco a poco
        var humoAmbiente = contenedor.gameObject.AddComponent<HumoAmbiente>();
        var so = new SerializedObject(humoAmbiente);
        so.FindProperty("densidadMaxima").floatValue = 0.02f;
        so.FindProperty("segundosHastaMaximo").floatValue = 45f;
        so.ApplyModifiedPropertiesWithoutUndo();

        // focos de fuego (prefab Fuego de la clase), cada uno con su caja de humo
        var prefabFuego = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Fuego.prefab");
        var focos = new System.Collections.Generic.List<Fuego>();
        var tiempos = new System.Collections.Generic.List<float>();
        void Foco(string nombre, Vector3 p, bool grande, float segundos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabFuego, contenedor);
            go.name = nombre;
            go.transform.position = p;
            var humoZona = new GameObject("Humo_" + nombre);
            humoZona.transform.SetParent(contenedor, false);
            humoZona.transform.position = p + Vector3.up * 1.3f;
            var caja = humoZona.AddComponent<BoxCollider>();
            caja.isTrigger = true;
            caja.size = grande ? new Vector3(7f, 2.6f, 7f) : new Vector3(3f, 2.6f, 3f);
            var zr = humoZona.AddComponent<ZonaRiesgo>();
            var sz = new SerializedObject(zr);
            sz.FindProperty("danioPorSegundo").floatValue = grande ? 9f : 4f;
            sz.ApplyModifiedPropertiesWithoutUndo();
            var fuego = go.GetComponent<Fuego>();
            var sf = new SerializedObject(fuego);
            sf.FindProperty("grande").boolValue = grande;
            sf.FindProperty("escalaInicial").floatValue = grande ? 1f : 0.4f;
            sf.FindProperty("escalaFinal").floatValue = grande ? 2.6f : 1.1f;
            sf.FindProperty("segundosCrecer").floatValue = grande ? 25f : 15f;
            sf.FindProperty("zonaHumo").objectReferenceValue = humoZona;
            sf.ApplyModifiedPropertiesWithoutUndo();
            focos.Add(fuego);
            tiempos.Add(segundos);
        }
        float y1 = nivelPiso(1), y2 = nivelPiso(2);
        Foco("Fuego_pasillo_piso2", new Vector3(9.8f, y2, 42f), false, 0f);     // pegado a la pared oeste: queda paso por el lado este
        Foco("Fuego_puerta_aula_piso2", new Vector3(9.9f, y2, 34.6f), false, 5f);   // tapa la puerta del aula del herido
        Foco("Fuego_escalera_principal", new Vector3(0.4f, 2.15f, 19.2f), true, 8f);
        Foco("Fuego_aula_oeste_piso1", new Vector3(2f, y1, 42f), true, 16f);   // dentro del aula, contra la pared del fondo: no corta el pasillo
        Foco("Fuego_fondo_piso2", new Vector3(12.2f, y2, 52f), false, 22f);     // pegado a la pared este
        Foco("Fuego_aulas_piso1", new Vector3(12.2f, y1, 30f), false, 28f);   // pegado a la pared este: queda paso
        var propagacion = contenedor.gameObject.AddComponent<PropagacionFuego>();
        so = new SerializedObject(propagacion);
        var lf = so.FindProperty("focos"); var lt = so.FindProperty("segundosDesdeInicio");
        lf.arraySize = focos.Count; lt.arraySize = tiempos.Count;
        for (int i = 0; i < focos.Count; i++) { lf.GetArrayElementAtIndex(i).objectReferenceValue = focos[i]; lt.GetArrayElementAtIndex(i).floatValue = tiempos[i]; }
        so.ApplyModifiedPropertiesWithoutUndo();

        // derrumbe en el descanso de la escalera principal (entre planta baja y piso 1): escombros con NavMeshObstacle (carve)
        var bloqueo = new GameObject("Derrumbe_escalera_principal");
        bloqueo.transform.SetParent(contenedor, false);
        var escombros = new GameObject("Escombros");
        escombros.transform.SetParent(bloqueo.transform, false);
        // tapa el descanso entero, con altura hasta casi el piso 1 para que no se pueda pasar por encima
        escombros.transform.position = new Vector3(2.45f, 3.2f, 21.6f);
        var colEsc = escombros.AddComponent<BoxCollider>();
        colEsc.size = new Vector3(8.3f, 2.1f, 7.9f);
        var obstaculo = escombros.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = colEsc.size;
        obstaculo.carving = true;
        // y el comienzo del tramo que baja a la planta baja
        var tramo = new GameObject("Escombros_tramo");
        tramo.transform.SetParent(escombros.transform, false);
        tramo.transform.position = new Vector3(6.5f, 2.6f, 19.85f);
        var colTramo = tramo.AddComponent<BoxCollider>();
        colTramo.size = new Vector3(3.6f, 3.2f, 3.3f);
        var obsTramo = tramo.AddComponent<NavMeshObstacle>();
        obsTramo.shape = NavMeshObstacleShape.Box;
        obsTramo.size = colTramo.size;
        obsTramo.carving = true;
        var matEscombros = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Escombros.mat");
        var azar = new System.Random(65);
        for (int i = 0; i < 22; i++)
        {
            var bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bloque.name = "Escombro";
            Object.DestroyImmediate(bloque.GetComponent<Collider>());
            bloque.transform.SetParent(escombros.transform, false);
            bloque.transform.localPosition = i < 14
                ? new Vector3((float)azar.NextDouble() * 7.4f - 3.8f, (float)azar.NextDouble() * 1.1f - 1.0f, (float)azar.NextDouble() * 7f - 3.5f)
                : new Vector3(3.0f + (float)azar.NextDouble() * 2.6f, (float)azar.NextDouble() * 1.6f - 1.9f, (float)azar.NextDouble() * 2.8f - 3.1f);   // sobre el tramo que baja
            bloque.transform.localRotation = Quaternion.Euler(azar.Next(0, 40), azar.Next(0, 360), azar.Next(0, 40));
            float t = 0.6f + (float)azar.NextDouble() * 1.2f;
            bloque.transform.localScale = new Vector3(t * 1.4f, t * 0.6f, t);
            bloque.GetComponent<Renderer>().sharedMaterial = matEscombros;
        }
        var componenteBloqueo = bloqueo.AddComponent<BloqueoRuta>();
        so = new SerializedObject(componenteBloqueo);
        var objs = so.FindProperty("objetosBloqueo");
        objs.arraySize = 1;
        objs.GetArrayElementAtIndex(0).objectReferenceValue = escombros;
        so.ApplyModifiedPropertiesWithoutUndo();
        escombros.SetActive(false);   // oculto hasta el derrumbe (si quedara activo, su carve cortaría la escalera desde el inicio)

        // letreros de salida con el Shader Graph SG_Senal (normal, emergencia, bloqueada)
        var matSenal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_SenalSG.mat");
        var matPictograma = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Pictograma.mat");
        var principales = new System.Collections.Generic.List<SenalEstado>();
        var deEmergencia = new System.Collections.Generic.List<SenalEstado>();
        SenalEstado Senal(string texto, Vector3 p, bool miraHaciaMenosZ, bool pictograma)
        {
            var go = new GameObject("Senal_" + texto.Replace(' ', '_'));
            go.transform.SetParent(contenedor, false);
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, miraHaciaMenosZ ? 180f : 0f, 0f));
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(go.transform, false);
            panel.transform.localScale = new Vector3(1.2f, 0.3f, 0.04f);
            panel.GetComponent<Renderer>().sharedMaterial = matSenal;
            var t = new GameObject("Texto", typeof(RectTransform)).AddComponent<TextMeshPro>();
            t.transform.SetParent(go.transform, false);
            t.transform.localPosition = new Vector3(0f, 0f, -0.03f);
            ((RectTransform)t.transform).sizeDelta = new Vector2(1.12f, 0.26f);
            t.font = TMP_Settings.defaultFontAsset;
            t.enableAutoSizing = true; t.fontSizeMin = 0.3f; t.fontSizeMax = 2f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.text = texto;
            if (pictograma)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Pictograma";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(go.transform, false);
                q.transform.localPosition = new Vector3(0f, -0.45f, -0.01f);
                q.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = matPictograma;
            }
            var senal = go.AddComponent<SenalEstado>();
            var ss = new SerializedObject(senal);
            ss.FindProperty("panel").objectReferenceValue = panel.GetComponent<Renderer>();
            ss.FindProperty("texto").objectReferenceValue = t;
            ss.FindProperty("empezarComoSalida").boolValue = true;
            ss.FindProperty("textoSalida").stringValue = texto;
            ss.ApplyModifiedPropertiesWithoutUndo();
            return senal;
        }
        for (int k = 1; k <= pisos; k++)
        {
            float y = nivelPiso(k);
            var escalera = Senal("SALIDA ESCALERA", new Vector3(11f, y + 2.6f, 25.75f), true, false);
            // el derrumbe corta la escalera principal entre el piso 1 y la planta baja: solo el letrero del piso 1
            // pasa a rojo con "SALIDA BLOQUEADA"; desde los pisos de arriba la escalera sigue sirviendo para bajar hasta el piso 1
            if (k == 1)
            {
                principales.Add(escalera);
            }
            else
            {
                deEmergencia.Add(escalera);
            }
            deEmergencia.Add(Senal("SALIDA DE EMERGENCIA", new Vector3(11f, y + 2.7f, 64.75f), false, true));
            deEmergencia.Add(Senal("SALIDA", new Vector3(9.4f, y + 2.45f, 69.6f), false, false));
        }
        deEmergencia.Add(Senal("SALIDA", new Vector3(11f, 2.7f, 4.3f), true, true));          // entrada principal
        var plaza = Senal("SALIDA A LA PLAZA", new Vector3(1.2f, 2.7f, 63f), false, true);
        plaza.transform.rotation = Quaternion.Euler(0f, -90f, 0f);   // la ve quien viene por el pasillo trasero hacia la plaza
        deEmergencia.Add(plaza);
        // placas con el número de piso: en la pared de la escalera principal, junto a las puertas de vidrio,
        // y afuera junto a cada puerta de la escalera de emergencia
        var matPlaca = MaterialSimple("Mat_PlacaPiso", new Color(0.12f, 0.2f, 0.4f));
        void PlacaPiso(string texto, Vector3 p, float giro)
        {
            var go = new GameObject("Placa_" + texto.Replace(' ', '_'));
            go.transform.SetParent(contenedor, false);
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, giro, 0f));
            var fondo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(fondo.GetComponent<Collider>());
            fondo.transform.SetParent(go.transform, false);
            fondo.transform.localScale = new Vector3(1.1f, 0.45f, 0.03f);
            fondo.GetComponent<Renderer>().sharedMaterial = matPlaca;
            var t = new GameObject("Texto", typeof(RectTransform)).AddComponent<TextMeshPro>();
            t.transform.SetParent(go.transform, false);
            t.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            ((RectTransform)t.transform).sizeDelta = new Vector2(1f, 0.38f);
            t.font = TMP_Settings.defaultFontAsset;
            t.enableAutoSizing = true; t.fontSizeMin = 0.3f; t.fontSizeMax = 3f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.text = texto;
        }
        PlacaPiso("PLANTA BAJA", new Vector3(4.5f, 2f, 25.47f), 0f);
        for (int k = 1; k <= pisos; k++)
        {
            float y = nivelPiso(k);
            PlacaPiso("PISO " + k, new Vector3(8.35f, y + 1.9f, 25.47f), 0f);           // la ve quien sube por la escalera
            PlacaPiso("PISO " + k, new Vector3(10.9f, y + 1.7f, 70.0f), 180f);         // escalera de emergencia, junto a la puerta
        }

        // placa del laboratorio (piso 4, primera aula del lado este)
        {
            var placa = new GameObject("Placa_laboratorio", typeof(RectTransform)).AddComponent<TextMeshPro>();
            placa.transform.SetParent(contenedor, false);
            placa.transform.SetPositionAndRotation(new Vector3(12.85f, nivelPiso(4) + 2.35f, 34f), Quaternion.Euler(0f, 90f, 0f));
            ((RectTransform)placa.transform).sizeDelta = new Vector2(1.6f, 0.3f);
            placa.font = TMP_Settings.defaultFontAsset;
            placa.enableAutoSizing = true; placa.fontSizeMin = 0.3f; placa.fontSizeMax = 2f;
            placa.alignment = TextAlignmentOptions.Center;
            placa.color = new Color(0.1f, 0.2f, 0.45f);
            placa.text = "LABORATORIO DE COMPUTACIÓN";
        }

        // corte de luz: todas las luces del edificio menos las de emergencia, el sol y las del fuego
        var corte = contenedor.gameObject.AddComponent<CorteLuces>();
        var normales = Object.FindObjectsByType<Light>(FindObjectsInactive.Include)
            .Where(l => l.type != LightType.Directional && !lucesEmergencia.Contains(l) && l.GetComponentInParent<Fuego>(true) == null && l.transform.root.name != "Jugador")
            .ToArray();
        var focosTecho = Object.FindObjectsByType<MeshRenderer>()
            .Where(r => r.sharedMaterial != null && r.sharedMaterial.name == "Mat_Foco").ToArray();
        so = new SerializedObject(corte);
        var ln = so.FindProperty("lucesNormales"); ln.arraySize = normales.Length;
        for (int i = 0; i < normales.Length; i++) ln.GetArrayElementAtIndex(i).objectReferenceValue = normales[i];
        var lr = so.FindProperty("focos"); lr.arraySize = focosTecho.Length;
        for (int i = 0; i < focosTecho.Length; i++) lr.GetArrayElementAtIndex(i).objectReferenceValue = focosTecho[i];
        so.FindProperty("focoApagado").objectReferenceValue = MaterialSimple("Mat_FocoApagado", new Color(0.35f, 0.35f, 0.37f));
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("FICCT: corte de luz con " + normales.Length + " luces y " + focosTecho.Length + " focos");

        // guion del incendio
        var secuencia = contenedor.gameObject.AddComponent<SecuenciaEmergencia>();
        Asignar(secuencia, "gestor", gestor);
        Asignar(secuencia, "fuego", propagacion);
        Asignar(secuencia, "humo", humoAmbiente);
        Asignar(secuencia, "derrumbe", componenteBloqueo);
        var aviso = Texto(hud, "Aviso", new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1500f, 140f), 40, TextAlignmentOptions.Center);
        aviso.color = new Color(1f, 0.85f, 0.2f);
        aviso.text = "";
        aviso.transform.SetSiblingIndex(hud.Find("Panel").GetSiblingIndex());
        Asignar(secuencia, "aviso", aviso);
        so = new SerializedObject(secuencia);
        var sp = so.FindProperty("senalesRutaPrincipal"); sp.arraySize = principales.Count;
        for (int i = 0; i < principales.Count; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = principales[i];
        var se = so.FindProperty("senalesEmergencia"); se.arraySize = deEmergencia.Count;
        for (int i = 0; i < deEmergencia.Count; i++) se.GetArrayElementAtIndex(i).objectReferenceValue = deEmergencia[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(Evento(gestor), corte.Cortar);
        UnityEventTools.AddPersistentListener(Evento(gestor), secuencia.SenalesEnEmergencia);

        // extintor en la pared este del pasillo del piso 2, frente al pulsador
        var matRojo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Alarma.mat");
        var matNegro = MaterialSimple("Mat_ExtintorNegro", new Color(0.08f, 0.08f, 0.08f));
        var extintor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        extintor.name = "Extintor";
        extintor.layer = CapaInteractuable;
        extintor.transform.SetParent(contenedor, false);
        extintor.transform.position = new Vector3(12.72f, y2 + 0.85f, 29f);
        extintor.transform.localScale = new Vector3(0.18f, 0.28f, 0.18f);
        extintor.GetComponent<Renderer>().sharedMaterial = matRojo;
        var boquilla = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(boquilla.GetComponent<Collider>());
        boquilla.transform.SetParent(extintor.transform, false);
        boquilla.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        boquilla.transform.localScale = new Vector3(0.5f, 0.3f, 0.5f);
        boquilla.GetComponent<Renderer>().sharedMaterial = matNegro;
        var componenteExtintor = extintor.AddComponent<Extintor>();
        so = new SerializedObject(componenteExtintor);
        so.FindProperty("textoIndicacion").stringValue = "E: Recoger extintor";
        so.ApplyModifiedPropertiesWithoutUndo();

        // extintor en la mano (hijo de la cámara) con el chorro de partículas
        var enMano = new GameObject("Extintor_en_mano");
        enMano.transform.SetParent(camara.transform, false);
        enMano.transform.localPosition = new Vector3(0.32f, -0.38f, 0.55f);
        var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
        cuerpo.transform.SetParent(enMano.transform, false);
        cuerpo.transform.localScale = new Vector3(0.14f, 0.22f, 0.14f);
        cuerpo.GetComponent<Renderer>().sharedMaterial = matRojo;
        var manguera = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(manguera.GetComponent<Collider>());
        manguera.transform.SetParent(enMano.transform, false);
        manguera.transform.localPosition = new Vector3(-0.04f, 0.2f, 0.18f);
        manguera.transform.localScale = new Vector3(0.04f, 0.04f, 0.3f);
        manguera.GetComponent<Renderer>().sharedMaterial = matNegro;
        var chorroGo = new GameObject("Chorro");
        chorroGo.transform.SetParent(enMano.transform, false);
        chorroGo.transform.localPosition = new Vector3(-0.04f, 0.2f, 0.34f);
        var chorro = chorroGo.AddComponent<ParticleSystem>();
        chorro.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var principal = chorro.main;
        principal.playOnAwake = false;
        principal.loop = true;
        principal.startLifetime = 0.55f;
        principal.startSpeed = 14f;
        principal.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        principal.startColor = new Color(1f, 1f, 1f, 0.6f);
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.maxParticles = 800;
        var emision = chorro.emission; emision.rateOverTime = 260f;
        var forma = chorro.shape; forma.shapeType = ParticleSystemShapeType.Cone; forma.angle = 13f; forma.radius = 0.02f;
        var tam = chorro.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.5f));
        var colorVida = chorro.colorOverLifetime; colorVida.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
        colorVida.color = grad;
        chorroGo.GetComponent<ParticleSystemRenderer>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");

        var textoExtintor = Texto(hud, "Extintor", new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(520f, 50f), 26, TextAlignmentOptions.BottomRight, new Vector2(1f, 0f));
        textoExtintor.transform.SetSiblingIndex(hud.Find("Panel").GetSiblingIndex());   // debajo del panel de resultados
        var uso = jugador.AddComponent<UsoExtintor>();
        Asignar(uso, "camara", camara);
        Asignar(uso, "accionUsar", Accion("Player/Attack"));
        Asignar(uso, "modeloEnMano", enMano);
        Asignar(uso, "chorro", chorro);
        Asignar(uso, "texto", textoExtintor);
        so = new SerializedObject(uso);
        so.FindProperty("paredes").intValue = (1 << 0) | (1 << 6);
        so.ApplyModifiedPropertiesWithoutUndo();
        Asignar(componenteExtintor, "uso", uso);
        enMano.SetActive(false);   // aparece al recoger el extintor
    }

    // Flecha amarilla que apunta hacia abajo: pirámide de cuatro caras más un mástil
    static Transform FlechaAyuda(Transform persona, float altura)
    {
        string rutaMalla = "Assets/Materiales/FICCT/Malla_Flecha.asset";
        var malla = AssetDatabase.LoadAssetAtPath<Mesh>(rutaMalla);
        if (malla == null)
        {
            var punta = new Vector3(0f, 0f, 0f);
            float r = 0.32f, h = 0.5f;
            Vector3[] b = { new Vector3(-r, h, -r), new Vector3(r, h, -r), new Vector3(r, h, r), new Vector3(-r, h, r) };
            var v = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 4; i++)
            {
                int k = v.Count;
                v.Add(punta); v.Add(b[(i + 1) % 4]); v.Add(b[i]);
                t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
            int c = v.Count;
            v.AddRange(b);
            t.AddRange(new[] { c, c + 1, c + 2, c, c + 2, c + 3 });
            malla = new Mesh { name = "Flecha" };
            malla.SetVertices(v);
            malla.SetTriangles(t, 0);
            malla.RecalculateNormals();
            malla.RecalculateBounds();
            AssetDatabase.CreateAsset(malla, rutaMalla);
        }
        string rutaMat = "Assets/Materiales/FICCT/Mat_FlechaAyuda.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
        if (mat == null)
        {
            mat = new Material(Shader.Find("FICCT/FlechaEncima"));
            AssetDatabase.CreateAsset(mat, rutaMat);
        }
        mat.shader = Shader.Find("FICCT/FlechaEncima");   // se dibuja encima de las paredes
        mat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.05f));

        var flecha = new GameObject("Flecha_ayuda").transform;
        flecha.SetParent(persona, false);
        flecha.localPosition = Vector3.up * altura;
        var cabeza = new GameObject("Punta", typeof(MeshFilter), typeof(MeshRenderer));
        cabeza.transform.SetParent(flecha, false);
        cabeza.GetComponent<MeshFilter>().sharedMesh = malla;
        cabeza.GetComponent<MeshRenderer>().sharedMaterial = mat;
        var mastil = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(mastil.GetComponent<Collider>());
        mastil.name = "Mastil";
        mastil.transform.SetParent(flecha, false);
        mastil.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        mastil.transform.localScale = new Vector3(0.16f, 0.5f, 0.16f);
        mastil.GetComponent<Renderer>().sharedMaterial = mat;
        foreach (var rend in flecha.GetComponentsInChildren<Renderer>())
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return flecha;
    }

    static Material MaterialSimple(string nombre, Color color)
    {
        string ruta = "Assets/Materiales/FICCT/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        return m;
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
            if (tipo != PersonaFICCT.Tipo.Normal)
            {
                // cartel sobre la cabeza para encontrarla
                var cartel = new GameObject("Cartel_ayuda", typeof(RectTransform)).AddComponent<TextMeshPro>();
                cartel.transform.SetParent(go.transform, false);
                cartel.transform.localPosition = Vector3.up * (tipo == PersonaFICCT.Tipo.Herida ? 1.2f : 2.15f);
                ((RectTransform)cartel.transform).sizeDelta = new Vector2(2f, 0.4f);
                cartel.font = TMP_Settings.defaultFontAsset;
                cartel.fontSize = 3f;
                cartel.alignment = TextAlignmentOptions.Center;
                cartel.color = new Color(1f, 0.85f, 0.1f);
                cartel.outlineWidth = 0.2f; cartel.outlineColor = Color.black;
                cartel.text = tipo == PersonaFICCT.Tipo.Herida ? "¡AYUDA!" : "¿Por dónde salgo?";
                cartel.gameObject.SetActive(false);
                so.FindProperty("cartelAyuda").objectReferenceValue = cartel.gameObject;
                var flecha = FlechaAyuda(go.transform, cartel.transform.localPosition.y + 0.45f);
                flecha.gameObject.SetActive(false);
                so.FindProperty("flechaAyuda").objectReferenceValue = flecha;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 22 personas: PB 4, piso 1 5, piso 2 5, piso 3 4, piso 4 4 (con 3 heridas y 1 desorientada)
        for (int i = 0; i < 4; i++) Crear(0, PersonaFICCT.Tipo.Normal);
        for (int i = 0; i < 3; i++) Crear(1, PersonaFICCT.Tipo.Normal);
        Crear(1, PersonaFICCT.Tipo.Desorientada, new Vector3(11f, nivelPiso(1), 12.6f));   // en la puerta de vidrio de la terraza, del lado de afuera
        Crear(1, PersonaFICCT.Tipo.Herida, new Vector3(17.5f, nivelPiso(1), 33f));
        for (int i = 0; i < 3; i++) Crear(2, PersonaFICCT.Tipo.Normal);
        Crear(2, PersonaFICCT.Tipo.Herida, new Vector3(5.5f, nivelPiso(2), 32f));
        Crear(2, PersonaFICCT.Tipo.Herida, new Vector3(17.5f, nivelPiso(2), 41f));   // segunda aula del lado este, a mitad del pasillo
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
        Probar(lugares, destino.position, ruta, "");

        // con el derrumbe: se hornea un NavMesh temporal con los escombros (sin guardar) y se repite la prueba
        var escombros = GameObject.Find("Derrumbe_escalera_principal").transform.Find("Escombros").gameObject;
        escombros.SetActive(true);
        // y con todos los fuegos encendidos a su tamaño final (menos el de la puerta del aula, que el jugador apaga):
        // una caja del tamaño de su NavMeshObstacle, para ver que ningún fuego corta un pasillo
        foreach (var f in Object.FindObjectsByType<Fuego>(FindObjectsSortMode.None))
        {
            if (f.name == "Fuego_puerta_aula_piso2") { f.gameObject.SetActive(false); continue; }   // ya apagado
            float s = new SerializedObject(f).FindProperty("escalaFinal").floatValue;
            var caja = new GameObject("Prueba_" + f.name).AddComponent<BoxCollider>();
            caja.transform.position = f.transform.position + Vector3.up * 0.75f * s;
            caja.size = new Vector3(1.2f * s, 1.5f * s, 1.2f * s);
        }
        Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>().BuildNavMesh();
        var conHeridos = new System.Collections.Generic.List<(string, Vector3)>(lugares)
        {
            ("Herida aula piso2", new Vector3(5.8f, 8.3f, 32f)), ("Herida aula este piso2", new Vector3(17.5f, 8.3f, 41f)),
            ("Herida aula piso1", new Vector3(17.5f, 4.3f, 33f)), ("Atrapada terraza piso1", new Vector3(11f, 4.3f, 12.6f)),
        };
        Probar(conHeridos.ToArray(), destino.position, ruta, " (con derrumbe y fuegos)");
    }

    static void Probar((string, Vector3)[] lugares, Vector3 destino, NavMeshPath ruta, string sufijo)
    {
        foreach (var (nombre, p) in lugares)
        {
            if (!NavMesh.SamplePosition(p + Vector3.up * 0.2f, out var origen, 2f, NavMesh.AllAreas))
            {
                Debug.Log("FICCT ruta: " + nombre + " -> SIN NAVMESH en " + p);
                continue;
            }
            NavMesh.CalculatePath(origen.position, destino, NavMesh.AllAreas, ruta);
            float largo = 0f;
            for (int i = 1; i < ruta.corners.Length; i++) largo += Vector3.Distance(ruta.corners[i - 1], ruta.corners[i]);
            bool porEmergencia = ruta.corners.Any(c => c.z > 69.9f);
            Debug.Log("FICCT ruta" + sufijo + ": " + nombre + " -> " + ruta.status + ", " + largo.ToString("0") + " m" + (porEmergencia ? ", por la escalera de emergencia" : ""));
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
