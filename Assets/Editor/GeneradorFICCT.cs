using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Genera la planta baja de la FICCT a partir de las tablas de abajo.
// Si cambia el plano, se edita la tabla y se vuelve a ejecutar Tools > Generar FICCT.
// Las tablas están en metros reales (21,5 x 65 m): x = este (0 = fachada oeste), z = hacia atrás desde la entrada.
public static class GeneradorFICCT
{
    const string Escena = "Assets/Scenes/FICCT_PlantaBaja.unity";
    const float AlturaPiso = 4f;
    const float Grosor = 0.2f;
    const float AnchoEdificio = 22.5f; // ~20 m dados por el usuario, ensanchado para el pasillo y el nicho del núcleo (máx. 22,5 acordado)
    const float LargoEdificio = 65f;   // medida dada por el usuario
    const float EscalaX = 1f;
    static float X(float x) { return x; }
    static float Z(float z) { return z; }

    enum Acabado { Yeso, Concreto, Vidrio, Ventanilla, Madera, Nucleo, Persiana }

    struct Pared
    {
        public string nombre;
        public Vector2 a, b;
        public Acabado acabado;
        public Vector2[] puertas;   // (inicio en metros del plano desde el punto a, ancho real en metros)
        public Pared(string n, float ax, float az, float bx, float bz, Acabado ac = Acabado.Yeso, params Vector2[] p)
        {
            nombre = n; a = new Vector2(ax, az); b = new Vector2(bx, bz); acabado = ac; puertas = p;
        }
    }

    const Acabado V = Acabado.Vidrio;
    const Acabado C = Acabado.Concreto;
    const Acabado P = Acabado.Persiana;   // ventanales con persianas metálicas horizontales (lado de la plaza)

    // Medidas principales (metros reales)
    const float W = 9f;         // pared este de la sala de docentes / borde oeste del pasillo central
    const float H = W + 3.9f;   // borde este del pasillo central (pasillo de 3,9 m), empieza el hall
    const float G = AnchoEdificio - 4f;   // borde oeste de la galería (galería de 4 m)
    const float M = G / 2f;     // división entre las salas pareadas
    const float MC = H + 0.3f;  // división caja / cuarto (ventanilla a todo el frente del pasillo)
    const float XA = G - 3.6f;  // cara oeste del núcleo de ascensores (3,6 m de ancho, pegado a la galería)
    const float ZF = 4f;        // frente de la sala de docentes = frente de la terraza y del hall (mural de 4 m desde la entrada)
    const float ZT = 14f;       // pared de la terraza del piso 1: al final de la segunda persiana del hall
    const float ZS = ZT + 3.6f; // fin de la sala de docentes e inicio de la escalera (habitación y oficina de 3,6 m en el piso 1)
    const float ZA0 = ZS + 1.6f, ZA1 = ZA0 + 4.4f;   // núcleo de ascensores (dos ascensores en 4,4 m); delante queda la entrada de 1,4 m al pedazo en U
    const float ZC = ZA1 + 2f;  // frente de la caja hacia el pasillo (2 m de paso tras los ascensores)
    const float ZB = ZC + 3f;   // inicio de la biblioteca (caja de 3 m de fondo)
    const float ZEB0 = ZB + 8f, ZEB1 = ZEB0 + 3.4f;   // entrada de la biblioteca sobre la galería
    const float XP0 = W, XP1 = XA - 1.9f;   // pasillo central de los pisos (4 m); el núcleo queda metido 1,9 m como en la foto
    const float ZU = ZA1 + 1.6f;        // fondo del brazo trasero del pedazo en U (entrada de 1,4 m)
    const float XE = XA + 2.4f; // entradas del pedazo en U, a los lados del núcleo
    const float XD = W - 2.3f;  // frente del depósito de madera bajo la escalera (a la altura del tercer barrote)

    static readonly Pared[] Paredes =
    {
        // Fachada oeste (plaza y cancha); en el descanso de la escalera la pared es maciza (corchos)
        new Pared("Oeste_docentes",     0, ZF, 0, ZS, P),
        new Pared("Oeste_caja",         0, ZC, 0, ZB, P),
        new Pared("Oeste_biblioteca",   0, ZB, 0, 51, P),
        new Pared("Oeste_sala12",       0, 51, 0, 56),
        new Pared("Oeste_kiosko",       0, 56, 0, 61, V),
        // Fondo: pasillo trasero con salida a la plaza (8), abertura con cortina metálica
        new Pared("Fondo",              0, 65, AnchoEdificio, 65, Acabado.Yeso, new Vector2(9f, 4f)),   // paso al vestíbulo de los cuartos traseros
        // Kiosko (10 y 11): todo vidrio; 10 con puerta grande al pasillo trasero, 11 con puerta a la galería
        new Pared("Kiosko10_fondo",     0, 61, M, 61, V, new Vector2(2.1f, 2f)),
        new Pared("Kiosko11_fondo",     M, 61, G, 61, V),
        new Pared("Kiosko_division",    M, 56, M, 61, V),
        new Pared("Kiosko11_galeria",   G, 56, G, 61, V, new Vector2(1.5f, 2f)),   // puerta corrediza de vidrio, igual que la del kiosko
        // Salas 12 y 13 (puerta de madera 10 -> 12, puerta de madera 13 -> galería)
        new Pared("Kiosko_sala12_13",   0, 56, G, 56, Acabado.Yeso, new Vector2(3.6f, 0.9f)),
        new Pared("Sala12_13_division", M, 51, M, 56),
        new Pared("Sala13_galeria",     G, 51, G, 56, Acabado.Yeso, new Vector2(2f, 0.9f)),
        new Pared("Sala12_13_biblio",   0, 51, G, 51),
        // Biblioteca (14), puerta doble a la galería
        new Pared("Biblioteca_caja",    0, ZB, G, ZB),
        // Caja (2): frente recto; puerta junto a la ventanilla, frente al pasillo. Cuarto (3) al lado.
        // Pared lisa en línea con la ventanilla; puerta del cuarto pequeño pegada a la madera
        new Pared("Caja_escalera",      0, ZC, W, ZC, Acabado.Yeso, new Vector2(XD + 0.25f, 0.9f)),
        new Pared("Caja_esquina",       W, ZC, W + 0.2f, ZC),
        new Pared("Caja_ventanilla",    W + 0.2f, ZC, MC, ZC, Acabado.Ventanilla),
        new Pared("Cuartito_caja",      W, ZC, W, ZB),
        // Depósito de madera bajo el tramo 2 (desde el tercer barrote hacia el oeste; detrás del pilar queda vacío)
        new Pared("Caja_cuarto",        MC, ZC, MC, ZB, Acabado.Yeso, new Vector2(1.9f, 0.9f)),   // a la caja se entra por el cuarto de la galería
        new Pared("Cuarto_frente",      MC, ZC, G, ZC),
        new Pared("Cuarto_este",        G, ZC, G, ZB, Acabado.Yeso, new Vector2(1f, 0.9f)),
        // Sala de docentes (6): dos puertas, junto a la entrada y al pie de la escalera
        new Pared("Docentes_frente",    0, ZF, W, ZF),
        new Pared("Docentes_pasillo",   W, ZF, W, ZS, Acabado.Yeso, new Vector2(0.9f, 0.9f)),
        new Pared("Escalera_docentes",  0, ZS, W, ZS, Acabado.Yeso, new Vector2(W - 1.2f, 0.9f)),
        // Núcleo gris de los dos ascensores (5)
        new Pared("Ascensor_oeste",     XA, ZA0, XA, ZA1, Acabado.Nucleo),
        new Pared("Ascensor_frente",    XA, ZA0, G, ZA0, Acabado.Nucleo),
        new Pared("Ascensor_este",      G, ZA0, G, ZA1, Acabado.Nucleo),
        new Pared("Ascensor_fondo",     XA, ZA1, G, ZA1, Acabado.Nucleo),
    };

    // Pilares grises de doble altura en el pórtico: x, z (plano), lado
    static readonly Vector3[] Pilares =
    {
        new Vector3(W, 0.6f, 0.7f),
        new Vector3(H, 0.6f, 0.7f),
    };

    static Material matYeso, matConcreto, matVidrio, matBaldosa, matPavimento, matGranito, matMadera, matMetal, matCorcho, matLadrillo, matAlfombra, matMuralIzq, matMuralDer, matNucleo, matAscensor, matFoco, matSilla, matCortina, matMesa, matPizarra, matRojo, matCeramica, matTejado, matNaranja, matNegro;
    const float AlturaPuerta = 2.1f;

    [MenuItem("Tools/Generar FICCT")]
    public static void Generar()
    {
        mallas.Clear();
        CrearMateriales();

        Scene escena = EditorSceneManager.OpenScene("Assets/Scenes/Escenario.unity", OpenSceneMode.Single);
        var viejo = GameObject.Find("Edificio");
        if (viejo != null) Object.DestroyImmediate(viejo);

        // La emergencia del docente queda apagada hasta armar la propia.
        // (LlamasEnVista se queda: SaludJugador la usa cuando el jugador se quema)
        foreach (var n in new[] { "Emergencia", "GestorEmergencia", "LucesAlarma", "HumoAmbiente" })
        {
            var go = GameObject.Find(n);
            if (go != null) go.SetActive(false);
        }
        RenderSettings.fog = false;

        var raiz = new GameObject("FICCT_PlantaBaja");
        Caja(raiz.transform, "Piso", new Vector3(AnchoEdificio / 2f, -0.1f, LargoEdificio / 2f),
             new Vector3(AnchoEdificio, 0.2f, LargoEdificio), matBaldosa, 1.2f);
        Caja(raiz.transform, "Suelo_exterior", new Vector3(AnchoEdificio / 2f, -0.25f, LargoEdificio / 2f),
             new Vector3(AnchoEdificio + 80f, 0.3f, LargoEdificio + 80f), matPavimento, 3f);

        foreach (var p in Paredes) ConstruirPared(raiz.transform, p);
        foreach (var v in Pilares)
            Caja(raiz.transform, "Pilar", new Vector3(X(v.x), AlturaPiso, Z(v.y)),
                 new Vector3(v.z, AlturaPiso * 2f, v.z), matConcreto, 2f);

        Escalera(raiz.transform, 0);
        // la caja de escalera sobresale hacia la plaza desde planta baja; su piso es el descanso
        Saliente(raiz.transform, 0f, -1f, ZS, ZC, NivelPiso(1) / 2f, NivelPiso(1) + (NivelPiso(2) - NivelPiso(1)) / 2f - 0.3f, false, false, 0f);
        Nucleo(raiz.transform, 0);
        Detalles(raiz.transform);

        // Los pisos superiores van fuera de la raíz para que el NavMesh de planta baja no los tome como suelo.
        var techos = new GameObject("Techos");
        PisosSuperioresConstruir(techos.transform);

        // Barandas del piso 1 en el borde delantero de la losa (sobre el pórtico)
        float yPiso1 = AlturaPiso + 0.3f;
        // Frente recto de la terraza, a plomo con la pared de la sala de docentes
        Baranda(techos.transform, new Vector2(0f, ZF), new Vector2(AnchoEdificio, ZF), yPiso1);
        // Piso 1: dos habitaciones de 2,5 m entre la terraza y la escalera, a cada lado del pasillo central, con puerta de vidrio
        {
            var hab = new GameObject("Piso1_habitaciones").transform;
            hab.SetParent(techos.transform, false);
            float y0 = yPiso1, y1 = 2f * AlturaPiso, prof = ZS - ZT;
            MuroVidrio(hab, new Vector2(XP0, ZT), new Vector2(XP0, ZS), y0, y1, (prof - 1f) / 2f, 1f);
            MuroVidrio(hab, new Vector2(XP1, ZT), new Vector2(XP1, ZS), y0, y1, (prof - 1f) / 2f, 1f);
            Caja(hab, "Pared", new Vector3((XPie + XP0) / 2f, (y0 + y1) / 2f, ZS), new Vector3(XP0 - XPie, y1 - y0, Grosor), matYeso, 2f);
            PedazoU(techos.transform, 1);
            // fachada este de la oficina (lado del estacionamiento), con la cuadrícula y ventanas
            FachadaReticula(hab, 1, AnchoEdificio - Grosor / 2f, ZT, new[] { ZS - ZT }, 1f);
            // fachada oeste de la habitación
            FachadaReticula(hab, 1, Grosor / 2f, ZT, new[] { ZS - ZT }, -1f);
        }
        Aulas(techos.transform, 1, true);
        // frente de los pisos 2 y 3 (iguales); la escalera de madera solo sube del 2 al 3
        FrentePiso(techos.transform, 2, true);
        FrentePiso(techos.transform, 3, false);
        Auditorio(techos.transform);
        for (int k = 1; k <= PisosSuperiores; k++) BanosPiso(techos.transform, k);   // los baños se repiten en todos los pisos
        EscaleraEmergencia(techos.transform);
        // Pisos 2 a 4: tres aulas por lado, sin zona de descanso
        for (int k = 2; k <= PisosSuperiores; k++) Aulas(techos.transform, k, false);
        // El pedazo en U junto a los ascensores se repite en los pisos 2, 3 y 4
        for (int k = 2; k <= PisosSuperiores; k++) PedazoU(techos.transform, k);
        // Barandas a los lados de la terraza, hasta la pared del piso 1
        Baranda(techos.transform, new Vector2(0f, ZF), new Vector2(0f, ZT), yPiso1, new Vector2(0.25f, 0f));
        Baranda(techos.transform, new Vector2(AnchoEdificio, ZF), new Vector2(AnchoEdificio, ZT), yPiso1, new Vector2(-0.25f, 0f));
        // Pared de la terraza en la segunda persiana, con puerta de vidrio al medio (a la altura de la entrada principal)
        {
            var pared = new GameObject("Terraza_pared").transform;
            pared.SetParent(techos.transform, false);
            float y0 = yPiso1, y1 = 2f * AlturaPiso, alto = y1 - y0, xp = (XP0 + XP1) / 2f, anchoPuerta = 3.4f;
            float xa = xp - anchoPuerta / 2f, xb = xp + anchoPuerta / 2f;
            Caja(pared, "Pared", new Vector3(xa / 2f, (y0 + y1) / 2f, ZT), new Vector3(xa, alto, Grosor), matYeso, 2f);
            Caja(pared, "Pared", new Vector3((xb + AnchoEdificio) / 2f, (y0 + y1) / 2f, ZT), new Vector3(AnchoEdificio - xb, alto, Grosor), matYeso, 2f);
            Caja(pared, "Dintel", new Vector3(xp, (y0 + AlturaPuerta + y1) / 2f, ZT), new Vector3(anchoPuerta, y1 - y0 - AlturaPuerta, Grosor), matYeso, 2f);
            // cuatro paños de vidrio con marco de aluminio (sin colisionador para poder pasar)
            for (int i = 0; i < 4; i++)
            {
                float xc = xa + anchoPuerta * (i + 0.5f) / 4f;
                Caja(pared, "Puerta_vidrio", new Vector3(xc, y0 + AlturaPuerta / 2f, ZT), new Vector3(anchoPuerta / 4f - 0.06f, AlturaPuerta - 0.06f, 0.02f), matVidrio, 0f, false);
            }
            for (int i = 0; i <= 4; i++)
                Caja(pared, "Marco", new Vector3(xa + anchoPuerta * i / 4f, y0 + AlturaPuerta / 2f, ZT), new Vector3(0.05f, AlturaPuerta, 0.06f), matMetal, 1f, false);
            Caja(pared, "Marco", new Vector3(xp, y0 + AlturaPuerta, ZT), new Vector3(anchoPuerta, 0.05f, 0.06f), matMetal, 1f, false);
        }

        // NavMesh de todo el edificio (planta baja, pisos, escaleras y exterior), a partir de los colisionadores:
        // lo que el jugador no puede atravesar tampoco lo atraviesan las personas. El jugador no cuenta.
        var superficie = raiz.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.All;
        superficie.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        superficie.layerMask = ~((1 << 5) | (1 << 7));
        superficie.BuildNavMesh();

        var jugador = GameObject.Find("Jugador");
        if (jugador != null)
        {
            var cc = jugador.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            // el simulacro empieza dentro del edificio: pasillo de aulas del piso 2, recién pasadas las puertas de vidrio
            jugador.transform.position = new Vector3((XP0 + XP1) / 2f, NivelPiso(2) + 0.1f, ZC + 1.5f);
            jugador.transform.rotation = Quaternion.identity;
            if (cc != null) cc.enabled = true;
        }

        // El límite del docente era de 30 x 20 m; se amplía a todo el edificio y su entorno.
        var limite = Object.FindFirstObjectByType<LimiteEscenario>();
        if (limite != null)
        {
            var so = new SerializedObject(limite);
            so.FindProperty("limites").boundsValue = new Bounds(
                new Vector3(AnchoEdificio / 2f, 10f, LargoEdificio / 2f),
                new Vector3(AnchoEdificio + 80f, 40f, LargoEdificio + 80f));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Piezas del simulacro (después del NavMesh: sus triggers no deben recortarlo)
        MontarSimulacion.Montar(LargoEdificio, AnchoEdificio, NivelPiso, PisosSuperiores);

        // Guardar como escena nueva (Escenario.unity del docente queda intacto) y persistir el NavMesh.
        EditorSceneManager.SaveScene(escena, Escena);
        string carpeta = "Assets/Scenes/FICCT_PlantaBaja";
        if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder("Assets/Scenes", "FICCT_PlantaBaja");
        string rutaNav = carpeta + "/NavMesh.asset";
        AssetDatabase.DeleteAsset(rutaNav);
        AssetDatabase.CreateAsset(superficie.navMeshData, rutaNav);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("FICCT: planta baja generada en " + Escena);
    }

    // Escalera de madera del frente del piso 2 al piso 3 (entre los pasillos x 9..13)
    const float ZM0 = 9f, ZM1 = 12.9f;
    const float ZFondo = 56f;   // donde terminan las tres aulas iguales y empieza el aula chica del fondo
    const float XHueco = XP0 + 2.5f;   // la escalera ocupa 2,5 m; en el piso 3 queda un paso de 1,5 m (un tramo de baranda) junto a la pared este

    // Frente de los pisos 2 y 3 (0 a 17,6 m): tres habitaciones en línea a la izquierda, dos a la derecha,
    // una al centro del frente con un pasillito, y al medio la escalera de madera
    static void FrentePiso(Transform padre, int k, bool escalera)
    {
        var raiz = new GameObject("Piso" + k + "_frente").transform;
        raiz.SetParent(padre, false);
        float yw = k * AlturaPiso, y1 = (k + 1) * AlturaPiso, y0 = NivelPiso(k), base0 = y0 - yw;
        float hp = base0 + AlturaPuerta;
        const float ZAB = 12.1f, ZBC = 5.9f, ZPas = 3.4f, ZCen = 6.9f, ZE = 15.4f, XPas = 10.5f;
        Vector4 Puerta(float t, float w) => new Vector4(t, w, 0f, hp);
        void Muro(float ax, float az, float bx, float bz, params Vector4[] h) =>
            MuroHuecos(raiz, new Vector2(ax, az), new Vector2(bx, bz), yw, y1, h);

        // pared en línea de las tres habitaciones de la izquierda (C, B, A) y pared de las de la derecha (E, D)
        Muro(XP0, 0f, XP0, ZS, Puerta(4.2f, 1f), Puerta(7.8f, 1f), Puerta(13.5f, 1.4f));
        PuertaMadera(raiz, new Vector2(XP0, 0f), new Vector2(XP0, ZS), 4.2f, 1f, y0);
        PuertaMadera(raiz, new Vector2(XP0, 0f), new Vector2(XP0, ZS), 7.8f, 1f, y0);
        PuertaVidrioSimple(raiz, new Vector2(XP0, 0f), new Vector2(XP0, ZS), 13.5f, 1.4f, y0);
        Muro(XP1, 0f, XP1, ZS, Puerta(7.8f, 1f), Puerta(13.5f, 1.4f));
        PuertaMadera(raiz, new Vector2(XP1, 0f), new Vector2(XP1, ZS), 7.8f, 1f, y0);
        PuertaVidrioSimple(raiz, new Vector2(XP1, 0f), new Vector2(XP1, ZS), 13.5f, 1.4f, y0);
        // divisiones entre habitaciones
        Muro(0f, ZAB, XP0, ZAB);
        Muro(0f, ZBC, XP0, ZBC);
        Muro(XP1, 11.1f, AnchoEdificio, 11.1f);   // división D / E (el lado derecho no cambia)
        // pasillito hacia el frente, con la puerta de la habitación C a un lado; al fondo la habitación del frente
        Muro(XP0, ZPas, XPas, ZPas);
        Muro(XPas, ZPas, XPas, ZCen);
        Muro(XPas, ZCen, XP1, ZCen);
        // frente de vidrio de todo el ancho para entrar a la zona de la escalera de madera
        Muro(XP0, ZE, XP1, ZE, Puerta(0f, XP1 - XP0));
        for (int i = 0; i < 4; i++)
        {
            float xc = XP0 + (XP1 - XP0) * (i + 0.5f) / 4f;
            Caja(raiz, "Puerta_vidrio", new Vector3(xc, y0 + AlturaPuerta / 2f, ZE), new Vector3((XP1 - XP0) / 4f - 0.06f, AlturaPuerta - 0.06f, 0.02f), matVidrio, 0f, false);
        }
        for (int i = 0; i <= 4; i++)
            Caja(raiz, "Marco", new Vector3(XP0 + (XP1 - XP0) * i / 4f, y0 + AlturaPuerta / 2f, ZE), new Vector3(0.05f, AlturaPuerta, 0.06f), matMetal, 1f, false);
        Caja(raiz, "Marco", new Vector3((XP0 + XP1) / 2f, y0 + AlturaPuerta, ZE), new Vector3(XP1 - XP0, 0.05f, 0.06f), matMetal, 1f, false);
        // fachadas con sus ventanas
        float g = Grosor / 2f;
        // lado de la plaza: la misma cuadrícula que las aulas, una ventana por habitación
        FachadaReticula(raiz, k, g, 0f, new[] { ZBC, ZAB - ZBC, ZS - ZAB }, -1f);
        // lado del estacionamiento: la misma cuadrícula, una ventana por habitación
        // en la esquina del frente no hay ventanas (sigue el mural); después, una ventana sobre cada tramo de la rejilla de abajo
        Caja(raiz, "Pared", new Vector3(AnchoEdificio - g, (yw + y1) / 2f, ZF / 2f), new Vector3(Grosor, y1 - yw, ZF), matYeso, 2f);
        FachadaReticula(raiz, k, AnchoEdificio - g, ZF, new[] { 5f, 5f, ZS - ZT }, 1f, 1);
        Fachada2(raiz, new Vector2(0f, g), new Vector2(AnchoEdificio, g), yw, y1, base0,
                 new Vector4(1f, 4.8f, 0.9f, 3.3f), new Vector4((XP0 + XP1) / 2f - 0.8f, 1.6f, 1.6f, 2.8f), new Vector4(15.6f, 5.3f, 0.9f, 3.3f));

        // pared norte de la habitación A, entre la caja de escalera principal y el pasillo
        Caja(raiz, "Pared", new Vector3((XPie + XP0) / 2f, (yw + y1) / 2f, ZS), new Vector3(XP0 - XPie, y1 - yw, Grosor), matYeso, 2f);
        // las habitaciones del frente son oficinas (la puerta da al pasillo; escritorios junto a la ventana)
        Oficina(raiz, y0, true, ZAB, ZS, false, true);    // A
        Oficina(raiz, y0, true, ZBC, ZAB, false, true);   // B
        Oficina(raiz, y0, true, 0f, ZBC, false, false);   // C
        Oficina(raiz, y0, false, 11.1f, ZS, false, true); // D
        Oficina(raiz, y0, false, 0f, 11.1f, true, false); // E (grande, con mesa de reuniones)
        if (!escalera) return;

        // escalera en U de peldaños de madera volados sobre una viga central de acero (sin contrahuellas),
        // con barandas a los lados: sube por la mitad izquierda, descanso al fondo y sigue por la derecha hasta el piso 3
        const int n = 12;
        float xa = XP0 + 0.15f, xb = XHueco - 0.1f, xm = (xa + xb) / 2f;
        float ch = (NivelPiso(k + 1) - y0) / (2 * n), huella = (ZM1 - ZM0 - 1.2f) / n, zDesc = ZM0 + n * huella;
        float run = n * huella, rise = n * ch, largo = Mathf.Sqrt(run * run + rise * rise), ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        float yDesc = y0 + rise;
        for (int i = 0; i < n; i++)
        {
            float t1 = y0 + (i + 1) * ch, t2 = yDesc + (i + 1) * ch;
            Caja(raiz, "Peldano_madera", new Vector3((xa + xm) / 2f, t1 - 0.035f, ZM0 + (i + 0.5f) * huella), new Vector3(xm - xa - 0.1f, 0.07f, huella + 0.04f), matMadera, 1f);
            Caja(raiz, "Peldano_madera", new Vector3((xm + xb) / 2f, t2 - 0.035f, zDesc - (i + 0.5f) * huella), new Vector3(xb - xm - 0.1f, 0.07f, huella + 0.04f), matMadera, 1f);
        }
        // vigas de acero bajo cada tramo
        Caja(raiz, "Viga_escalera", new Vector3((xa + xm) / 2f, y0 + rise / 2f - 0.2f, ZM0 + run / 2f), new Vector3(0.25f, 0.25f, largo), matNucleo, 1f, false, Quaternion.Euler(-ang, 0f, 0f));
        Caja(raiz, "Viga_escalera", new Vector3((xm + xb) / 2f, yDesc + rise / 2f - 0.2f, zDesc - run / 2f), new Vector3(0.25f, 0.25f, largo), matNucleo, 1f, false, Quaternion.Euler(ang, 0f, 0f));
        // descanso de madera sobre dos columnas de acero
        Caja(raiz, "Descanso_madera", new Vector3((xa + xb) / 2f, yDesc - 0.06f, (zDesc + ZM1) / 2f), new Vector3(xb - xa, 0.12f, ZM1 - zDesc), matMadera, 1f);
        foreach (float xc in new[] { xa + 0.15f, xb - 0.15f })
            Caja(raiz, "Columna_descanso", new Vector3(xc, (y0 + yDesc - 0.12f) / 2f, ZM1 - 0.15f), new Vector3(0.12f, yDesc - 0.12f - y0, 0.12f), matNucleo, 1f);
        // barandas a los lados de los tramos y alrededor del descanso
        BarandaInclinada(raiz, new Vector3(xa, y0, ZM0), new Vector3(xa, yDesc, zDesc));
        BarandaInclinada(raiz, new Vector3(xm, y0, ZM0), new Vector3(xm, yDesc, zDesc));
        BarandaInclinada(raiz, new Vector3(xm, yDesc, zDesc), new Vector3(xm, NivelPiso(k + 1), ZM0));
        BarandaInclinada(raiz, new Vector3(xb, yDesc, zDesc), new Vector3(xb, NivelPiso(k + 1), ZM0));
        BarandaInclinada(raiz, new Vector3(xa, yDesc, zDesc), new Vector3(xa, yDesc, ZM1));
        BarandaInclinada(raiz, new Vector3(xb, yDesc, zDesc), new Vector3(xb, yDesc, ZM1));
        BarandaInclinada(raiz, new Vector3(xa, yDesc, ZM1), new Vector3(xb, yDesc, ZM1));
        // barandas alrededor del hueco en el piso 3
        float y3 = NivelPiso(k + 1);
        Baranda(raiz, new Vector2(XP0, ZM0), new Vector2(XP0, ZM1), y3, Vector2.zero);
        Baranda(raiz, new Vector2(XHueco, ZM0), new Vector2(XHueco, ZM1), y3, Vector2.zero);
        Baranda(raiz, new Vector2(XP0, ZM1), new Vector2(XHueco, ZM1), y3, Vector2.zero);
        Baranda(raiz, new Vector2(XP0, ZM0), new Vector2(xm, ZM0), y3, Vector2.zero);
    }

    // Baranda que sigue la pendiente de un tramo: p0 y p1 a la altura de la pisada
    static void BarandaInclinada(Transform padre, Vector3 p0, Vector3 p1)
    {
        var raiz = new GameObject("Baranda_escalera").transform;
        raiz.SetParent(padre, false);
        Vector3 d = p1 - p0;
        float largo = d.magnitude;
        var rot = Quaternion.LookRotation(d);
        Vector3 c = (p0 + p1) / 2f;
        Caja(raiz, "Pasamanos", c + Vector3.up * 0.95f, new Vector3(0.06f, 0.06f, largo), matMadera, 1f, false, rot);
        Caja(raiz, "Tubo", c + Vector3.up * 0.5f, new Vector3(0.03f, 0.03f, largo), matMetal, 1f, false, rot);
        int postes = Mathf.Max(1, Mathf.RoundToInt(largo / 1f));
        for (int i = 0; i <= postes; i++)
        {
            Vector3 p = p0 + d * (i / (float)postes);
            Caja(raiz, "Poste", p + Vector3.up * 0.475f, new Vector3(0.04f, 0.95f, 0.04f), matMetal, 1f, false);
        }
        var col = new GameObject("Colision_baranda");
        col.transform.SetParent(raiz, false);
        col.transform.position = c + Vector3.up * 0.55f;
        col.transform.rotation = rot;
        col.AddComponent<BoxCollider>().size = new Vector3(0.08f, 1.1f, largo);
    }

    const float AltoCasetaAzotea = 3f;

    // Azotea: caseta sobre la escalera principal con una puerta que sale a la azotea, y parapeto en todo el borde
    static void Azotea(Transform padre, float yAz)
    {
        float y1 = yAz + AltoCasetaAzotea, yc = (yAz - 0.3f + y1) / 2f, alto = y1 - yAz + 0.3f;
        Caja(padre, "Caseta_sur", new Vector3(W / 2f, yc, ZS), new Vector3(W, alto, Grosor), matYeso, 2f);
        Caja(padre, "Caseta_norte", new Vector3(W / 2f, yc, ZC), new Vector3(W, alto, Grosor), matYeso, 2f);
        // puerta de salida a la azotea en la cara este, frente a la llegada de la escalera
        var a = new Vector2(W, ZS); var b = new Vector2(W, ZC);
        float tp = (ZC - ZS) - 2.6f;
        MuroHuecos(padre, a, b, yAz - 0.3f, y1, new Vector4(tp, 1f, 0f, 0.3f + AlturaPuerta));
        PuertaMadera(padre, a, b, tp, 1f, yAz);
        Caja(padre, "Caseta_techo", new Vector3(W / 2f, y1 + 0.1f, (ZS + ZC) / 2f), new Vector3(W + Grosor, 0.2f, ZC - ZS + Grosor), matYeso, 2f);
        // techo plano en todo el edificio (incluido el anexo de los baños), con parapeto en el borde
        const float hp = 1.1f;
        float yp = yAz + hp / 2f, zFin = LargoEdificio + 4.75f + Grosor;
        Caja(padre, "Parapeto", new Vector3(AnchoEdificio / 2f, yp, Grosor / 2f), new Vector3(AnchoEdificio, hp, Grosor), matYeso, 2f);
        Caja(padre, "Parapeto", new Vector3(AnchoEdificio / 2f, yp, zFin - Grosor / 2f), new Vector3(AnchoEdificio, hp, Grosor), matYeso, 2f);
        Caja(padre, "Parapeto", new Vector3(AnchoEdificio - Grosor / 2f, yp, zFin / 2f), new Vector3(Grosor, hp, zFin), matYeso, 2f);
        Caja(padre, "Parapeto", new Vector3(Grosor / 2f, yp, ZS / 2f), new Vector3(Grosor, hp, ZS), matYeso, 2f);
        Caja(padre, "Parapeto", new Vector3(Grosor / 2f, yp, (ZC + zFin) / 2f), new Vector3(Grosor, hp, zFin - ZC), matYeso, 2f);
    }

    // Tejado en rampa (de una sola caída): sube desde el borde bajo zBaja hasta zAlta, junto a la azotea.
    // Visto de frente la fachada termina recta y la teja empieza arriba; de costado el tejado es un triángulo.
    static void Tejado(Transform padre, float yb, float zBaja, float zAlta)
    {
        const float Alto = 2.5f;
        float run = Mathf.Abs(zAlta - zBaja), sentido = Mathf.Sign(zAlta - zBaja);
        float ang = Mathf.Atan2(Alto, run) * Mathf.Rad2Deg, largo = Mathf.Sqrt(run * run + Alto * Alto);
        float zc = (zBaja + zAlta) / 2f, mitad = AnchoEdificio / 2f;
        Caja(padre, "Tejado", new Vector3(mitad, yb + Alto / 2f + 0.06f, zc), new Vector3(AnchoEdificio + 0.6f, 0.12f, largo), matTejado, 1f, true,
             Quaternion.Euler(-sentido * ang, 0f, 0f));
        // costados triangulares (escalonados) y muro en el lado alto, contra la azotea
        const int n = 14;
        for (int i = 0; i < n; i++)
        {
            float f = (i + 0.5f) / n, h = Alto * f, za = zBaja + sentido * run * i / n, zb2 = zBaja + sentido * run * (i + 1) / n;
            foreach (float x in new[] { Grosor / 2f, AnchoEdificio - Grosor / 2f })
                Caja(padre, "Tejado_costado", new Vector3(x, yb + h / 2f, (za + zb2) / 2f), new Vector3(Grosor, h, run / n), matYeso, 2f);
        }
        Caja(padre, "Tejado_muro_alto", new Vector3(mitad, yb + Alto / 2f, zAlta), new Vector3(AnchoEdificio, Alto, Grosor), matYeso, 2f);
        Caja(padre, "Borde_gris", new Vector3(mitad, yb + 0.15f, zBaja), new Vector3(AnchoEdificio + 0.1f, 0.3f, Grosor + 0.06f), matNaranja, 1f, false);
    }

    // Piso 4: todo el frente (0 a 17,6 m) es un auditorio, con puerta doble desde el pasillo
    static void Auditorio(Transform padre)
    {
        const int k = 4;
        var raiz = new GameObject("Piso4_auditorio").transform;
        raiz.SetParent(padre, false);
        float yw = k * AlturaPiso, y1 = (k + 1) * AlturaPiso, y0 = NivelPiso(k), base0 = y0 - yw, yc = (yw + y1) / 2f;
        // frente de vidrio de todo el ancho del pasillo, como el del inicio del pasillo: paños a los lados y puerta doble al medio
        FrenteVidrio(raiz, ZS, y0, y1, 2.4f, XPie, XP1 + 1.3f);   // dos paños más: uno a cada lado del pasillo
        // fachadas: tres ventanas grandes a cada lado, frente liso
        float g = Grosor / 2f;
        var v = new[] { new Vector4(1.5f, 3.5f, 0.9f, 3.3f), new Vector4(7f, 3.5f, 0.9f, 3.3f), new Vector4(12.5f, 3.5f, 0.9f, 3.3f) };
        FachadaReticula(raiz, k, g, 0f, new[] { ZS / 2f, ZS / 2f }, -1f);   // lado de la plaza
        Caja(raiz, "Pared", new Vector3(AnchoEdificio - g, yc, ZS / 2f), new Vector3(Grosor, y1 - yw, ZS), matYeso, 2f);   // lado del estacionamiento sin ventanas
        // frente igual que en los pisos 2 y 3: dos ventanas grandes y la pequeña al centro
        Fachada2(raiz, new Vector2(0f, g), new Vector2(AnchoEdificio, g), yw, y1, base0,
                 new Vector4(1f, 4.8f, 0.9f, 3.3f), new Vector4((XP0 + XP1) / 2f - 0.8f, 1.6f, 1.6f, 2.8f), new Vector4(15.6f, 5.3f, 0.9f, 3.3f));
        // tarima y pizarra contra la pared sin ventanas (lado del estacionamiento)
        float xT = AnchoEdificio - Grosor - 1.25f;
        Caja(raiz, "Tarima", new Vector3(xT, y0 + 0.2f, ZS / 2f), new Vector3(2.5f, 0.4f, ZS - 4f), matMadera, 1f);
        Caja(raiz, "Pizarra_marco", new Vector3(AnchoEdificio - Grosor - 0.02f, y0 + 2f, ZS / 2f), new Vector3(0.03f, 1.5f, 4.6f), matMetal, 1f, false);
        Caja(raiz, "Pizarra", new Vector3(AnchoEdificio - Grosor - 0.04f, y0 + 2f, ZS / 2f), new Vector3(0.02f, 1.4f, 4.5f), matPizarra, 1f, false);
        Mesa(raiz, new Vector3(xT, y0 + 0.4f, ZS / 2f - 2.5f), 1.2f, 0.6f, false);
        // cortinas azules en las ventanas del lado de la plaza y del frente
        for (float z = 0.8f; z < ZS - 0.4f; z += 1.4f)
            Caja(raiz, "Cortina", new Vector3(Grosor + 0.08f, y0 + 1.75f, z), new Vector3(0.05f, 3.3f, 0.45f), matCortina, 1f, false);
        for (float x = 0.8f; x < AnchoEdificio - 0.4f; x += 1.4f)
            if (x < 9.5f || x > 12.5f)
                Caja(raiz, "Cortina", new Vector3(x, y0 + 1.75f, Grosor + 0.08f), new Vector3(0.45f, 3.3f, 0.05f), matCortina, 1f, false);
        // pupitres independientes (silla con mesita) en 10 columnas, todos mirando a la pizarra
        for (int c = 0; c < 10; c++)
            for (float x = 1.6f; x < xT - 2.2f; x += 1.2f)
            {
                float z = 1.3f + c * 1.6f;
                Caja(raiz, "Pupitre_mesa", new Vector3(x + 0.45f, y0 + 0.72f, z), new Vector3(0.42f, 0.03f, 0.6f), matMesa, 1f);
                Caja(raiz, "Pupitre_pata", new Vector3(x + 0.45f, y0 + 0.36f, z), new Vector3(0.04f, 0.72f, 0.04f), matMetal, 1f, false);
                Silla(raiz, new Vector3(x, y0, z), -1f, true);
            }
    }

    // Fachada con la cuadrícula exterior (pilares verticales y fajas horizontales que sobresalen 0,6 m)
    // y ventanas casi juntas separadas por pilares delgados; cada tramo lleva ventanas de unos 3,8 m
    static void FachadaReticula(Transform raiz, int k, float x, float z0, float[] tramos, float haciaFuera, int ventanas = 0)
    {
        const float Margen = 0.8f, Pilar = 0.3f, Saliente = 0.6f, Alfeizar = 0.9f, DintelVentana = 3.3f;
        float y0 = NivelPiso(k), y1 = (k + 1) * AlturaPiso;
        float fin = z0;
        foreach (float t in tramos) fin += t;
        var a = new Vector2(x, z0); var b = new Vector2(x, fin);
        var h = new List<Vector4>();
        float xg = x + haciaFuera * (Grosor / 2f + Saliente / 2f);
        float yw0 = k * AlturaPiso, yw1 = (k + 1) * AlturaPiso;
        float s0 = 0f;
        // cuadrícula pareja: cada tramo se divide en n vanos iguales, un pilar en cada borde de vano (sin pilares dobles
        // donde se juntan dos tramos) y una ventana por vano
        float ultimoPilar = float.MinValue;
        foreach (float largo in tramos)
        {
            int n = ventanas > 0 ? ventanas : Mathf.Max(1, Mathf.RoundToInt(largo / 3.4f));
            float vano = largo / n;
            for (int i = 0; i < n; i++)
            {
                float t = s0 + i * vano + 0.25f, ancho = vano - 0.5f;
                h.Add(new Vector4(t, ancho, Alfeizar, DintelVentana));
                VentanaAula(raiz, a, b, t, ancho, y0 + Alfeizar, y0 + DintelVentana);
            }
            for (int i = 0; i <= n; i++)
            {
                float zp = z0 + s0 + i * vano;
                if (Mathf.Abs(zp - ultimoPilar) < 0.01f) continue;
                ultimoPilar = zp;
                Caja(raiz, "Fachada_pilar", new Vector3(xg, (yw0 + yw1) / 2f, zp), new Vector3(Saliente, yw1 - yw0, Pilar), matYeso, 2f);
            }
            s0 += largo;
        }
        foreach (float yf in new[] { yw0 + 0.15f, yw1 + 0.15f })
            Caja(raiz, "Fachada_faja", new Vector3(xg, yf, (z0 + fin) / 2f), new Vector3(Saliente, 0.3f, fin - z0), matYeso, 2f);
        MuroHuecos(raiz, a, b, y0, y1, h.ToArray());
    }

    // Aula como en la foto: la pizarra va al fondo, en la pared opuesta a la puerta (nunca al entrar).
    // Mirando a la pizarra: pantalla de proyección a la izquierda y pizarra a la derecha;
    // tres columnas de mesas blancas para tres, con sillas azules, mesa del docente y cortinas azules.
    static void MobiliarioAula(Transform padre, int k, bool oeste, float za, float zb, bool frenteAlto, bool laboratorio = false)
    {
        const float AnchoPuerta = 1.6f;
        var raiz = new GameObject("Aula_mobiliario").transform;
        raiz.SetParent(padre, false);
        float y0 = NivelPiso(k);
        float xFach = oeste ? Grosor : AnchoEdificio - Grosor;        // cara interior de la fachada
        float xPas = oeste ? XP0 - Grosor / 2f : XP1 + Grosor / 2f;   // cara interior del pasillo
        float zFrente = frenteAlto ? zb - Grosor / 2f : za + Grosor / 2f;  // pared de la pizarra
        float sz = frenteAlto ? -1f : 1f;                                  // del frente hacia atrás
        float sx = oeste ? 1f : -1f;                                  // de la fachada hacia el pasillo
        float ancho = Mathf.Abs(xPas - xFach), largo = zb - za - Grosor;
        Vector3 P(float u, float y, float v) => new Vector3(xFach + sx * u, y0 + y, zFrente + sz * v);   // u: desde la fachada, v: desde el frente

        // pantalla de proyección (izquierda) y pizarra blanca (derecha)
        // a la derecha de quien mira la pizarra: mirando hacia +z la derecha es +x
        bool derechaLejos = sx == -sz;
        float uPiz = ancho * (derechaLejos ? 0.7f : 0.3f), uPan = ancho - uPiz;
        Caja(raiz, "Pantalla", P(uPan, 1.75f, 0.02f), new Vector3(2.0f, 1.5f, 0.02f), matPizarra, 1f, false);
        Caja(raiz, "Pizarra_marco", P(uPiz, 1.55f, 0.02f), new Vector3(3.1f, 1.3f, 0.03f), matMetal, 1f, false);
        Caja(raiz, "Pizarra", P(uPiz, 1.55f, 0.04f), new Vector3(3.0f, 1.2f, 0.02f), matPizarra, 1f, false);
        Caja(raiz, "Pizarra_bandeja", P(uPiz, 0.93f, 0.08f), new Vector3(3.0f, 0.03f, 0.08f), matMetal, 1f, false);
        // mesa del docente
        Mesa(raiz, P(ancho * 0.55f, 0f, 1.5f), 1.2f, 0.6f, false);

        // tres columnas de mesas para tres
        const float AnchoMesa = 1.8f, FondoMesa = 0.5f, Paso = 1.2f;
        // columnas de los lados pegadas a las paredes, así quedan dos pasillos anchos entre columnas;
        // en la columna del lado del pasillo se quitan las mesas que tapan la entrada (puerta al fondo del aula)
        float pasillo = (ancho - 3f * AnchoMesa - 0.1f) / 2f;
        int filas = Mathf.FloorToInt((largo - 2.8f - 0.9f) / Paso) + 1;
        float vPuerta = largo - (AnchoPuerta + 0.4f) - 0.4f;   // desde aquí empieza el nicho de la puerta
        for (int c = 0; c < 3; c++)
            for (int f = 0; f < filas; f++)
            {
                float u = 0.05f + AnchoMesa / 2f + c * (AnchoMesa + pasillo), v = 2.8f + f * Paso;
                if (c == 2 && v + 0.8f > vPuerta) continue;
                Mesa(raiz, P(u, 0f, v), AnchoMesa, FondoMesa, true);
                for (int a = -1; a <= 1; a++)
                {
                    Silla(raiz, P(u + a * 0.6f * sx, 0f, v + 0.5f), sz);
                    if (laboratorio)
                    {
                        // laboratorio de computación: monitor, pie y teclado en cada puesto
                        Caja(raiz, "Monitor", P(u + a * 0.6f * sx, 0.99f, v - 0.12f), new Vector3(0.48f, 0.3f, 0.03f), matNegro, 1f, false);
                        Caja(raiz, "Monitor_pie", P(u + a * 0.6f * sx, 0.8f, v - 0.12f), new Vector3(0.06f, 0.1f, 0.06f), matNegro, 1f, false);
                        Caja(raiz, "Teclado", P(u + a * 0.6f * sx, 0.765f, v + 0.08f), new Vector3(0.4f, 0.02f, 0.13f), matNegro, 1f, false);
                    }
                }
            }

        // focos cuadrados empotrados en el techo (2 x 3) y una luz por aula
        float yTecho = (k + 1) * AlturaPiso - 0.03f;
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 3; j++)
                Caja(raiz, "Foco_cuadrado", P(ancho * (i + 1) / 3f, yTecho - y0, largo * (j + 0.5f) / 3f), new Vector3(0.6f, 0.04f, 0.6f), matFoco, 1f, false);
        var luz = new GameObject("Luz_aula").AddComponent<Light>();
        luz.transform.SetParent(raiz, false);
        luz.transform.position = P(ancho / 2f, yTecho - y0 - 0.4f, largo / 2f);
        luz.type = LightType.Point; luz.range = 9f; luz.intensity = 1.2f;
        luz.color = new Color(1f, 0.98f, 0.92f); luz.shadows = LightShadows.None;
        // cortinas azules recogidas a los lados de cada ventana y una galería arriba
        float xc = xFach + sx * 0.08f;
        Caja(raiz, "Cortina_galeria", new Vector3(xc, y0 + 3.4f, (za + zb) / 2f), new Vector3(0.06f, 0.12f, zb - za - 0.4f), matCortina, 1f, false);
        for (float z = za + 0.6f; z < zb - 0.4f; z += 1.4f)
            Caja(raiz, "Cortina", new Vector3(xc, y0 + 1.75f, z), new Vector3(0.05f, 3.3f, 0.45f), matCortina, 1f, false);
    }

    static void Mesa(Transform padre, Vector3 p, float ancho, float fondo, bool alolargoX)
    {
        // las mesas de las aulas van a lo largo de x (de la fachada al pasillo)
        Caja(padre, "Mesa", p + Vector3.up * 0.74f, new Vector3(ancho, 0.03f, fondo), matMesa, 1f);
        foreach (float d in new[] { -1f, 1f })
            Caja(padre, "Mesa_pata", p + new Vector3(d * (ancho / 2f - 0.05f), 0.36f, 0f), new Vector3(0.04f, 0.72f, fondo - 0.08f), matMetal, 1f, false);
    }

    static void Silla(Transform padre, Vector3 p, float haciaAtras, bool enX = false)
    {
        if (enX)
        {
            Caja(padre, "Silla_asiento", p + Vector3.up * 0.45f, new Vector3(0.4f, 0.04f, 0.42f), matSilla, 1f, false);
            Caja(padre, "Silla_respaldo", p + new Vector3(haciaAtras * 0.19f, 0.72f, 0f), new Vector3(0.03f, 0.32f, 0.42f), matSilla, 1f, false);
            foreach (float d in new[] { -1f, 1f })
                Caja(padre, "Silla_pata", p + new Vector3(0f, 0.22f, d * 0.19f), new Vector3(0.36f, 0.44f, 0.03f), matMetal, 1f, false);
            return;
        }
        Caja(padre, "Silla_asiento", p + Vector3.up * 0.45f, new Vector3(0.42f, 0.04f, 0.4f), matSilla, 1f, false);
        Caja(padre, "Silla_respaldo", p + new Vector3(0f, 0.72f, haciaAtras * 0.19f), new Vector3(0.42f, 0.32f, 0.03f), matSilla, 1f, false);
        foreach (float d in new[] { -1f, 1f })
            Caja(padre, "Silla_pata", p + new Vector3(d * 0.19f, 0.22f, 0f), new Vector3(0.03f, 0.44f, 0.36f), matMetal, 1f, false);
    }

    // Oficina: escritorios con computadora junto a la fachada (el trabajador de espaldas a la ventana, mirando a la
    // puerta), silla de visita, archivadores metálicos junto a la pared del pasillo, estante y, si es grande, mesa de reuniones
    static void Oficina(Transform padre, float y0, bool oeste, float za, float zb, bool reunion, bool archivoArriba,
                        float xVentana = float.NaN, float xInterior = float.NaN)
    {
        var raiz = new GameObject("Oficina_mobiliario").transform;
        raiz.SetParent(padre, false);
        float fa = oeste ? Grosor : AnchoEdificio - Grosor, sx = oeste ? 1f : -1f, xc = oeste ? XP0 - Grosor / 2f : XP1 + Grosor / 2f;
        if (!float.IsNaN(xVentana)) fa = xVentana;
        if (!float.IsNaN(xInterior)) xc = xInterior;
        za += Grosor / 2f; zb -= Grosor / 2f;
        int n = Mathf.Max(1, Mathf.FloorToInt((zb - za - 0.6f) / 2.6f));
        for (int i = 0; i < n; i++)
        {
            float z = za + (zb - za) * (i + 0.5f) / n, xd = fa + sx * 1.7f;
            Caja(raiz, "Escritorio", new Vector3(xd, y0 + 0.74f, z), new Vector3(0.7f, 0.04f, 1.4f), matMadera, 1f);
            foreach (float dz in new[] { -0.66f, 0.66f })
                Caja(raiz, "Escritorio_lado", new Vector3(xd, y0 + 0.36f, z + dz), new Vector3(0.66f, 0.72f, 0.04f), matMetal, 1f, false);
            Caja(raiz, "Monitor", new Vector3(xd - sx * 0.15f, y0 + 1.02f, z), new Vector3(0.04f, 0.32f, 0.55f), matNegro, 1f, false);
            Caja(raiz, "Monitor_pie", new Vector3(xd - sx * 0.12f, y0 + 0.82f, z), new Vector3(0.15f, 0.12f, 0.06f), matNegro, 1f, false);
            Caja(raiz, "Teclado", new Vector3(xd - sx * 0.2f, y0 + 0.77f, z), new Vector3(0.15f, 0.02f, 0.45f), matNegro, 1f, false);
            SillaOficina(raiz, new Vector3(fa + sx * 1.0f, y0, z), sx);
            Silla(raiz, new Vector3(fa + sx * 2.5f, y0, z), sx, true);   // visita, de espaldas a la puerta
        }
        // archivadores metálicos contra la pared del fondo de la habitación, junto al pasillo
        float zArch = archivoArriba ? zb - 0.33f : za + 0.33f;
        for (int i = 0; i < 2; i++)
        {
            float x = xc - sx * (0.55f + i * 0.55f);
            Caja(raiz, "Archivador", new Vector3(x, y0 + 0.65f, zArch), new Vector3(0.5f, 1.3f, 0.6f), matMetal, 1f);
            for (int c = 0; c < 4; c++)
                Caja(raiz, "Archivador_manija", new Vector3(x, y0 + 0.22f + c * 0.32f, zArch + (archivoArriba ? -0.31f : 0.31f)), new Vector3(0.14f, 0.03f, 0.02f), matNegro, 1f, false);
        }
        // estante con carpetas en la otra pared
        float zEst = archivoArriba ? za + 0.2f : zb - 0.2f, xe = fa + sx * Mathf.Min(4.6f, Mathf.Abs(xc - fa) / 2f);
        Caja(raiz, "Estante", new Vector3(xe, y0 + 1f, zEst), new Vector3(1.8f, 2f, 0.35f), matMadera, 1f);
        for (int r = 0; r < 4; r++)
            Caja(raiz, "Carpetas", new Vector3(xe, y0 + 0.35f + r * 0.48f, zEst + (archivoArriba ? 0.1f : -0.1f)), new Vector3(1.6f, 0.3f, 0.2f), r % 2 == 0 ? matSilla : matRojo, 1f, false);
        if (reunion)
        {
            float xm = fa + sx * 5.6f, zm = (za + zb) / 2f;
            Caja(raiz, "Mesa_reuniones", new Vector3(xm, y0 + 0.74f, zm), new Vector3(1.0f, 0.04f, 2.0f), matMadera, 1f);
            Caja(raiz, "Mesa_reuniones_pie", new Vector3(xm, y0 + 0.36f, zm), new Vector3(0.3f, 0.72f, 1.2f), matMetal, 1f, false);
            foreach (float d in new[] { -0.55f, 0.55f })
            {
                Silla(raiz, new Vector3(xm - 0.85f, y0, zm + d), -1f, true);
                Silla(raiz, new Vector3(xm + 0.85f, y0, zm + d), 1f, true);
            }
        }
        var luz = new GameObject("Luz_oficina").AddComponent<Light>();
        luz.transform.SetParent(raiz, false);
        luz.transform.position = new Vector3((fa + xc) / 2f, y0 + 3.2f, (za + zb) / 2f);
        luz.type = LightType.Point; luz.range = 8f; luz.intensity = 1f; luz.shadows = LightShadows.None;
        Caja(raiz, "Foco_cuadrado", new Vector3((fa + xc) / 2f, y0 + 3.62f, (za + zb) / 2f), new Vector3(0.6f, 0.04f, 0.6f), matFoco, 1f, false);
    }

    // Silla giratoria de oficina; mira hacia +x si haciaX = 1
    static void SillaOficina(Transform padre, Vector3 p, float haciaX)
    {
        Caja(padre, "SillaOf_asiento", p + Vector3.up * 0.47f, new Vector3(0.45f, 0.07f, 0.45f), matNegro, 1f, false);
        Caja(padre, "SillaOf_respaldo", p + new Vector3(-haciaX * 0.22f, 0.8f, 0f), new Vector3(0.05f, 0.55f, 0.42f), matNegro, 1f, false);
        Caja(padre, "SillaOf_pie", p + Vector3.up * 0.23f, new Vector3(0.05f, 0.4f, 0.05f), matMetal, 1f, false);
        Caja(padre, "SillaOf_base", p + Vector3.up * 0.03f, new Vector3(0.55f, 0.04f, 0.55f), matNegro, 1f, false);
    }

    // Frente de vidrio de todo el ancho del pasillo (XP0 a XP1) en z, con paños fijos a los lados y puerta doble al medio
    static void FrenteVidrio(Transform raiz, float z, float y0, float y1, float ap, float xa0 = XP0, float xb0 = XP1)
    {
        float h = y1 - y0, xd = (XP0 + XP1) / 2f - ap / 2f;   // la puerta siempre al centro del pasillo
        void Vidrio(float xa, float xb, float ya, float yb, bool col) =>
            Caja(raiz, "Frente_vidrio", new Vector3((xa + xb) / 2f, y0 + (ya + yb) / 2f, z), new Vector3(xb - xa, yb - ya, 0.03f), matVidrio, 0f, col);
        Vidrio(xa0, xd, 0f, h, true);
        Vidrio(xd + ap, xb0, 0f, h, true);
        Vidrio(xd, xd + ap, AlturaPuerta, h, false);
        var parantes = new List<float> { xa0 + 0.03f, xd, xd + ap / 2f, xd + ap, xb0 - 0.03f };
        if (xa0 < XP0 - 0.1f) parantes.Add(XP0);
        if (xb0 > XP1 + 0.1f) parantes.Add(XP1);
        foreach (float x in parantes)
            Caja(raiz, "Frente_parante", new Vector3(x, y0 + h / 2f, z), new Vector3(0.06f, h, 0.08f), matMetal, 1f, false);
        foreach (float y in new[] { 0.05f, AlturaPuerta, h - 0.03f })
            Caja(raiz, "Frente_perfil", new Vector3((xa0 + xb0) / 2f, y0 + y, z), new Vector3(xb0 - xa0, 0.06f, 0.08f), matMetal, 1f, false);
        for (int i = 0; i < 2; i++)
        {
            float xh = xd + ap / 4f + i * ap / 2f;
            Caja(raiz, "Puerta_vidrio", new Vector3(xh, y0 + AlturaPuerta / 2f, z), new Vector3(ap / 2f - 0.06f, AlturaPuerta - 0.06f, 0.02f), matVidrio, 0f, false);
            Caja(raiz, "Puerta_jalador", new Vector3(xd + ap / 2f + (i == 0 ? -0.12f : 0.12f), y0 + 1.05f, z + 0.05f), new Vector3(0.03f, 0.4f, 0.03f), matMetal, 1f, false);
        }
    }

    // Fachada lisa con ventanas: (inicio, ancho, alféizar, dintel) medidos desde el piso
    static void Fachada2(Transform padre, Vector2 a, Vector2 b, float yw, float y1, float base0, params Vector4[] v)
    {
        var h = new Vector4[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            h[i] = new Vector4(v[i].x, v[i].y, base0 + v[i].z, base0 + v[i].w);
            VentanaAula(padre, a, b, v[i].x, v[i].y, yw + base0 + v[i].z, yw + base0 + v[i].w, v[i].y > 2.5f ? 3 : 2);
        }
        MuroHuecos(padre, a, b, yw, y1, h);
    }

    // Puerta de madera de una hoja (sin colisionador para poder pasar)
    static void PuertaMadera(Transform padre, Vector2 a, Vector2 b, float t, float ancho, float y0)
    {
        Vector2 d = (b - a).normalized;
        bool enX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        Vector3 Tam(float l, float h, float g) => enX ? new Vector3(l, h, g) : new Vector3(g, h, l);
        Vector3 Pos(float s, float y) { Vector2 p = a + d * s; return new Vector3(p.x, y, p.y); }
        Caja(padre, "Puerta_madera", Pos(t + ancho / 2f, y0 + AlturaPuerta / 2f), Tam(ancho - 0.04f, AlturaPuerta - 0.02f, 0.05f), matMadera, 1f, false);
        Caja(padre, "Puerta_manija", Pos(t + ancho - 0.12f, y0 + 1.0f), Tam(0.03f, 0.15f, 0.12f), matMetal, 1f, false);
        foreach (float s in new[] { t, t + ancho })
            Caja(padre, "Puerta_marco", Pos(s, y0 + AlturaPuerta / 2f), Tam(0.06f, AlturaPuerta, 0.24f), matMadera, 1f, false);
        Caja(padre, "Puerta_marco", Pos(t + ancho / 2f, y0 + AlturaPuerta), Tam(ancho + 0.06f, 0.06f, 0.24f), matMadera, 1f, false);
    }

    // Puerta de vidrio de una hoja con marco metálico
    static void PuertaVidrioSimple(Transform padre, Vector2 a, Vector2 b, float t, float ancho, float y0)
    {
        Vector2 d = (b - a).normalized;
        bool enX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        Vector3 Tam(float l, float h, float g) => enX ? new Vector3(l, h, g) : new Vector3(g, h, l);
        Vector3 Pos(float s, float y) { Vector2 p = a + d * s; return new Vector3(p.x, y, p.y); }
        Caja(padre, "Puerta_vidrio", Pos(t + ancho / 2f, y0 + AlturaPuerta / 2f), Tam(ancho - 0.06f, AlturaPuerta - 0.06f, 0.02f), matVidrio, 0f, false);
        foreach (float s in new[] { t, t + ancho })
            Caja(padre, "Marco", Pos(s, y0 + AlturaPuerta / 2f), Tam(0.05f, AlturaPuerta, 0.06f), matMetal, 1f, false);
        Caja(padre, "Marco", Pos(t + ancho / 2f, y0 + AlturaPuerta), Tam(ancho, 0.05f, 0.06f), matMetal, 1f, false);
    }

    // Pedazo en U alrededor del núcleo en el piso k; el núcleo queda metido respecto al pasillo
    // y las dos entradas, paralelas a los ascensores, van 2,4 m más adentro
    static void PedazoU(Transform padre, int k)
    {
        var u = new GameObject("Piso" + k + "_pedazo_U").transform;
        u.SetParent(padre, false);
        float y0 = NivelPiso(k), y1 = (k + 1) * AlturaPiso, yc = (y0 + y1) / 2f;
        float ancho = ZA0 - ZS;
        MuroVidrio(u, new Vector2(XE, ZS), new Vector2(XE, ZA0), y0, y1, (ancho - 1.4f) / 2f, 1.4f, true);
        MuroVidrio(u, new Vector2(XE, ZA1), new Vector2(XE, ZU), y0, y1, (ZU - ZA1 - 1.4f) / 2f, 1.4f, true);
        Oficina(u, y0, false, ZA0, ZA1, false, true, AnchoEdificio - Grosor, G + 0.1f);   // oficina detrás del ascensor
        // paredes delantera y trasera (del pasillo a la fachada) y fachada este
        float xu = k == PisosSuperiores ? XP1 + 1.3f : XP1;   // en el piso 4 el frente de vidrio del auditorio ocupa el primer tramo
        Caja(u, "Pared", new Vector3((xu + AnchoEdificio) / 2f, yc, ZS), new Vector3(AnchoEdificio - xu, y1 - y0, Grosor), matYeso, 2f);
        Caja(u, "Pared", new Vector3((XP1 + AnchoEdificio) / 2f, yc, ZU), new Vector3(AnchoEdificio - XP1, y1 - y0, Grosor), matYeso, 2f);
        FachadaReticula(u, k, AnchoEdificio - Grosor / 2f, ZS, new[] { ZU - ZS }, 1f);   // oficina detrás del ascensor: ventanas hacia el estacionamiento
    }

    // Muro de yeso con una puerta de vidrio (hojas sin colisionador para poder pasar); a→b recto en x o en z
    static void MuroVidrio(Transform padre, Vector2 a, Vector2 b, float y0, float y1, float offset, float ancho, bool vidrio = true)
    {
        Vector2 d = (b - a).normalized;
        float largo = (b - a).magnitude, alto = y1 - y0, yc = (y0 + y1) / 2f;
        bool enX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        Vector3 Tam(float l, float h, float g) => enX ? new Vector3(l, h, g) : new Vector3(g, h, l);
        Vector3 Pos(float t, float y) { Vector2 p = a + d * t; return new Vector3(p.x, y, p.y); }
        Caja(padre, "Pared", Pos(offset / 2f, yc), Tam(offset, alto, Grosor), matYeso, 2f);
        Caja(padre, "Pared", Pos((offset + ancho + largo) / 2f, yc), Tam(largo - offset - ancho, alto, Grosor), matYeso, 2f);
        Caja(padre, "Dintel", Pos(offset + ancho / 2f, (y0 + AlturaPuerta + y1) / 2f), Tam(ancho, y1 - y0 - AlturaPuerta, Grosor), matYeso, 2f);
        if (vidrio)
            Caja(padre, "Puerta_vidrio", Pos(offset + ancho / 2f, y0 + AlturaPuerta / 2f), Tam(ancho - 0.06f, AlturaPuerta - 0.06f, 0.02f), matVidrio, 0f, false);
        foreach (float t in new[] { offset, offset + ancho })
            Caja(padre, "Marco", Pos(t, y0 + AlturaPuerta / 2f), Tam(0.05f, AlturaPuerta, 0.06f), matMetal, 1f, false);
        Caja(padre, "Marco", Pos(offset + ancho / 2f, y0 + AlturaPuerta), Tam(ancho, 0.05f, 0.06f), matMetal, 1f, false);
    }

    // Muro recto a→b con huecos: (inicio desde a, ancho, altura del alféizar, altura del dintel) relativos a y0
    static void MuroHuecos(Transform padre, Vector2 a, Vector2 b, float y0, float y1, params Vector4[] huecos)
    {
        Vector2 d = (b - a).normalized;
        float largo = (b - a).magnitude;
        bool enX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        Vector3 Tam(float l, float h) => enX ? new Vector3(l, h, Grosor) : new Vector3(Grosor, h, l);
        Vector3 Pos(float t, float y) { Vector2 p = a + d * t; return new Vector3(p.x, y, p.y); }
        void Pieza(float t0, float t1, float ya, float yb)
        {
            if (t1 - t0 < 0.01f || yb - ya < 0.01f) return;
            Caja(padre, "Pared", Pos((t0 + t1) / 2f, (ya + yb) / 2f), Tam(t1 - t0, yb - ya), matYeso, 2f);
        }
        var lista = new List<Vector4>(huecos);
        lista.Sort((u, w) => u.x.CompareTo(w.x));
        float cursor = 0f;
        foreach (var h in lista)
        {
            Pieza(cursor, h.x, y0, y1);
            Pieza(h.x, h.x + h.y, y0, y0 + h.z);
            Pieza(h.x, h.x + h.y, y0 + h.w, y1);
            cursor = h.x + h.y;
        }
        Pieza(cursor, largo, y0, y1);
    }

    // Ventana grande de aula: vidrio con marco metálico y parante al medio
    static void VentanaAula(Transform padre, Vector2 a, Vector2 b, float t, float ancho, float yb, float ya, int panos = 2)
    {
        Vector2 d = (b - a).normalized;
        bool enX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        Vector3 Tam(float l, float h, float g) => enX ? new Vector3(l, h, g) : new Vector3(g, h, l);
        Vector3 Pos(float s, float y) { Vector2 p = a + d * s; return new Vector3(p.x, y, p.y); }
        float yc = (yb + ya) / 2f, alto = ya - yb;
        Caja(padre, "Ventana", Pos(t + ancho / 2f, yc), Tam(ancho, alto, 0.03f), matVidrio, 0f);
        for (int i = 0; i <= panos; i++)
            Caja(padre, "Ventana_marco", Pos(t + ancho * i / panos, yc), Tam(0.06f, alto, 0.1f), matMetal, 1f, false);
        foreach (float y in new[] { yb, ya })
            Caja(padre, "Ventana_marco", Pos(t + ancho / 2f, y), Tam(ancho, 0.06f, 0.1f), matMetal, 1f, false);
    }

    // Puerta doble de madera con una ventanita de vidrio en cada hoja (hojas sin colisionador para poder pasar)
    static void PuertaDobleMadera(Transform padre, Vector2 a, Vector2 b, float t, float ancho, float y0)
    {
        Vector2 d = (b - a).normalized;
        bool enX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        Vector3 Tam(float l, float h, float g) => enX ? new Vector3(l, h, g) : new Vector3(g, h, l);
        Vector3 Pos(float s, float y) { Vector2 p = a + d * s; return new Vector3(p.x, y, p.y); }
        float hoja = ancho / 2f;
        for (int i = 0; i < 2; i++)
        {
            float c = t + hoja * (i + 0.5f);
            Caja(padre, "Puerta_hoja", Pos(c, y0 + AlturaPuerta / 2f), Tam(hoja - 0.03f, AlturaPuerta - 0.02f, 0.05f), matMadera, 1f, false);
            Caja(padre, "Puerta_ventanita", Pos(c, y0 + 1.55f), Tam(0.25f, 0.55f, 0.07f), matVidrio, 0f, false);
            Caja(padre, "Puerta_manija", Pos(i == 0 ? t + hoja - 0.12f : t + hoja + 0.12f, y0 + 1.0f), Tam(0.03f, 0.15f, 0.12f), matMetal, 1f, false);
        }
        foreach (float s in new[] { t, t + ancho })
            Caja(padre, "Puerta_marco", Pos(s, y0 + AlturaPuerta / 2f), Tam(0.06f, AlturaPuerta, 0.24f), matMadera, 1f, false);
        Caja(padre, "Puerta_marco", Pos(t + ancho / 2f, y0 + AlturaPuerta), Tam(ancho + 0.06f, 0.06f, 0.24f), matMadera, 1f, false);
    }

    // Aulas del piso k: dos aulas iguales y área de descanso al oeste; dos aulas iguales y una más chica al este
    static void Aulas(Transform padre, int k, bool descanso)
    {
        var raiz = new GameObject("Piso" + k + "_aulas").transform;
        raiz.SetParent(padre, false);
        float y0 = NivelPiso(k), y1 = (k + 1) * AlturaPiso, yc = (y0 + y1) / 2f, alto = y1 - y0;
        const float AnchoPuerta = 1.6f, Alfeizar = 0.9f, DintelVentana = 3.3f;
        const float Nicho = AnchoPuerta + 0.4f, FondoNicho = 0.6f, AltoNicho = AlturaPuerta + 0.25f;
        float fin = LargoEdificio - Grosor / 2f;
        float zl = ZC, zr = ZU;   // inicio de las aulas a cada lado del pasillo

        // Pared hacia el pasillo: puertas metidas en un nicho (como un bloque de piso hacia dentro)
        // y ventanas altas sobre el pasillo. haciaAula = -1 (aulas al oeste) o +1 (al este)
        void LadoPasillo(float x, float z0, float z1, float[] nichos, float[] aulas, float haciaAula)
        {
            var a = new Vector2(x, z0); var b = new Vector2(x, z1);
            var h = new List<Vector4>();
            foreach (float t in nichos)
            {
                h.Add(new Vector4(t, Nicho, 0f, AltoNicho));
                float xf = x + haciaAula * FondoNicho;
                var af = new Vector2(xf, z0 + t); var bf = new Vector2(xf, z0 + t + Nicho);
                MuroHuecos(raiz, af, bf, y0, y1, new Vector4(0.2f, AnchoPuerta, 0f, AlturaPuerta));
                PuertaDobleMadera(raiz, af, bf, 0.2f, AnchoPuerta, y0);
                foreach (float zj in new[] { z0 + t + Grosor / 2f, z0 + t + Nicho - Grosor / 2f })
                    Caja(raiz, "Nicho_lado", new Vector3(x + haciaAula * FondoNicho / 2f, yc, zj), new Vector3(FondoNicho, alto, Grosor), matYeso, 2f);
            }
            // ventana alta de cuatro paños pequeños unidos en cada aula, al centro
            float s0 = 0f;
            foreach (float largo in aulas)
            {
                float t = s0 + largo / 2f - 1.6f;
                h.Add(new Vector4(t, 3.2f, 2.5f, 3.2f));
                VentanaAula(raiz, a, b, t, 3.2f, y0 + 2.5f, y0 + 3.2f, 4);
                s0 += largo;
            }
            MuroHuecos(raiz, a, b, y0, y1, h.ToArray());
        }
        // Fachada: tres ventanas casi juntas por tramo, separadas por un pilar delgado,
        // y por fuera una cuadrícula de pilares verticales y fajas horizontales que sobresalen
        void Fachada(float x, float z0, float[] tramos, float haciaFuera) => FachadaReticula(raiz, k, x, z0, tramos, haciaFuera, 3);
        void Division(float x0, float x1, float z) =>
            Caja(raiz, "Pared", new Vector3((x0 + x1) / 2f, yc, z), new Vector3(x1 - x0, alto, Grosor), matYeso, 2f);

        // A cada lado, tres aulas iguales hasta ZFondo y al fondo un aula más pequeña
        // (en el piso 1, del lado oeste, el fondo es un descanso abierto al pasillo).
        // Las puertas van de a dos, pegadas a la pared que comparten: 1 con 2 y 3 con la del fondo.
        float largoFondo = fin - ZFondo;
        void Lado(float x, float z0, float haciaAula, bool conDescanso)
        {
            float L = (ZFondo - z0) / 3f;
            var tramos = new[] { L, L, L, largoFondo };
            if (conDescanso)
                LadoPasillo(x, z0, ZFondo, new[] { L - Nicho - 0.15f, L + 0.15f, 3f * L - Nicho - 0.15f }, new[] { L, L, L }, haciaAula);
            else
                LadoPasillo(x, z0, fin, new[] { L - Nicho - 0.15f, L + 0.15f, 3f * L - Nicho - 0.15f, 3f * L + 0.15f }, tramos, haciaAula);
            float xIn = x + haciaAula * FondoNicho, xOut = haciaAula < 0 ? 0f : AnchoEdificio;
            Division(Mathf.Min(xIn, xOut), Mathf.Max(xIn, xOut), z0 + L);
            Division(Mathf.Min(x, xOut), Mathf.Max(x, xOut), z0 + 2f * L);
            Division(Mathf.Min(xIn, xOut), Mathf.Max(xIn, xOut), ZFondo);
            Fachada(haciaAula < 0 ? Grosor / 2f : AnchoEdificio - Grosor / 2f, z0, tramos, haciaAula);
            // mobiliario: las tres aulas iguales siempre; la chica del fondo solo en el piso 1 (arriba se usa para otra cosa)
            // la pizarra va siempre en la pared opuesta a la puerta: aulas 1 y 3 tienen la puerta al lado de mayor z
            // en el piso 4, la primera aula del este es el laboratorio de computación
            for (int i = 0; i < 3; i++) MobiliarioAula(raiz, k, haciaAula < 0, z0 + i * L, z0 + (i + 1) * L, i == 1, k == 4 && haciaAula > 0 && i == 0);
            if (k == 1 && !conDescanso) MobiliarioAula(raiz, k, haciaAula < 0, ZFondo, fin, true);
            if (conDescanso)
            {
                // zona de descanso (foto): pizarra en la pared del fondo, bancas dobles debajo y otra al medio
                float zp = fin - Grosor / 2f;
                Caja(raiz, "Pizarra_marco", new Vector3(4.5f, y0 + 1.55f, zp - 0.02f), new Vector3(3.1f, 1.3f, 0.03f), matMetal, 1f, false);
                Caja(raiz, "Pizarra", new Vector3(4.5f, y0 + 1.55f, zp - 0.04f), new Vector3(3.0f, 1.2f, 0.02f), matPizarra, 1f, false);
                BancaDoble(raiz, new Vector3(2.6f, y0, zp - 0.6f), true);
                BancaDoble(raiz, new Vector3(6.4f, y0, zp - 0.6f), true);
                BancaDoble(raiz, new Vector3(4.5f, y0, (ZFondo + fin) / 2f - 0.5f), true);
            }
        }
        Lado(XP0, zl, -1f, descanso);
        Lado(XP1, zr, 1f, false);
        // Pisos 2 a 4: frente de vidrio con puerta doble al iniciar el pasillo, junto a la escalera (foto)
        if (k >= 2) FrenteVidrio(raiz, ZC, y0, y1, 2f);
        // Focos fluorescentes al centro del pasillo
        float xc = (XP0 + XP1) / 2f;
        for (float z = ZC + 1.5f; z < fin - 1f; z += 3f)
        {
            Caja(raiz, "Foco", new Vector3(xc, y1 - 0.04f, z), new Vector3(0.15f, 0.05f, 1.2f), matFoco, 1f, false);
            if (Mathf.Abs((z - ZC - 1.5f) % 9f) < 0.01f)
            {
                var luz = new GameObject("Luz_pasillo").AddComponent<Light>();
                luz.transform.SetParent(raiz, false);
                luz.transform.position = new Vector3(xc, y1 - 0.3f, z);
                luz.type = LightType.Point; luz.range = 9f; luz.intensity = 1.2f;
                luz.color = new Color(1f, 0.98f, 0.92f); luz.shadows = LightShadows.None;
            }
        }
        // Fondo del edificio; el pasillo sigue hacia los baños (sin pared en el ancho del pasillo)
        {
            Caja(raiz, "Pared_fondo", new Vector3(XP0 / 2f, yc, fin), new Vector3(XP0, alto, Grosor), matYeso, 2f);
            Caja(raiz, "Pared_fondo", new Vector3((XP1 + AnchoEdificio) / 2f, yc, fin), new Vector3(AnchoEdificio - XP1, alto, Grosor), matYeso, 2f);
        }

    }

    // Baranda como la de la foto: pasamanos oscuro, tres tubos horizontales y postes cada 1,5 m.
    static void Baranda(Transform padre, Vector2 a, Vector2 b, float y, Vector2? haciaAdentro = null)
    {
        var raiz = new GameObject("Baranda").transform;
        raiz.SetParent(padre, false);
        Vector2 d = b - a;
        float largo = d.magnitude;
        bool alolargoX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
        Vector2 c = (a + b) / 2f;
        // el borde de la losa: la baranda va 10 cm hacia adentro
        Vector2 adentro = haciaAdentro ?? (alolargoX ? new Vector2(0f, 0.1f) : new Vector2(-0.1f, 0f));
        c += adentro;
        Vector3 Tam(float grosor, float alto) => alolargoX ? new Vector3(largo, alto, grosor) : new Vector3(grosor, alto, largo);
        Caja(raiz, "Pasamanos", new Vector3(c.x, y + 1.0f, c.y), Tam(0.08f, 0.06f), matMadera, 1f, false);
        foreach (float h in new[] { 0.25f, 0.5f, 0.75f })
            Caja(raiz, "Tubo", new Vector3(c.x, y + h, c.y), Tam(0.04f, 0.04f), matMetal, 1f, false);
        int postes = Mathf.Max(1, Mathf.RoundToInt(largo / 1.5f));
        for (int i = 0; i <= postes; i++)
        {
            Vector2 p = a + d * (i / (float)postes) + adentro;
            Caja(raiz, "Poste", new Vector3(p.x, y + 0.5f, p.y), new Vector3(0.05f, 1f, 0.05f), matMetal, 1f, false);
        }
        // colisionador invisible para que nadie caiga del piso 1
        var col = new GameObject("Colision_baranda");
        col.transform.SetParent(raiz, false);
        col.transform.position = new Vector3(c.x, y + 0.55f, c.y);
        col.AddComponent<BoxCollider>().size = Tam(0.1f, 1.1f);
    }

    [MenuItem("Tools/Abrir planta baja FICCT")]
    public static void AbrirPlantaBaja()
    {
        EditorSceneManager.OpenScene(Escena, OpenSceneMode.Single);
    }

    static void ConstruirPared(Transform padre, Pared p)
    {
        bool alolargoX = Mathf.Abs(p.b.x - p.a.x) > Mathf.Abs(p.b.y - p.a.y);
        var a = new Vector2(X(p.a.x), Z(p.a.y));
        var b = new Vector2(X(p.b.x), Z(p.b.y));
        Vector2 dir = b - a;
        float largo = dir.magnitude;
        dir /= largo;

        var puertas = new List<Vector2>();
        if (p.puertas != null)
            foreach (var d in p.puertas)
                puertas.Add(alolargoX ? new Vector2(d.x * EscalaX, d.y) : d);
        puertas.Sort((u, w) => u.x.CompareTo(w.x));

        var tramos = new List<Vector2>();
        float cursor = 0f;
        foreach (var d in puertas)
        {
            if (d.x > cursor) tramos.Add(new Vector2(cursor, d.x));
            cursor = d.x + d.y;
        }
        if (cursor < largo) tramos.Add(new Vector2(cursor, largo));

        if (p.acabado == Acabado.Ventanilla) { Ventanilla(padre, p.nombre, a, dir, alolargoX, largo); return; }
        if (p.acabado == Acabado.Persiana) { Persiana(padre, p.nombre, a, dir, alolargoX, largo); return; }
        if (p.acabado == Acabado.Vidrio) { MuroCristal(padre, p.nombre, a, dir, alolargoX, tramos, puertas); return; }
        Material mat = p.acabado == Acabado.Vidrio ? matVidrio : p.acabado == Acabado.Concreto ? matConcreto : p.acabado == Acabado.Madera ? matMadera : p.acabado == Acabado.Nucleo ? matNucleo : matYeso;
        foreach (var t in tramos) Tramo(padre, p.nombre, a, dir, alolargoX, t.x, t.y, 0f, AlturaPiso, mat);
        foreach (var d in puertas) Tramo(padre, p.nombre + "_dintel", a, dir, alolargoX, d.x, d.x + d.y, AlturaPuerta, AlturaPiso, mat);
    }

    // Muro de cristal como el del kiosko: paños delgados con perfiles de aluminio (parantes cada ~1,2 m,
    // zócalo, travesaño a la altura de la puerta y perfil superior) y puertas corredizas de dos hojas
    static void MuroCristal(Transform padre, string nombre, Vector2 a, Vector2 dir, bool alolargoX, List<Vector2> tramos, List<Vector2> puertas)
    {
        const float Perfil = 0.06f, Esp = 0.03f;
        Vector3 P(float s, float y, float fuera = 0f)
        {
            Vector2 q = a + dir * s + (alolargoX ? new Vector2(0f, fuera) : new Vector2(fuera, 0f));
            return new Vector3(q.x, y, q.y);
        }
        Vector3 T(float l, float h, float g) => alolargoX ? new Vector3(l, h, g) : new Vector3(g, h, l);
        void Horizontal(float s0, float s1, float y, float h) =>
            Caja(padre, nombre + "_perfil", P((s0 + s1) / 2f, y), T(s1 - s0, h, Perfil), matMetal, 1f, false);
        foreach (var t in tramos)
        {
            float l = t.y - t.x;
            if (l <= 0.01f) continue;
            Caja(padre, nombre, P((t.x + t.y) / 2f, AlturaPiso / 2f), T(l, AlturaPiso, Esp), matVidrio, 0f);
            int n = Mathf.Max(1, Mathf.RoundToInt(l / 1.2f));
            for (int i = 0; i <= n; i++)
                Caja(padre, nombre + "_parante", P(t.x + l * i / n, AlturaPiso / 2f), T(Perfil, AlturaPiso, Perfil), matMetal, 1f, false);
            Horizontal(t.x, t.y, 0.05f, 0.1f);
            Horizontal(t.x, t.y, AlturaPuerta, Perfil);
            Horizontal(t.x, t.y, AlturaPiso - 0.03f, Perfil);
        }
        foreach (var d in puertas)
        {
            // vidrio fijo sobre la puerta
            Caja(padre, nombre + "_dintel", P(d.x + d.y / 2f, (AlturaPuerta + AlturaPiso) / 2f), T(d.y, AlturaPiso - AlturaPuerta, Esp), matVidrio, 0f);
            Horizontal(d.x, d.x + d.y, AlturaPuerta, Perfil);
            Horizontal(d.x, d.x + d.y, AlturaPiso - 0.03f, Perfil);
            // dos hojas corredizas: una cerrada y la otra corrida encima, dejando libre la otra mitad
            float h = d.y / 2f + 0.05f;
            foreach (float fuera in new[] { 0f, 0.07f })
            {
                float c = d.x + h / 2f;
                Caja(padre, nombre + "_hoja", P(c, AlturaPuerta / 2f, fuera), T(h - 0.04f, AlturaPuerta - 0.04f, Esp), matVidrio, 0f);
                foreach (float e in new[] { c - h / 2f + 0.03f, c + h / 2f - 0.03f })
                    Caja(padre, nombre + "_hoja_marco", P(e, AlturaPuerta / 2f, fuera), T(0.05f, AlturaPuerta, 0.05f), matMetal, 1f, false);
                Caja(padre, nombre + "_hoja_marco", P(c, 0.06f, fuera), T(h, 0.1f, 0.05f), matMetal, 1f, false);
                Caja(padre, nombre + "_jalador", P(c + h / 2f - 0.12f, 1.05f, fuera + 0.04f), T(0.03f, 0.4f, 0.03f), matMetal, 1f, false);
            }
        }
    }

    // Ventanales de planta baja hacia la plaza: muro bajo, persianas metálicas horizontales, muro alto
    // y pilares que siguen la cuadrícula de los pisos de arriba (por fuera, hacia el oeste)
    static void Persiana(Transform padre, string nombre, Vector2 a, Vector2 dir, bool alolargoX, float largo)
    {
        const float yBajo = 0.9f, yAlto = 3.3f, Pilar = 0.3f, Saliente = 0.6f;
        Tramo(padre, nombre + "_bajo", a, dir, alolargoX, 0f, largo, 0f, yBajo, matYeso);
        Tramo(padre, nombre + "_alto", a, dir, alolargoX, 0f, largo, yAlto, AlturaPiso, matYeso);
        Vector2 c = a + dir * (largo / 2f);
        for (float y = yBajo + 0.1f; y < yAlto - 0.05f; y += 0.14f)
        {
            var tam = alolargoX ? new Vector3(largo, 0.03f, 0.12f) : new Vector3(0.12f, 0.03f, largo);
            Caja(padre, nombre + "_persiana", new Vector3(c.x, y, c.y), tam, matMetal, 1f, false);
        }
        // colisionador invisible del ventanal
        var col = new GameObject(nombre + "_colision");
        col.transform.SetParent(padre, false);
        col.transform.position = new Vector3(c.x, (yBajo + yAlto) / 2f, c.y);
        col.AddComponent<BoxCollider>().size = alolargoX ? new Vector3(largo, yAlto - yBajo, 0.1f) : new Vector3(0.1f, yAlto - yBajo, largo);
        int n = Mathf.Max(1, Mathf.RoundToInt(largo / 3.8f));
        Vector2 fuera = alolargoX ? new Vector2(0f, -1f) : new Vector2(-1f, 0f);
        for (int i = 0; i <= n; i++)
        {
            Vector2 p = a + dir * (largo * i / n) + fuera * (Grosor / 2f + Saliente / 2f);
            Caja(padre, nombre + "_pilar", new Vector3(p.x, AlturaPiso / 2f, p.y), alolargoX ? new Vector3(Pilar, AlturaPiso, Saliente) : new Vector3(Saliente, AlturaPiso, Pilar), matYeso, 2f);
        }
    }

    // Ventanilla de la caja: muro bajo, mostrador, rejilla horizontal metálica y muro alto.
    static void Ventanilla(Transform padre, string nombre, Vector2 a, Vector2 dir, bool alolargoX, float largo)
    {
        const float yBajo = 1.0f, yAlto = 2.2f;
        Tramo(padre, nombre + "_bajo", a, dir, alolargoX, 0f, largo, 0f, yBajo, matYeso);
        Tramo(padre, nombre + "_alto", a, dir, alolargoX, 0f, largo, yAlto, AlturaPiso, matYeso);
        Vector2 c = a + dir * (largo / 2f);
        var tamMostrador = alolargoX ? new Vector3(largo, 0.05f, 0.5f) : new Vector3(0.5f, 0.05f, largo);
        Caja(padre, nombre + "_mostrador", new Vector3(c.x, yBajo + 0.025f, c.y), tamMostrador, matMadera, 1f);
        for (float y = yBajo + 0.15f; y < yAlto - 0.05f; y += 0.15f)
        {
            var tam = alolargoX ? new Vector3(largo, 0.04f, 0.06f) : new Vector3(0.06f, 0.04f, largo);
            Caja(padre, nombre + "_rejilla", new Vector3(c.x, y, c.y), tam, matMetal, 1f, false);
        }
    }

    static void Tramo(Transform padre, string nombre, Vector2 a, Vector2 dir, bool alolargoX,
                      float desde, float hasta, float yMin, float yMax, Material mat)
    {
        float largo = hasta - desde;
        if (largo <= 0.01f) return;
        Vector2 centro = a + dir * ((desde + hasta) / 2f);
        var tam = alolargoX ? new Vector3(largo, yMax - yMin, Grosor) : new Vector3(Grosor, yMax - yMin, largo);
        Caja(padre, nombre, new Vector3(centro.x, (yMin + yMax) / 2f, centro.y), tam, mat, 2f);
    }

    // Caja con UVs en metros: la textura conserva su escala sin importar el tamaño de la pieza.
    static GameObject Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material mat, float metrosPorTextura,
                           bool colisionador = true, Quaternion? rot = null)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        go.transform.rotation = rot ?? Quaternion.identity;
        var clave = new Vector4(tam.x, tam.y, tam.z, metrosPorTextura);
        if (!mallas.TryGetValue(clave, out var malla)) mallas[clave] = malla = MallaCaja(tam, metrosPorTextura);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (colisionador) go.AddComponent<BoxCollider>().size = tam;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.NavigationStatic);
        return go;
    }

    static readonly Dictionary<Vector4, Mesh> mallas = new Dictionary<Vector4, Mesh>();   // cajas del mismo tamaño comparten malla

    static Mesh MallaCaja(Vector3 s, float t)
    {
        var h = s / 2f;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        void Cara(Vector3 c, Vector3 r, Vector3 u)
        {
            int i = verts.Count;
            verts.Add(c - r - u); verts.Add(c - r + u); verts.Add(c + r + u); verts.Add(c + r - u);
            float du = t > 0f ? 2f * r.magnitude / t : 1f, dv = t > 0f ? 2f * u.magnitude / t : 1f;   // t = 0: la textura cubre la cara una sola vez
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, dv)); uvs.Add(new Vector2(du, dv)); uvs.Add(new Vector2(du, 0));
            tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        Cara(new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), new Vector3(0, h.y, 0));
        Cara(new Vector3(-h.x, 0, 0), new Vector3(0, 0, -h.z), new Vector3(0, h.y, 0));
        Cara(new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z));
        Cara(new Vector3(0, -h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, -h.z));
        Cara(new Vector3(0, 0, h.z), new Vector3(-h.x, 0, 0), new Vector3(0, h.y, 0));
        Cara(new Vector3(0, 0, -h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0));
        var m = new Mesh { name = "Caja" };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }


    // ---------- Escalera de dos tramos con descanso, igual en cada piso ----------
    // Arranca en el borde del pasillo central y sube hacia la fachada oeste; el primer tramo va pegado
    // a la pared de la sala de docentes, descanso contra la fachada (ventana), el segundo vuelve al pasillo
    // pegado a la pared de la caja. k = piso desde el que sube (0 = planta baja).
    const int PisosSuperiores = 4;
    const float XPie = W - 1.3f;                         // el primer peldaño deja lugar a la puerta de docentes
    static float NivelPiso(int k) => k == 0 ? 0f : k * AlturaPiso + 0.3f;   // cara superior del piso k

    static void Escalera(Transform padre, int k)
    {
        var raiz = new GameObject("Escalera_piso" + k).transform;
        raiz.SetParent(padre, false);
        const int n = 12;
        float y0 = NivelPiso(k), y1 = NivelPiso(k + 1);
        float ch = (y1 - y0) / (n * 2), huella = 0.25f;
        float xPie = XPie;
        float xDescanso = xPie - n * huella;
        float xOeste = Grosor / 2f;
        float anchoTramo = (ZC - ZS - Grosor - 0.1f) / 2f;  // los dos tramos llenan la caja de escalera, sin hueco
        float zT1a = ZS + Grosor / 2f, zT1b = zT1a + anchoTramo;
        float zT2a = zT1b + 0.1f, zT2b = ZC - Grosor / 2f;
        float altoDescanso = y0 + n * ch;
        const float espesorPeldano = 0.35f;
        float run = n * huella, rise = n * ch;
        float largo = Mathf.Sqrt(run * run + rise * rise);
        float angulo = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        float techo = (k + 1) * AlturaPiso;                    // cara inferior de la losa de arriba

        // Tramo 1: en planta baja peldaños macizos; en los pisos, volados sobre losa inclinada (debajo pasa el tramo de abajo)
        for (int i = 0; i < n; i++)
        {
            float alto = (i + 1) * ch;
            if (k == 0)
                Caja(raiz, "Peldano1", new Vector3(xPie - (i + 0.5f) * huella, alto / 2f, (zT1a + zT1b) / 2f),
                     new Vector3(huella, alto, zT1b - zT1a), matGranito, 1f);
            else
            {
                float e = Mathf.Min(espesorPeldano, alto);
                Caja(raiz, "Peldano1", new Vector3(xPie - (i + 0.5f) * huella, y0 + alto - e / 2f, (zT1a + zT1b) / 2f),
                     new Vector3(huella, e, zT1b - zT1a), matGranito, 1f);
            }
        }
        if (k > 0)
            Caja(raiz, "Losa_tramo1", new Vector3(xPie - run / 2f, y0 + rise / 2f - espesorPeldano - 0.1f, (zT1a + zT1b) / 2f),
                 new Vector3(largo, 0.2f, zT1b - zT1a), matYeso, 2f, false, Quaternion.Euler(0f, 0f, -angulo));

        // Descanso contra la fachada: macizo en planta baja, losa en los pisos
        if (k == 0)
        {
            float xIni0 = -FondoSaliente + Grosor;
            Caja(raiz, "Descanso", new Vector3((xIni0 + xDescanso) / 2f, altoDescanso / 2f, (zT1a + zT2b) / 2f),
                 new Vector3(xDescanso - xIni0, altoDescanso, zT2b - zT1a), matGranito, 1f);
        }
        else
        {
            // en los pisos el descanso es una sola losa que entra hasta el fondo del saliente de la fachada
            float xIni = -FondoSaliente + Grosor;
            Caja(raiz, "Descanso", new Vector3((xIni + xDescanso) / 2f, altoDescanso - 0.15f, (zT1a + zT2b) / 2f),
                 new Vector3(xDescanso - xIni, 0.3f, zT2b - zT1a), matGranito, 1f);
        }

        // Tramo 2: peldaños volados sobre una losa inclinada
        for (int i = 0; i < n; i++)
        {
            float alto = altoDescanso + (i + 1) * ch;
            Caja(raiz, "Peldano2", new Vector3(xDescanso + (i + 0.5f) * huella, alto - espesorPeldano / 2f, (zT2a + zT2b) / 2f),
                 new Vector3(huella, espesorPeldano, zT2b - zT2a), matGranito, 1f);
        }
        Caja(raiz, "Losa_tramo2", new Vector3(xDescanso + run / 2f, altoDescanso + rise / 2f - espesorPeldano - 0.1f, (zT2a + zT2b) / 2f),
             new Vector3(largo, 0.2f, zT2b - zT2a), matYeso, 2f, false, Quaternion.Euler(0f, 0f, angulo));

        if (k == 0)
        {
            // Depósito de madera bajo el tramo 2 (desde el tercer barrote hacia el oeste; detrás del pilar queda vacío)
            float pendiente = rise / run;
            for (float x0 = xDescanso; x0 < XD - 0.01f; x0 += huella)
            {
                float x1 = Mathf.Min(x0 + huella, XD);
                float alto = altoDescanso - espesorPeldano - 0.25f + (x0 - xDescanso) * pendiente;
                Caja(raiz, "Deposito_lado", new Vector3((x0 + x1) / 2f, alto / 2f, zT2a + 0.05f),
                     new Vector3(x1 - x0, alto, 0.1f), matMadera, 1f);
            }
            float altoXD = altoDescanso - espesorPeldano - 0.25f + (XD - xDescanso) * pendiente;
            float zp0 = zT2a + 1.4f, zp1 = zp0 + 0.9f;
            Caja(raiz, "Deposito_frente", new Vector3(XD, altoXD / 2f, (zT2a + zp0) / 2f), new Vector3(0.1f, altoXD, zp0 - zT2a), matMadera, 1f);
            Caja(raiz, "Deposito_frente", new Vector3(XD, altoXD / 2f, (zp1 + zT2b) / 2f), new Vector3(0.1f, altoXD, zT2b - zp1), matMadera, 1f);
            Caja(raiz, "Deposito_dintel", new Vector3(XD, (AlturaPuerta + altoXD) / 2f, (zp0 + zp1) / 2f), new Vector3(0.1f, altoXD - AlturaPuerta, zp1 - zp0), matMadera, 1f);
        }

        // Reja de barras horizontales al llegar al piso 1 (foto del estudiante subiendo): cierra la llegada del tramo 2
        // desde planta baja, del lado del medio, y deja libre el paso pegado a la pared del fondo
        if (k == 0)
        {
            float xr = xPie + 0.08f, ancho = (zT2b - zT2a) * 0.6f, alto = 2.6f;
            float za = zT2a, zb = zT2a + ancho, zm = (za + zb) / 2f;
            foreach (float z in new[] { za + 0.03f, zb })
                Caja(raiz, "Reja_poste", new Vector3(xr, y1 + alto / 2f, z), new Vector3(0.06f, alto, 0.06f), matMetal, 1f, false);
            for (float y = 0.08f; y <= alto; y += 0.1f)
                Caja(raiz, "Reja_barra", new Vector3(xr, y1 + y, zm), new Vector3(0.03f, 0.025f, ancho), matMetal, 1f, false);
            var col = new GameObject("Reja_colision");
            col.transform.SetParent(raiz, false);
            col.transform.position = new Vector3(xr, y1 + alto / 2f, zm);
            col.AddComponent<BoxCollider>().size = new Vector3(0.08f, alto, ancho);
        }

        // Pilar blanco en la esquina hacia el pasillo, entre los dos tramos (foto 94); solo en planta baja
        if (k == 0) Caja(raiz, "Pilar_escalera", new Vector3(W - 0.2f, (y0 + techo) / 2f, (zT1b + zT2a) / 2f),
             new Vector3(0.4f, techo - y0, 0.4f), matYeso, 2f);

        // Barandas por el lado abierto de cada tramo (los dos dan al espacio entre tramos); en la fachada no hay baranda
        float zB1 = zT1b - 0.03f, zB2 = zT2a + 0.03f;
        Caja(raiz, "Pasamanos_tramo1", new Vector3(xPie - run / 2f, y0 + rise / 2f + 0.9f, zB1),
             new Vector3(largo, 0.06f, 0.06f), matMadera, 1f, false, Quaternion.Euler(0f, 0f, -angulo));
        Caja(raiz, "Pasamanos_tramo2", new Vector3(xDescanso + run / 2f, altoDescanso + rise / 2f + 0.9f, zB2),
             new Vector3(largo, 0.06f, 0.06f), matMadera, 1f, false, Quaternion.Euler(0f, 0f, angulo));
        for (int i = 0; i <= n; i += 2)
        {
            Caja(raiz, "Barrote", new Vector3(xPie - i * huella, y0 + i * ch + 0.45f, zB1), new Vector3(0.03f, 0.9f, 0.03f), matMetal, 1f, false);
            Caja(raiz, "Barrote", new Vector3(xDescanso + i * huella, altoDescanso + i * ch + 0.45f, zB2), new Vector3(0.03f, 0.9f, 0.03f), matMetal, 1f, false);
        }

        // Corchos en la pared del descanso (foto 90), junto a la ventana
        if (k == 0)
            for (int i = 0; i < 2; i++)
                Caja(raiz, "Corcho_escalera", new Vector3(-FondoSaliente + Grosor + 0.02f, altoDescanso + 1.2f, zT1a + 2.2f + i * 1.4f),
                     new Vector3(0.03f, 0.8f, 1.1f), matCorcho, 1f, false);
    }

    // Ventana larga de la escalera en la fachada oeste, del piso 1 al techo del piso 4
    const float AnchoVentanaEsc = 1.0f, FondoSaliente = 1.8f;   // la escalera sobresale 1,8 m, más que la cuadrícula de la fachada (0,6 m); ventana angosta mirando a la plaza

    // Saliente de la fachada a la altura de la escalera (dir -1 oeste, +1 este): pared exterior, cara delantera lisa,
    // cara trasera con una ventana angosta de piso a techo que mira a lo largo de la fachada, y su losa
    // Saliente de la fachada (dir -1 oeste, +1 este) entre yPiso (cara superior de su losa) y yTope:
    // pared exterior, cara delantera lisa y cara trasera con una ventana angosta de piso a techo que mira a la plaza
    static void Saliente(Transform padre, float xF, float dir, float z0, float z1, float yPiso, float yTope, bool losaArriba, bool losaPiso = true, float yBase = -1f)
    {
        float yw = yBase >= 0f ? yBase : yPiso - 0.3f, alto = yTope - yw, yc = (yw + yTope) / 2f, hv = yPiso - yw;
        float xm = xF + dir * FondoSaliente / 2f;
        if (losaPiso) Caja(padre, "Saliente_losa", new Vector3(xm, yPiso - 0.15f, (z0 + z1) / 2f), new Vector3(FondoSaliente, 0.3f, z1 - z0), matYeso, 2f);
        if (losaArriba) Caja(padre, "Saliente_losa", new Vector3(xm, yTope + 0.15f, (z0 + z1) / 2f), new Vector3(FondoSaliente, 0.3f, z1 - z0), matYeso, 2f);
        Caja(padre, "Saliente_pared", new Vector3(xF + dir * (FondoSaliente - Grosor / 2f), yc, (z0 + z1) / 2f), new Vector3(Grosor, alto, z1 - z0), matYeso, 2f);
        // ventanas en las dos caras (hacia el frente y hacia el fondo), en la parte exterior del saliente,
        // para que miren a la plaza y no a la cuadrícula de la fachada
        float tv = FondoSaliente - Grosor / 2f - 0.05f - AnchoVentanaEsc;
        foreach (float zc in new[] { z0 + Grosor / 2f, z1 - Grosor / 2f })
        {
            var a = new Vector2(xF, zc); var b = new Vector2(xF + dir * FondoSaliente, zc);
            MuroHuecos(padre, a, b, yw, yTope, new Vector4(tv, AnchoVentanaEsc, hv, alto));
            VentanaAula(padre, a, b, tv, AnchoVentanaEsc, yPiso, yTope, 1);
        }
    }

    // ---------- Pisos 1 a 4: losas, caja de escalera, escalera y núcleo de ascensores ----------
    static void PisosSuperioresConstruir(Transform padre)
    {
        float yTecho = (PisosSuperiores + 1) * AlturaPiso;
        for (int k = 1; k <= PisosSuperiores + 1; k++)
        {
            var piso = new GameObject(k <= PisosSuperiores ? "Piso" + k : "Techo").transform;
            piso.SetParent(padre, false);
            float yLosa = k * AlturaPiso + 0.15f;
            bool hueco = true;   // la escalera principal sube hasta la azotea
            // del piso 2 hacia arriba la losa llega hasta el frente: techa la parte de los murales (doble altura en planta baja y piso 1)
            float zIni = k >= 2 ? 0f : ZF;
            if (hueco)
            {
                if (k == 3)
                {
                    // hueco de la escalera de madera que sube del piso 2
                    Caja(piso, "Losa", new Vector3(AnchoEdificio / 2f, yLosa, (zIni + ZM0) / 2f), new Vector3(AnchoEdificio, 0.3f, ZM0 - zIni), matYeso, 2f);
                    Caja(piso, "Losa", new Vector3(AnchoEdificio / 2f, yLosa, (ZM1 + ZS) / 2f), new Vector3(AnchoEdificio, 0.3f, ZS - ZM1), matYeso, 2f);
                    Caja(piso, "Losa", new Vector3(W / 2f, yLosa, (ZM0 + ZM1) / 2f), new Vector3(W, 0.3f, ZM1 - ZM0), matYeso, 2f);
                    Caja(piso, "Losa", new Vector3((XHueco + AnchoEdificio) / 2f, yLosa, (ZM0 + ZM1) / 2f), new Vector3(AnchoEdificio - XHueco, 0.3f, ZM1 - ZM0), matYeso, 2f);
                }
                else
                    Caja(piso, "Losa", new Vector3(AnchoEdificio / 2f, yLosa, (zIni + ZS) / 2f), new Vector3(AnchoEdificio, 0.3f, ZS - zIni), matYeso, 2f);
                Caja(piso, "Losa", new Vector3((XPie + AnchoEdificio) / 2f, yLosa, (ZS + ZC) / 2f), new Vector3(AnchoEdificio - XPie, 0.3f, ZC - ZS), matYeso, 2f);
                Caja(piso, "Losa", new Vector3(AnchoEdificio / 2f, yLosa, (ZC + 65f) / 2f), new Vector3(AnchoEdificio, 0.3f, 65f - ZC), matYeso, 2f);
            }
            else
                Caja(piso, "Losa", new Vector3(AnchoEdificio / 2f, yLosa, (zIni + 65f) / 2f), new Vector3(AnchoEdificio, 0.3f, 65f - zIni), matYeso, 2f);

            if (k > PisosSuperiores) { Azotea(piso, yLosa + 0.15f); continue; }
            float y0 = k * AlturaPiso, y1 = (k + 1) * AlturaPiso, alto = y1 - y0, yc = (y0 + y1) / 2f;
            // Caja de escalera: pared hacia las aulas, pared del fondo (en línea con la caja) y fachada con la ventana
            Caja(piso, "Escalera_sur", new Vector3(XPie / 2f, yc, ZS), new Vector3(XPie, alto, Grosor), matYeso, 2f);
            // pared del fondo hacia el aula, sin ventana
            Caja(piso, "Escalera_norte", new Vector3(W / 2f, yc, ZC), new Vector3(W, alto, Grosor), matYeso, 2f);
            // la caja de escalera sobresale hacia la plaza; el piso del saliente va a la altura del descanso
            {
                float yDesc = NivelPiso(k) + (NivelPiso(k + 1) - NivelPiso(k)) / 2f;
                bool ultimo = k == PisosSuperiores;
                float yTope = ultimo ? NivelPiso(k + 1) + AltoCasetaAzotea : NivelPiso(k + 1) + (NivelPiso(k + 2) - NivelPiso(k + 1)) / 2f - 0.3f;
                Saliente(piso, 0f, -1f, ZS, ZC, yDesc, yTope, ultimo, false);   // su piso es el mismo descanso
            }
            Escalera(piso, k);   // del piso 4 sube a la caseta de la azotea
            Nucleo(piso, k);
        }
        Caja(padre, "Nucleo_ascensores_techo", new Vector3((XA + G) / 2f, yTecho + 0.6f, (ZA0 + ZA1) / 2f),
             new Vector3(G - XA, 1.2f, ZA1 - ZA0), matNucleo, 2f);
    }

    // Núcleo gris de los dos ascensores en el piso k (en planta baja sus muros vienen de la tabla) y sus puertas al pasillo
    static void Nucleo(Transform padre, int k)
    {
        float y0 = NivelPiso(k), y1 = (k + 1) * AlturaPiso, yw = k * AlturaPiso, alto = y1 - yw, yc = (yw + y1) / 2f;
        if (k > 0)
        {
            Caja(padre, "Ascensor_oeste", new Vector3(XA, yc, (ZA0 + ZA1) / 2f), new Vector3(Grosor, alto, ZA1 - ZA0), matNucleo, 2f);
            Caja(padre, "Ascensor_este", new Vector3(G, yc, (ZA0 + ZA1) / 2f), new Vector3(Grosor, alto, ZA1 - ZA0), matNucleo, 2f);
            Caja(padre, "Ascensor_frente", new Vector3((XA + G) / 2f, yc, ZA0), new Vector3(G - XA, alto, Grosor), matNucleo, 2f);
            Caja(padre, "Ascensor_fondo", new Vector3((XA + G) / 2f, yc, ZA1), new Vector3(G - XA, alto, Grosor), matNucleo, 2f);
        }
        // Dos puertas de acero en la cara oeste, mirando al pasillo y a la escalera
        float xCara = XA - Grosor / 2f;
        foreach (float zc in new[] { ZA0 + 1.1f, ZA1 - 1.1f })
        {
            Caja(padre, "Ascensor_marco", new Vector3(xCara - 0.03f, y0 + 1.175f, zc), new Vector3(0.06f, 2.35f, 1.3f), matAscensor, 1f, false);
            Caja(padre, "Ascensor_hoja", new Vector3(xCara - 0.07f, y0 + 1.05f, zc - 0.275f), new Vector3(0.04f, 2.1f, 0.54f), matAscensor, 1f, false);
            Caja(padre, "Ascensor_hoja", new Vector3(xCara - 0.07f, y0 + 1.05f, zc + 0.275f), new Vector3(0.04f, 2.1f, 0.54f), matAscensor, 1f, false);
            Caja(padre, "Ascensor_junta", new Vector3(xCara - 0.08f, y0 + 1.05f, zc), new Vector3(0.03f, 2.1f, 0.012f), matConcreto, 1f, false);
            Caja(padre, "Ascensor_indicador", new Vector3(xCara - 0.04f, y0 + 2.5f, zc), new Vector3(0.03f, 0.15f, 0.4f), matConcreto, 1f, false);
        }
        Caja(padre, "Ascensor_botonera", new Vector3(xCara - 0.04f, y0 + 1.2f, (ZA0 + ZA1) / 2f), new Vector3(0.03f, 0.3f, 0.12f), matMetal, 1f, false);
    }

    // Entrada de la biblioteca (foto del pasillo): en la línea de la pared de la galería van rejas de barras
    // horizontales a los lados y el paso libre al medio; la puerta de vidrio queda 1,2 m más adentro,
    // con una paredcita a cada lado, paño fijo de vidrio y un vidrio alto encima.
    static void EntradaBiblioteca(Transform padre)
    {
        var raiz = new GameObject("Biblioteca_entrada").transform;
        raiz.SetParent(padre, false);
        // muro de la biblioteca hacia la galería: la entrada y tres ventanas altas y largas con rejilla
        {
            var ga = new Vector2(G, ZB); var gb = new Vector2(G, 51f);
            var ventanas = new[] { new Vector2(0.8f, 3.6f), new Vector2(4.8f, 2.8f), new Vector2(ZEB1 - ZB + 1.4f, 6f) };
            var huecos = new List<Vector4> { new Vector4(ZEB0 - ZB, ZEB1 - ZEB0, 0f, AlturaPuerta) };
            foreach (var v in ventanas) huecos.Add(new Vector4(v.x, v.y, 2.3f, 3.4f));
            MuroHuecos(raiz, ga, gb, 0f, AlturaPiso, huecos.ToArray());
            foreach (var v in ventanas)
            {
                VentanaAula(raiz, ga, gb, v.x, v.y, 2.3f, 3.4f, 4);
                for (float y = 2.38f; y < 3.36f; y += 0.12f)
                    Caja(raiz, "Rejilla_biblioteca", new Vector3(G + Grosor / 2f + 0.06f, y, ZB + v.x + v.y / 2f), new Vector3(0.04f, 0.03f, v.y), matMetal, 1f, false);
            }
        }
        const float Fondo = 1.2f, Reja = 1.1f;
        float xv = G - Fondo, yc = AlturaPiso / 2f;
        // paredes laterales del vestíbulo
        foreach (float z in new[] { ZEB0 + Grosor / 2f, ZEB1 - Grosor / 2f })
            Caja(raiz, "Pared", new Vector3(G - Fondo / 2f, yc, z), new Vector3(Fondo, AlturaPiso, Grosor), matYeso, 2f);
        // rejas en la línea de la pared: marco y barras horizontales
        foreach (float z0 in new[] { ZEB0 + Grosor, ZEB1 - Grosor - Reja })
        {
            float zc = z0 + Reja / 2f;
            foreach (float z in new[] { z0, z0 + Reja })
                Caja(raiz, "Reja_marco", new Vector3(G, AlturaPuerta / 2f, z), new Vector3(0.06f, AlturaPuerta, 0.06f), matMetal, 1f, false);
            for (float y = 0.1f; y < AlturaPuerta; y += 0.15f)
                Caja(raiz, "Reja_barra", new Vector3(G, y, zc), new Vector3(0.05f, 0.05f, Reja), matMetal, 1f, false);
            var col = new GameObject("Reja_colision");
            col.transform.SetParent(raiz, false);
            col.transform.position = new Vector3(G, AlturaPuerta / 2f, zc);
            col.AddComponent<BoxCollider>().size = new Vector3(0.08f, AlturaPuerta, Reja);
        }
        // frente de vidrio retirado: paredcita, puerta, paño fijo, paredcita y vidrio alto
        var a = new Vector2(xv, ZEB0 + Grosor); var b = new Vector2(xv, ZEB1 - Grosor);
        float largo = b.y - a.y, tp = 0.4f, ap = 1.0f, af = largo - 2f * tp - ap;
        Caja(raiz, "Paredcita", new Vector3(xv, yc, a.y + tp / 2f), new Vector3(Grosor, AlturaPiso, tp), matYeso, 2f);
        Caja(raiz, "Paredcita", new Vector3(xv, yc, b.y - tp / 2f), new Vector3(Grosor, AlturaPiso, tp), matYeso, 2f);
        PuertaVidrioSimple(raiz, a, b, tp, ap, 0f);
        Caja(raiz, "Vidrio_fijo", new Vector3(xv, AlturaPuerta / 2f, a.y + tp + ap + af / 2f), new Vector3(0.02f, AlturaPuerta, af), matVidrio, 0f);
        Caja(raiz, "Marco", new Vector3(xv, AlturaPuerta / 2f, b.y - tp), new Vector3(0.06f, AlturaPuerta, 0.05f), matMetal, 1f, false);
        Caja(raiz, "Vidrio_alto", new Vector3(xv, (AlturaPuerta + 3.2f) / 2f, (a.y + b.y) / 2f), new Vector3(0.02f, 3.2f - AlturaPuerta, largo - 2f * tp), matVidrio, 0f, false);
        Caja(raiz, "Marco", new Vector3(xv, 3.2f, (a.y + b.y) / 2f), new Vector3(0.06f, 0.05f, largo - 2f * tp), matMetal, 1f, false);
        Caja(raiz, "Dintel", new Vector3(xv, (3.2f + AlturaPiso) / 2f, (a.y + b.y) / 2f), new Vector3(Grosor, AlturaPiso - 3.2f, largo - 2f * tp), matYeso, 2f);
        // letrero sobre la puerta
        Caja(raiz, "Letrero", new Vector3(xv + 0.03f, 2.6f, a.y + tp + ap / 2f + 0.3f), new Vector3(0.02f, 0.4f, 1.2f), matPizarra, 1f, false);
    }

    // Baños del piso 1, detrás del fondo del edificio (dibujo del usuario). El pasillo sigue sin pared hasta un
    // vestíbulo; a la izquierda el baño con tres cubículos (puerta en la pared de arriba del vestíbulo), a la derecha
    // el otro baño igual, y al centro un pasillito que termina en una ventanita, con la puerta del depósito al costado.
    static void BanosPiso(Transform padre, int k)
    {
        const float Z0 = LargoEdificio, Z1 = Z0 + 4.75f;           // fondo de los baños, del depósito y del pasillito (alineados)
        const float XL = 5.6f, XR = 16.7f;                          // muros de los cubículos hacia el vestíbulo
        const float ZBL = Z0 + 2.4f, ZBR = ZBL;                     // pared de arriba del vestíbulo, alineada en los dos baños
        const float ZV = Z1;                                        // fin del pasillito (ventanita)
        const float XC0 = 8.4f, XC1 = 10.4f, XDep = 13.1f;          // pasillito y depósito
        var raiz = new GameObject("Piso" + k + "_banos").transform;
        raiz.SetParent(padre, false);
        float y0 = NivelPiso(k), y1 = (k + 1) * AlturaPiso, yc = (y0 + y1) / 2f, alto = y1 - y0;
        void MuroX(float x, float za, float zb) => Caja(raiz, "Pared", new Vector3(x, yc, (za + zb) / 2f), new Vector3(Grosor, alto, zb - za), matYeso, 2f);
        void MuroZ(float z, float xa, float xb) => Caja(raiz, "Pared", new Vector3((xa + xb) / 2f, yc, z), new Vector3(xb - xa, alto, Grosor), matYeso, 2f);

        // losa de piso de cada piso; el techo solo sobre el último (la losa del piso de arriba hace de techo)
        Caja(raiz, "Losa", new Vector3(AnchoEdificio / 2f, y0 - 0.15f, (Z0 + Z1) / 2f), new Vector3(AnchoEdificio, 0.3f, Z1 - Z0), matBaldosa, 1f);
        if (k == PisosSuperiores)
        {
            var techoAnexo = new GameObject("Techo_banos").transform;
            techoAnexo.SetParent(padre, false);
            Caja(techoAnexo, "Techo", new Vector3(AnchoEdificio / 2f, y1 + 0.15f, (Z0 + Z1) / 2f), new Vector3(AnchoEdificio + 0.1f, 0.3f, Z1 - Z0 + Grosor), matYeso, 2f);
        }
        // muros exteriores; en el fondo, la ventanita del pasillito y la del baño izquierdo (junto al espejo)
        // costados con una ventana en la parte de los lavamanos de cada baño
        foreach (float x in new[] { Grosor / 2f, AnchoEdificio - Grosor / 2f })
        {
            var aw = new Vector2(x, Z0); var bw = new Vector2(x, Z1);
            MuroHuecos(raiz, aw, bw, y0, y1, new Vector4(3.0f, 1.2f, 1.5f, 2.4f));
            VentanaAula(raiz, aw, bw, 3.0f, 1.2f, y0 + 1.5f, y0 + 2.4f);
        }
        var af = new Vector2(0f, Z1 + Grosor / 2f); var bf = new Vector2(AnchoEdificio, Z1 + Grosor / 2f);
        // al final del pasillito, en vez de la ventanita, la puerta de emergencia a la escalera exterior
        float tv = (XC0 + XC1) / 2f - AnchoPuertaEmergencia / 2f, tb = XC0 - 1.1f;
        MuroHuecos(raiz, af, bf, y0, y1, new Vector4(tb, 0.6f, 1.2f, 1.9f), new Vector4(tv, AnchoPuertaEmergencia, 0f, AlturaPuerta));
        VentanaAula(raiz, af, bf, tb, 0.6f, y0 + 1.2f, y0 + 1.9f, 1);
        // hoja metálica abierta hacia afuera, con barra antipánico
        Caja(raiz, "Puerta_emergencia", new Vector3(tv + 0.03f, y0 + AlturaPuerta / 2f, Z1 + Grosor + AnchoPuertaEmergencia / 2f), new Vector3(0.05f, AlturaPuerta - 0.02f, AnchoPuertaEmergencia - 0.04f), matRojo, 1f, false);
        Caja(raiz, "Barra_antipanico", new Vector3(tv + 0.1f, y0 + 1f, Z1 + Grosor + AnchoPuertaEmergencia / 2f), new Vector3(0.05f, 0.05f, AnchoPuertaEmergencia - 0.3f), matMetal, 1f, false);
        Caja(raiz, "Marco_emergencia", new Vector3(tv + AnchoPuertaEmergencia / 2f, y0 + AlturaPuerta + 0.04f, Z1 + Grosor / 2f), new Vector3(AnchoPuertaEmergencia + 0.1f, 0.08f, Grosor + 0.04f), matMetal, 1f, false);

        // baño izquierdo: muro de los cubículos y pared con la puerta (abierta) hacia el vestíbulo
        MuroX(XL, Z0, ZBL);
        var al = new Vector2(XL, ZBL); var bl = new Vector2(XC0, ZBL);
        float tpb = XC0 - XL - 1.15f;   // la puerta va del lado del pasillito
        MuroHuecos(raiz, al, bl, y0, y1, new Vector4(tpb, 1f, 0f, AlturaPuerta));
        Caja(raiz, "Puerta_abierta", new Vector3(XL + tpb + 0.05f, y0 + AlturaPuerta / 2f, ZBL + 0.5f), new Vector3(0.05f, AlturaPuerta - 0.02f, 0.95f), matMadera, 1f, false);
        // donde estaba la puerta, un casillero metálico de doble puerta con lamas horizontales (foto)
        {
            float xa = XL + Grosor / 2f + 0.1f, xb = XL + tpb - 0.15f, zc = ZBL - Grosor / 2f - 0.28f, altoC = 2f;
            float xm = (xa + xb) / 2f, ancho = xb - xa;
            Caja(raiz, "Casillero", new Vector3(xm, y0 + altoC / 2f, zc + 0.02f), new Vector3(ancho, altoC, 0.5f), matNegro, 1f);
            for (int i = 0; i < 2; i++)
            {
                float xh = xa + ancho * (i + 0.5f) / 2f;
                for (float y = 0.12f; y < altoC - 0.08f; y += 0.06f)
                    Caja(raiz, "Casillero_lama", new Vector3(xh, y0 + y, zc - 0.25f), new Vector3(ancho / 2f - 0.1f, 0.025f, 0.02f), matMetal, 1f, false);
                Caja(raiz, "Casillero_manija", new Vector3(xm + (i == 0 ? -0.08f : 0.08f), y0 + 1.05f, zc - 0.28f), new Vector3(0.03f, 0.18f, 0.03f), matMetal, 1f, false);
            }
            Caja(raiz, "Casillero_junta", new Vector3(xm, y0 + altoC / 2f, zc - 0.25f), new Vector3(0.02f, altoC, 0.02f), matNegro, 1f, false);
        }
        // pasillito: muro izquierdo liso, muro derecho con la puerta del depósito
        MuroX(XC0, ZBL, ZV);
        var ad = new Vector2(XC1, ZBR); var bd = new Vector2(XC1, ZV);
        MuroHuecos(raiz, ad, bd, y0, y1, new Vector4(1.0f, 0.9f, 0f, AlturaPuerta));
        PuertaMadera(raiz, ad, bd, 1.0f, 0.9f, y0);
        MuroX(XDep, ZBR, Z1);
        // baño derecho: pared de arriba del vestíbulo con su puerta junto al muro de los cubículos
        var ar = new Vector2(XC1, ZBR); var br = new Vector2(XR, ZBR);
        MuroHuecos(raiz, ar, br, y0, y1, new Vector4(XR - XC1 - 1.1f, 1f, 0f, AlturaPuerta));
        PuertaMadera(raiz, ar, br, XR - XC1 - 1.1f, 1f, y0);
        MuroX(XR, Z0, ZBR);

        // cubículos (tres por baño), con el frente hacia arriba
        void Cubiculos(float xa, float xb)
        {
            const float Fondo = 2f, h0 = 0.15f, h1 = 2.1f;
            float ancho = (xb - xa) / 3f, zf = Z0 + Grosor / 2f + Fondo;
            for (int i = 0; i <= 3; i++)
            {
                float x = xa + i * ancho;
                if (i > 0 && i < 3)
                    Caja(raiz, "Cubiculo_division", new Vector3(x, y0 + (h0 + h1) / 2f, zf - Fondo / 2f), new Vector3(0.04f, h1 - h0, Fondo), matMetal, 1f);
            }
            for (int i = 0; i < 3; i++)
            {
                float xm = xa + (i + 0.5f) * ancho;
                Caja(raiz, "Cubiculo_puerta", new Vector3(xm, y0 + (h0 + h1) / 2f, zf), new Vector3(ancho - 0.5f, h1 - h0, 0.04f), matMetal, 1f, false);
                foreach (float d in new[] { -1f, 1f })
                    Caja(raiz, "Cubiculo_frente", new Vector3(xm + d * (ancho / 2f - 0.12f), y0 + (h0 + h1) / 2f, zf), new Vector3(0.24f, h1 - h0, 0.04f), matMetal, 1f);
                Caja(raiz, "Inodoro", new Vector3(xm, y0 + 0.2f, Z0 + Grosor / 2f + 0.45f), new Vector3(0.4f, 0.4f, 0.6f), matCeramica, 1f);
                Caja(raiz, "Inodoro_tanque", new Vector3(xm, y0 + 0.6f, Z0 + Grosor / 2f + 0.15f), new Vector3(0.45f, 0.4f, 0.2f), matCeramica, 1f, false);
            }
        }
        Cubiculos(Grosor, XL - Grosor / 2f);
        Cubiculos(XR + Grosor / 2f, AnchoEdificio - Grosor);

        // lavamanos con espejo contra la pared del fondo de cada baño
        void Lavamanos(float xa, float xb)
        {
            float zw = Z1, xm = (xa + xb) / 2f, ancho = xb - xa;
            Caja(raiz, "Meson", new Vector3(xm, y0 + 0.85f, zw - 0.28f), new Vector3(ancho, 0.06f, 0.55f), matGranito, 1f);
            Caja(raiz, "Meson_frente", new Vector3(xm, y0 + 0.62f, zw - 0.53f), new Vector3(ancho, 0.4f, 0.04f), matGranito, 1f);
            for (int i = 0; i < 2; i++)
                Caja(raiz, "Lavamanos", new Vector3(xa + ancho * (i + 0.5f) / 2f, y0 + 0.86f, zw - 0.3f), new Vector3(0.45f, 0.04f, 0.35f), matCeramica, 1f, false);
            Caja(raiz, "Espejo", new Vector3(xa + 0.9f, y0 + 1.55f, zw - 0.02f), new Vector3(1.6f, 0.9f, 0.02f), matVidrio, 1f, false);
        }
        // en cada baño el mesón con espejo va en la pared del fondo, frente a la puerta
        Lavamanos(5.1f, 8.1f);
        Lavamanos(XDep + 1.5f, XDep + 4.5f);

        // gabinete contra incendio y basurero en el vestíbulo (foto), y luces
        Caja(raiz, "Gabinete_incendio", new Vector3(12.2f, y0 + 1.3f, ZBR - Grosor / 2f - 0.1f), new Vector3(0.8f, 0.9f, 0.2f), matRojo, 1f);
        Caja(raiz, "Tubo_incendio", new Vector3(11.7f, (y0 + 1.75f + y1) / 2f, ZBR - Grosor / 2f - 0.05f), new Vector3(0.08f, y1 - y0 - 1.75f, 0.08f), matRojo, 1f, false);
        Caja(raiz, "Basurero", new Vector3(11.2f, y0 + 0.4f, ZBR - Grosor / 2f - 0.25f), new Vector3(0.4f, 0.8f, 0.4f), matSilla, 1f);
        foreach (var pz in new[] { new Vector3(11f, 0f, Z0 + 1.6f), new Vector3(3.5f, 0f, Z0 + 3.6f), new Vector3(18.5f, 0f, Z0 + 3.6f), new Vector3((XC0 + XC1) / 2f, 0f, Z0 + 3.6f) })
        {
            Caja(raiz, "Foco", new Vector3(pz.x, y1 - 0.04f, pz.z), new Vector3(0.15f, 0.05f, 1.2f), matFoco, 1f, false);
            var luz = new GameObject("Luz_banos").AddComponent<Light>();
            luz.transform.SetParent(raiz, false);
            luz.transform.position = new Vector3(pz.x, y1 - 0.3f, pz.z);
            luz.type = LightType.Point; luz.range = 6f; luz.intensity = 1f; luz.shadows = LightShadows.None;
        }
    }

    // Escalera de emergencia exterior (agregada para el simulacro): metálica, detrás del anexo de baños.
    // En cada piso 1-4 la puerta del final del pasillito da a un descanso; dos tramos por piso (ida por fuera,
    // vuelta pegada a la pared) bajan hasta el suelo, y un camino de ladrillo lleva a la plaza (punto de encuentro).
    const float AnchoPuertaEmergencia = 1.2f;
    static void EscaleraEmergencia(Transform padre)
    {
        var raiz = new GameObject("Escalera_emergencia").transform;
        raiz.SetParent(padre, false);
        const float Zw = LargoEdificio + 4.75f + Grosor;             // cara exterior del anexo
        const float zA0 = Zw, zA1 = Zw + 1.2f, zB0 = zA1 + 0.1f, zB1 = zB0 + 1.2f;   // carril pegado a la pared y carril de afuera
        const float xD0 = 7.6f, xD1 = 11.2f, huella = 0.26f;
        const int n = 12;                                             // contrahuellas por tramo
        float xM0 = xD1 + (n - 1) * huella, xM1 = xM0 + 1.6f;         // descanso intermedio
        const float esp = 0.08f;

        void Losa(string nombre, float xa, float xb, float y)
            => Caja(raiz, nombre, new Vector3((xa + xb) / 2f, y - 0.1f, (zA0 + zB1) / 2f), new Vector3(xb - xa, 0.2f, zB1 - zA0), matMetal, 1f);

        // llegada al suelo y camino de ladrillo hasta la plaza
        Caja(raiz, "Llegada_suelo", new Vector3((xD0 + xD1) / 2f, -0.05f, (zA0 + zB1) / 2f), new Vector3(xD1 - xD0, 0.1f, zB1 - zA0), matConcreto, 2f);
        Caja(raiz, "Ladrillo_emergencia", new Vector3((-14f + xD0) / 2f, -0.08f, (LargoEdificio + 4f + zB1 + 1f) / 2f), new Vector3(xD0 + 14f, 0.1f, zB1 + 1f - LargoEdificio - 4f), matLadrillo, 1f);

        for (int k = 1; k <= PisosSuperiores; k++)
        {
            float yk = NivelPiso(k), yb = NivelPiso(k - 1), ch = (yk - yb) / (2 * n), ym = yk - n * ch;
            Losa("Descanso_piso" + k, xD0, xD1, yk);
            Losa("Descanso_medio" + k, xM0, xM1, ym);
            // tramo 1 por el carril de afuera, bajando hacia el este
            for (int i = 0; i < n - 1; i++)
                Caja(raiz, "Peldano_emergencia", new Vector3(xD1 + (i + 0.5f) * huella, yk - (i + 1) * ch - esp / 2f, (zB0 + zB1) / 2f), new Vector3(huella, esp, zB1 - zB0), matMetal, 1f);
            // tramo 2 pegado a la pared, volviendo al oeste
            for (int i = 0; i < n - 1; i++)
                Caja(raiz, "Peldano_emergencia", new Vector3(xM0 - (i + 0.5f) * huella, ym - (i + 1) * ch - esp / 2f, (zA0 + zA1) / 2f), new Vector3(huella, esp, zA1 - zA0), matMetal, 1f);
            // largueros inclinados bajo los peldaños
            float run = (n - 1) * huella, rise = (n - 1) * ch, ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg, largo = Mathf.Sqrt(run * run + rise * rise);
            foreach (float z in new[] { zB0 + 0.05f, zB1 - 0.05f })
                Caja(raiz, "Larguero", new Vector3(xD1 + run / 2f, yk - ch - rise / 2f - 0.12f, z), new Vector3(largo, 0.2f, 0.06f), matNegro, 1f, false, Quaternion.Euler(0f, 0f, -ang));
            foreach (float z in new[] { zA0 + 0.05f, zA1 - 0.05f })
                Caja(raiz, "Larguero", new Vector3(xM0 - run / 2f, ym - ch - rise / 2f - 0.12f, z), new Vector3(largo, 0.2f, 0.06f), matNegro, 1f, false, Quaternion.Euler(0f, 0f, ang));
            // barandas: a los dos lados del tramo de afuera, del lado del hueco en el de la pared, y bordes de los descansos
            BarandaInclinada(raiz, new Vector3(xD1, yk, zB1 - 0.05f), new Vector3(xM0, ym, zB1 - 0.05f));
            BarandaInclinada(raiz, new Vector3(xD1, yk, zB0 + 0.03f), new Vector3(xM0, ym, zB0 + 0.03f));
            BarandaInclinada(raiz, new Vector3(xM0, ym, zA1 - 0.03f), new Vector3(xD1, yb, zA1 - 0.03f));
            Baranda(raiz, new Vector2(xD0, zB1), new Vector2(xD1, zB1), yk, new Vector2(0f, -0.05f));
            Baranda(raiz, new Vector2(xD0, zA0), new Vector2(xD0, zB1), yk, new Vector2(0.05f, 0f));
            Baranda(raiz, new Vector2(xM0, zB1), new Vector2(xM1, zB1), ym, new Vector2(0f, -0.05f));
            Baranda(raiz, new Vector2(xM1, zA0), new Vector2(xM1, zB1), ym, new Vector2(-0.05f, 0f));
        }
        // columnas metálicas desde el suelo hasta el último descanso
        float alto = NivelPiso(PisosSuperiores) + 1.1f;
        foreach (float x in new[] { xD0 + 0.08f, xD1, xM0, xM1 - 0.08f })
            Caja(raiz, "Columna_emergencia", new Vector3(x, alto / 2f, zB1 - 0.08f), new Vector3(0.15f, alto, 0.15f), matNegro, 1f);
    }

    // Planta baja detrás del fondo (dibujo del usuario), bajo los baños de los pisos: desde el pasillo trasero
    // se entra sin pared a un vestíbulo de 4 m, y de él salen dos habitaciones, una a cada lado
    static void CuartosTraseros(Transform padre)
    {
        const float Z0 = LargoEdificio, Z1 = Z0 + 4.75f, ZV = Z0 + 3.5f, XV0 = 9f, XV1 = 13f, XM = 11.25f;
        var raiz = new GameObject("PB_cuartos_traseros").transform;
        raiz.SetParent(padre, false);
        float y1 = AlturaPiso, yc = y1 / 2f;
        void MuroX(float x, float za, float zb) => Caja(raiz, "Pared", new Vector3(x, yc, (za + zb) / 2f), new Vector3(Grosor, y1, zb - za), matYeso, 2f);
        void MuroZ(float z, float xa, float xb) => Caja(raiz, "Pared", new Vector3((xa + xb) / 2f, yc, z), new Vector3(xb - xa, y1, Grosor), matYeso, 2f);
        Caja(raiz, "Piso", new Vector3(AnchoEdificio / 2f, 0.01f, (Z0 + Z1) / 2f), new Vector3(AnchoEdificio, 0.02f, Z1 - Z0), matBaldosa, 1f, false);
        // muros exteriores
        MuroX(Grosor / 2f, Z0, Z1);
        MuroX(AnchoEdificio - Grosor / 2f, Z0, Z1);
        MuroZ(Z1 + Grosor / 2f, 0f, AnchoEdificio);
        // vestíbulo: fondo y costados con una puerta de madera hacia cada habitación
        MuroZ(ZV, XV0, XV1);
        foreach (float x in new[] { XV0, XV1 })
        {
            var a = new Vector2(x, Z0); var b = new Vector2(x, ZV);
            MuroHuecos(raiz, a, b, 0f, y1, new Vector4(1.1f, 1f, 0f, AlturaPuerta));
            PuertaMadera(raiz, a, b, 1.1f, 1f, 0f);
        }
        // división entre las dos habitaciones, desde el vestíbulo hasta el fondo
        MuroX(XM, ZV, Z1);
        foreach (var pz in new[] { new Vector3(4.5f, 0f, (Z0 + Z1) / 2f), new Vector3(18f, 0f, (Z0 + Z1) / 2f), new Vector3(11f, 0f, Z0 + 1.7f) })
        {
            Caja(raiz, "Foco", new Vector3(pz.x, y1 - 0.04f, pz.z), new Vector3(0.15f, 0.05f, 1.2f), matFoco, 1f, false);
            var luz = new GameObject("Luz_cuartos").AddComponent<Light>();
            luz.transform.SetParent(raiz, false);
            luz.transform.position = new Vector3(pz.x, y1 - 0.3f, pz.z);
            luz.type = LightType.Point; luz.range = 7f; luz.intensity = 1f; luz.shadows = LightShadows.None;
        }
    }

    // Dos bancas de madera pegadas lado a lado (así van casi siempre en la facultad); p = centro en el piso
    static void BancaDoble(Transform padre, Vector3 p, bool alolargoX)
    {
        Vector3 V(float largo, float lado, float y) => alolargoX ? new Vector3(p.x + largo, p.y + y, p.z + lado) : new Vector3(p.x + lado, p.y + y, p.z + largo);
        Vector3 T(float largo, float h, float lado) => alolargoX ? new Vector3(largo, h, lado) : new Vector3(lado, h, largo);
        foreach (float d in new[] { -0.25f, 0.25f })
        {
            for (int l = 0; l < 3; l++)   // tres listones por banca
                Caja(padre, "Banca_liston", V(0f, d - 0.15f + l * 0.15f, 0.43f), T(2.4f, 0.05f, 0.12f), matMadera, 1f, l == 1);
            foreach (float e in new[] { -1f, 1f })
                Caja(padre, "Banca_pata", V(e, d, 0.2f), T(0.05f, 0.4f, 0.42f), matMetal, 1f, false);
        }
    }

    // Muebles de planta baja: sala de docentes, oficinas, caja, mostrador de la biblioteca, kiosko y sala de espera
    static void MueblesPlantaBaja(Transform padre)
    {
        var raiz = new GameObject("PB_muebles").transform;
        raiz.SetParent(padre, false);
        // Sala de docentes: mesa grande con sillas y, junto al frente, un sofá y dos sillones
        {
            float xm = W / 2f, zm = 11.5f;
            Caja(raiz, "Mesa_docentes", new Vector3(xm, 0.74f, zm), new Vector3(1.4f, 0.05f, 5f), matMadera, 1f);
            foreach (float dz in new[] { -1.8f, 1.8f })
                Caja(raiz, "Mesa_docentes_pie", new Vector3(xm, 0.36f, zm + dz), new Vector3(0.9f, 0.72f, 0.08f), matMetal, 1f, false);
            for (int i = 0; i < 5; i++)
            {
                float z = zm - 2f + i;
                Silla(raiz, new Vector3(xm - 1.05f, 0f, z), -1f, true);
                Silla(raiz, new Vector3(xm + 1.05f, 0f, z), 1f, true);
            }
            Silla(raiz, new Vector3(xm, 0f, zm - 2.95f), -1f);
            Silla(raiz, new Vector3(xm, 0f, zm + 2.95f), 1f);
            Sillon(raiz, new Vector3(xm, 0f, ZF + 0.6f), 2.2f, 1f);
            Sillon(raiz, new Vector3(1.2f, 0f, ZF + 2.3f), 0.9f, 1f);
            Sillon(raiz, new Vector3(W - 1.6f, 0f, ZF + 2.3f), 0.9f, 1f);
            Caja(raiz, "Mesita_centro", new Vector3(xm, 0.22f, ZF + 2.1f), new Vector3(1.1f, 0.44f, 0.6f), matMadera, 1f);
        }
        // oficinas: cuartito junto a la escalera, cuarto junto a la caja, salas 12 y 13 y los dos cuartos traseros
        Oficina(raiz, 0f, true, ZC, ZB, false, true, Grosor, W - Grosor / 2f);
        // cuarto de la galería: es el paso a la caja; solo archivadores contra la pared del pasillo
        for (int i = 0; i < 3; i++)
            Caja(raiz, "Archivador", new Vector3(MC + 1.2f + i * 0.55f, 0.65f, ZC + 0.45f), new Vector3(0.5f, 1.3f, 0.6f), matMetal, 1f);
        Oficina(raiz, 0f, true, 51f, 56f, false, true, Grosor, M - Grosor / 2f);
        Oficina(raiz, 0f, true, 51f, 56f, false, true, M + Grosor / 2f, G - Grosor / 2f);
        Oficina(raiz, 0f, true, LargoEdificio, LargoEdificio + 4.75f, false, true, Grosor, 9f - Grosor / 2f);
        Oficina(raiz, 0f, false, LargoEdificio, LargoEdificio + 4.75f, false, true, AnchoEdificio - Grosor, 13f + Grosor / 2f);
        // caja: escritorio con computadora detrás de la ventanilla
        {
            float x = (W + MC) / 2f, z = ZC + 0.9f;
            Caja(raiz, "Escritorio", new Vector3(x, 0.74f, z), new Vector3(1.6f, 0.04f, 0.6f), matMadera, 1f);
            Caja(raiz, "Monitor", new Vector3(x, 1.02f, z + 0.1f), new Vector3(0.55f, 0.32f, 0.04f), matNegro, 1f, false);
            SillaOficina(raiz, new Vector3(x, 0f, z + 0.75f), 1f);
        }
        // biblioteca: mostrador (caja) a la izquierda al entrar, de la entrada hasta el fondo
        {
            float z = ZEB0 - 1.3f, x0 = Grosor + 0.1f, x1 = G - 2.4f;
            Caja(raiz, "Biblioteca_mostrador", new Vector3((x0 + x1) / 2f, 0.52f, z), new Vector3(x1 - x0, 1.04f, 0.6f), matMadera, 1f);
            Caja(raiz, "Biblioteca_mostrador_tapa", new Vector3((x0 + x1) / 2f, 1.06f, z), new Vector3(x1 - x0 + 0.05f, 0.04f, 0.7f), matGranito, 1f, false);
            // ventanilla de vidrio sobre el mostrador (se atiende a través del vidrio), con una ranura abajo para pasar
            // los libros y parantes cada 2 m con un orificio para hablar
            Caja(raiz, "Biblioteca_vidrio", new Vector3((x0 + x1) / 2f, 1.08f + 0.18f + 0.6f, z), new Vector3(x1 - x0, 1.2f, 0.02f), matVidrio, 0f);
            Caja(raiz, "Biblioteca_vidrio_marco", new Vector3((x0 + x1) / 2f, 1.08f + 0.18f + 1.22f, z), new Vector3(x1 - x0, 0.05f, 0.06f), matMetal, 1f, false);
            Caja(raiz, "Biblioteca_vidrio_marco", new Vector3((x0 + x1) / 2f, 1.08f + 0.17f, z), new Vector3(x1 - x0, 0.03f, 0.06f), matMetal, 1f, false);
            for (float x = x0; x <= x1 + 0.01f; x += 2f)
                Caja(raiz, "Biblioteca_vidrio_parante", new Vector3(Mathf.Min(x, x1), 1.08f + 0.7f, z), new Vector3(0.05f, 1.4f, 0.06f), matMetal, 1f, false);
            for (float x = x0 + 1f; x < x1; x += 2f)
                Caja(raiz, "Biblioteca_orificio", new Vector3(x, 1.08f + 0.18f + 0.45f, z), new Vector3(0.14f, 0.14f, 0.03f), matMetal, 1f, false);
            for (float x = x0 + 1.5f; x < x1 - 1f; x += 4f)
                SillaOficina(raiz, new Vector3(x, 0f, z - 0.8f), 1f);
        }
        // biblioteca: fila de pilares al medio, mesas juntas con sillas frente a frente, pizarra en la pared este
        // (la de la galería) y estantes de libros detrás del mostrador
        {
            foreach (float z in new[] { 32f, 36.2f, 41f, 45.5f, 50f })
                Caja(raiz, "Pilar_biblioteca", new Vector3(M, AlturaPiso / 2f, z), new Vector3(0.5f, AlturaPiso, 0.5f), matYeso, 2f);
            // cinco filas, pegadas a las paredes; frente a la entrada se quita la mesa para dejar el paso despejado
            foreach (float z in new[] { 37.9f, 40.65f, 43.4f, 46.15f, 48.9f })   // la última deja 0,75 m libres hasta la pared
                foreach (var tramo in new[] { new Vector2(Grosor + 0.1f, M - 1.1f), new Vector2(M + 1.1f, G - Grosor / 2f - 0.1f) })
                {
                    if (tramo.x > M && z < ZEB1) continue;   // la primera mesa frente a la entrada
                    float x0 = tramo.x, x1 = tramo.y;
                    if (tramo.x > M && z - 1.2f < ZEB1 + 0.3f) x1 = G - 1.5f;   // no tapar el vestíbulo de la entrada
                    // mesas para 6 (tres por lado), separadas por un paso
                    const float LargoMesa = 2.4f, Paso = 0f;   // dos mesas para 6 pegadas
                    int nm = Mathf.Clamp(Mathf.FloorToInt((x1 - x0 + Paso) / (LargoMesa + Paso)), 1, 2);
                    float inicio = (x0 + x1) / 2f - (nm * LargoMesa + (nm - 1) * Paso) / 2f;
                    for (int m = 0; m < nm; m++)
                    {
                        float ma = inicio + m * (LargoMesa + Paso), xm = ma + LargoMesa / 2f;
                        Caja(raiz, "Mesa_biblioteca", new Vector3(xm, 0.74f, z), new Vector3(LargoMesa, 0.04f, 1.4f), matMesa, 1f);
                        foreach (float x in new[] { ma + 0.1f, ma + LargoMesa - 0.1f })
                            Caja(raiz, "Mesa_biblioteca_pata", new Vector3(x, 0.36f, z), new Vector3(0.05f, 0.72f, 1.3f), matMetal, 1f, false);
                        for (int i = 0; i < 3; i++)
                        {
                            float x = ma + 0.4f + i * 0.8f;
                            Silla(raiz, new Vector3(x, 0f, z - 0.95f), -1f);
                            Silla(raiz, new Vector3(x, 0f, z + 0.95f), 1f);
                        }
                    }
                }
            Caja(raiz, "Pizarra_biblioteca_marco", new Vector3(G - Grosor / 2f - 0.02f, 1.5f, 46.5f), new Vector3(0.03f, 1.3f, 3.1f), matMetal, 1f, false);
            Caja(raiz, "Pizarra_biblioteca", new Vector3(G - Grosor / 2f - 0.04f, 1.5f, 46.5f), new Vector3(0.02f, 1.2f, 3f), matPizarra, 1f, false);
            foreach (float z in new[] { 30f, 32.9f })
                foreach (var tramo in new[] { new Vector2(1f, M - 0.8f), new Vector2(M + 0.8f, G - 1.5f) })
                {
                    float xm = (tramo.x + tramo.y) / 2f, l = tramo.y - tramo.x;
                    Caja(raiz, "Estante_libros", new Vector3(xm, 1f, z), new Vector3(l, 2f, 0.5f), matMadera, 1f);
                    for (int r = 0; r < 4; r++)
                        foreach (float lado in new[] { -0.2f, 0.2f })
                            Caja(raiz, "Libros", new Vector3(xm, 0.3f + r * 0.48f, z + lado), new Vector3(l - 0.2f, 0.28f, 0.12f), r % 2 == 0 ? matRojo : matSilla, 1f, false);
                }
        }
        // kiosko 10: sala de espera, con un sofá pegado a la pared, filas de asientos y una mesita
        {
            Sillon(raiz, new Vector3(6.6f, 0f, 56f + Grosor / 2f + 0.45f), 2.6f, 1f);
            Caja(raiz, "Mesita_espera", new Vector3(6.6f, 0.25f, 58f), new Vector3(1.6f, 0.5f, 0.6f), matMadera, 1f);
            Caja(raiz, "Maceta", new Vector3(M - 0.6f, 0.5f, 56.6f), new Vector3(0.5f, 1f, 0.5f), matAlfombra, 1f);
        }
        // kiosko 11: estante contra la pared que no es de cristal (la de las salas), mostrador con vitrina delante y
        // heladera en la esquina; sin mesas
        {
            float xm = (M + G) / 2f, zw = 56f + Grosor / 2f;
            Caja(raiz, "Kiosko_estante", new Vector3(xm, 1f, zw + 0.2f), new Vector3(6f, 2f, 0.4f), matMadera, 1f);
            Caja(raiz, "Kiosko_heladera", new Vector3(M + 0.8f, 1f, zw + 0.35f), new Vector3(0.8f, 2f, 0.7f), matPizarra, 1f);
            Caja(raiz, "Kiosko_mostrador", new Vector3(xm, 0.52f, zw + 1.6f), new Vector3(5f, 1.04f, 0.6f), matMadera, 1f);
            Caja(raiz, "Kiosko_vitrina", new Vector3(xm, 1.3f, zw + 1.6f), new Vector3(4.6f, 0.5f, 0.5f), matVidrio, 0f, false);
        }
    }

    // Sofá o sillón (ancho a lo largo de x); mira hacia +z si haciaZ = 1
    static void Sillon(Transform padre, Vector3 p, float ancho, float haciaZ)
    {
        Caja(padre, "Sillon_asiento", p + new Vector3(0f, 0.22f, 0f), new Vector3(ancho, 0.44f, 0.8f), matNegro, 1f);
        Caja(padre, "Sillon_respaldo", p + new Vector3(0f, 0.6f, -haciaZ * 0.32f), new Vector3(ancho, 0.5f, 0.18f), matNegro, 1f, false);
        foreach (float d in new[] { -1f, 1f })
            Caja(padre, "Sillon_brazo", p + new Vector3(d * (ancho / 2f - 0.09f), 0.45f, 0f), new Vector3(0.18f, 0.3f, 0.8f), matNegro, 1f, false);
    }

    // ---------- Detalles tomados de las fotos ----------
    static void Detalles(Transform padre)
    {
        var raiz = new GameObject("Detalles").transform;
        raiz.SetParent(padre, false);
        float xGaleria = AnchoEdificio - 0.25f;
        EntradaBiblioteca(raiz);
        CuartosTraseros(raiz);
        MueblesPlantaBaja(raiz);
        // persianas metálicas en el borde este de la terraza del piso 1 (vista del estacionamiento), sobre las grillas del hall
        {
            float xt = AnchoEdificio - 0.1f, y0t = NivelPiso(1), y1t = 2f * AlturaPiso;
            for (float y = y0t + 0.1f; y < y1t - 0.05f; y += 0.12f)
                Caja(raiz, "Persiana_terraza", new Vector3(xt, y, (ZF + ZT) / 2f), new Vector3(0.12f, 0.04f, ZT - ZF), matMetal, 1f, false);
            for (float z = ZF; z <= ZT + 0.01f; z += 5f)
                Caja(raiz, "Persiana_terraza_poste", new Vector3(xt, (y0t + y1t) / 2f, z), new Vector3(0.15f, y1t - y0t, 0.15f), matYeso, 2f);
            var col = new GameObject("Persiana_terraza_colision");
            col.transform.SetParent(raiz, false);
            col.transform.position = new Vector3(xt, (y0t + y1t) / 2f, (ZF + ZT) / 2f);
            col.AddComponent<BoxCollider>().size = new Vector3(0.12f, y1t - y0t, ZT - ZF);
        }
        // marco naranja del frente (foto aérea): franjas en las dos esquinas desde el piso 2 hasta arriba
        foreach (float x in new[] { 0.3f, AnchoEdificio - 0.3f })
        {
            float yb2 = 2f * AlturaPiso, yt2 = (PisosSuperiores + 1) * AlturaPiso + 0.45f;
            Caja(raiz, "Borde_naranja", new Vector3(x, (yb2 + yt2) / 2f, -0.04f), new Vector3(0.6f, yt2 - yb2, 0.08f), matNaranja, 1f, false);
        }
        // rejilla larga en el frente que tapa la columna de ventanas pequeñas, del piso 2 hasta arriba (foto de la entrada)
        {
            float xc = (XP0 + XP1) / 2f, ancho = 2.6f, zr = -0.35f, yb = 2f * AlturaPiso, yt = (PisosSuperiores + 1) * AlturaPiso;
            for (float y = yb + 0.1f; y < yt - 0.05f; y += 0.15f)
                Caja(raiz, "Rejilla_frente", new Vector3(xc, y, zr), new Vector3(ancho, 0.04f, 0.14f), matYeso, 1f, false);
            foreach (float dx in new[] { -1f, 1f })
                Caja(raiz, "Rejilla_frente_marco", new Vector3(xc + dx * (ancho / 2f + 0.06f), (yb + yt) / 2f, zr + 0.1f), new Vector3(0.12f, yt - yb, 0.5f), matYeso, 2f);
        }
        // salida a la plaza al final del pasillo trasero: dos persianas metálicas enrolladas arriba (foto del pasillo),
        // con guías a los lados y un poste al medio; abajo queda el paso libre
        {
            const float z0 = 61f, z1 = 65f, x = 0.1f, yb = 2.7f, yt = AlturaPiso;
            float zm = (z0 + z1) / 2f;
            foreach (float z in new[] { z0 + 0.05f, zm, z1 - 0.05f })
                Caja(raiz, "Persiana_guia", new Vector3(x, yt / 2f, z), new Vector3(0.12f, yt, 0.08f), matMetal, 1f, z == zm);
            foreach (var (za, zb) in new[] { (z0 + 0.1f, zm - 0.05f), (zm + 0.05f, z1 - 0.1f) })
            {
                for (float y = yb; y < yt - 0.05f; y += 0.09f)
                    Caja(raiz, "Persiana_lama", new Vector3(x, y, (za + zb) / 2f), new Vector3(0.04f, 0.07f, zb - za), matMetal, 1f, false);
                Caja(raiz, "Persiana_borde", new Vector3(x, yb - 0.04f, (za + zb) / 2f), new Vector3(0.08f, 0.06f, zb - za), matNucleo, 1f, false);
            }
        }
        // focos fluorescentes largos en el techo de la galería, cada 3 m, con una luz cada 9 m
        float xf = (G + AnchoEdificio) / 2f;
        for (float z = 5.5f; z < LargoEdificio - 4f; z += 3f)
        {
            Caja(raiz, "Foco_galeria", new Vector3(xf, AlturaPiso - 0.04f, z), new Vector3(0.15f, 0.05f, 1.2f), matFoco, 1f, false);
            if (Mathf.Abs((z - 5.5f) % 9f) < 0.01f)
            {
                var luz = new GameObject("Luz_galeria").AddComponent<Light>();
                luz.transform.SetParent(raiz, false);
                luz.transform.position = new Vector3(xf, AlturaPiso - 0.3f, z);
                luz.type = LightType.Point; luz.range = 9f; luz.intensity = 1.2f;
                luz.color = new Color(1f, 0.98f, 0.92f); luz.shadows = LightShadows.None;
            }
        }
        // hojas de madera de las dos puertas de la sala de docentes
        PuertaMadera(raiz, new Vector2(W, ZF), new Vector2(W, ZS), 0.9f, 0.9f, 0f);
        PuertaMadera(raiz, new Vector2(0f, ZS), new Vector2(W, ZS), W - 1.2f, 0.9f, 0f);
        // Pilastras blancas de la galería y del borde del hall hacia el estacionamiento (cada 5 m)
        for (float z = 4f; z <= 60f; z += 5f)
            Caja(raiz, "Pilastra", new Vector3(xGaleria, AlturaPiso / 2f, z), new Vector3(0.5f, AlturaPiso, 0.5f), matYeso, 2f);
        // Grillas metálicas horizontales en la parte alta de los dos primeros cuadrantes del hall (foto 98)
        for (int c = 0; c < 2; c++)
        {
            float z0 = 4f + c * 5f + 0.25f, z1 = z0 + 4.5f;
            for (float y = 2.65f; y < AlturaPiso - 0.05f; y += 0.12f)
                Caja(raiz, "Grilla_hall", new Vector3(xGaleria, y, (z0 + z1) / 2f), new Vector3(0.12f, 0.04f, z1 - z0), matMetal, 1f, false);
        }
        // Dos corchos en la cara del núcleo de ascensores que mira al hall
        float zFrenteAscensor = ZA0 - Grosor / 2f - 0.02f;
        float x0 = X(XA), x1 = X(G);
        for (int i = 0; i < 2; i++)
        {
            float cx = Mathf.Lerp(x0, x1, (i + 0.5f) / 2f);
            Caja(raiz, "Corcho", new Vector3(cx, 1.6f, zFrenteAscensor), new Vector3(1.3f, 1.5f, 0.03f), matCorcho, 1f, false);
        }
        // Bancas de madera del hall: casi siempre van de a dos, pegadas lado a lado (foto)
        float xb1 = H + (AnchoEdificio - H) * 0.25f, xb2 = H + (AnchoEdificio - H) * 0.7f;
        foreach (var b in new[] { new Vector2(xb1, 8f), new Vector2(xb1, 12.5f), new Vector2(xb2, 8f), new Vector2(xb2, 12.5f) })
            BancaDoble(raiz, new Vector3(b.x, 0f, b.y), true);
        // terraza del piso 1 (foto del estudiante): bancas dobles a lo largo de los dos bordes y el pilar blanco
        float yTer = NivelPiso(1);
        foreach (float z in new[] { 6.5f, 11f })
        {
            BancaDoble(raiz, new Vector3(1.4f, yTer, z), false);
            BancaDoble(raiz, new Vector3(AnchoEdificio - 1.4f, yTer, z), false);
        }
        Caja(raiz, "Pilar_terraza", new Vector3(W, (yTer + 2f * AlturaPiso) / 2f, 9f), new Vector3(0.5f, 2f * AlturaPiso - yTer, 0.5f), matYeso, 2f);
        // Murales de doble altura a los lados del pórtico, paralelos entre sí (izq.: computadora; der.: Anonymous)
        Caja(raiz, "Mural_izquierdo", new Vector3(0.15f, AlturaPiso, ZF / 2f), new Vector3(0.3f, AlturaPiso * 2f, 4f), matMuralIzq, 0f);   // pegado al frente de la sala de docentes
        // esquina del lado del estacionamiento: pared plomo de abajo hasta arriba (sin ventanas); el mural derecho
        // solo se ve por dentro del pórtico, pegado a esa pared
        float altoEsquina = (PisosSuperiores + 1) * AlturaPiso;
        Caja(raiz, "Esquina_plomo", new Vector3(AnchoEdificio + 0.07f, altoEsquina / 2f, ZF / 2f), new Vector3(0.26f, altoEsquina, ZF), matNucleo, 2f);
        Caja(raiz, "Mural_derecho", new Vector3(AnchoEdificio - 0.21f, AlturaPiso, ZF / 2f), new Vector3(0.02f, AlturaPiso * 2f, ZF), matMuralDer, 0f, false);
        // Ladrillo de la plaza (oeste y frente izquierdo) y alfombra verde de la entrada
        Caja(raiz, "Ladrillo_plaza", new Vector3(-7f, -0.1f, LargoEdificio / 2f - 4f), new Vector3(14f, 0.1f, LargoEdificio + 8f), matLadrillo, 1f);
        Caja(raiz, "Ladrillo_frente", new Vector3(W / 2f, -0.1f, -4f), new Vector3(W, 0.1f, 8f), matLadrillo, 1f);
        // lado del estacionamiento: franja de 6 m a lo largo de la fachada este y el resto del frente hasta esa esquina
        const float anchoVereda = 6f;
        Caja(raiz, "Ladrillo_estacionamiento", new Vector3(AnchoEdificio + anchoVereda / 2f, -0.1f, (LargoEdificio + 4.85f) / 2f), new Vector3(anchoVereda, 0.1f, LargoEdificio + 4.85f), matLadrillo, 1f);
        Caja(raiz, "Ladrillo_frente_estacionamiento", new Vector3((W + AnchoEdificio + anchoVereda) / 2f, -0.11f, -4f), new Vector3(AnchoEdificio + anchoVereda - W, 0.1f, 8f), matLadrillo, 1f);
        Caja(raiz, "Alfombra_verde", new Vector3((W + H) / 2f, -0.04f, -2f), new Vector3(H - W, 0.08f, 4f), matAlfombra, 1f);
    }

    // ---------- Texturas procedurales y materiales ----------

    static void CrearMateriales()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Texturas")) AssetDatabase.CreateFolder("Assets", "Texturas");
        if (!AssetDatabase.IsValidFolder("Assets/Materiales/FICCT")) AssetDatabase.CreateFolder("Assets/Materiales", "FICCT");

        var texBaldosa = Textura("Baldosa", (x, y) =>
        {
            bool junta = x % 128 < 2 || y % 128 < 2;
            float n = Ruido(x, y, 0.05f) * 0.04f;
            return junta ? new Color(0.62f, 0.62f, 0.6f) : new Color(0.84f + n, 0.84f + n, 0.82f + n);
        });
        var texYeso = Textura("Yeso", (x, y) =>
        {
            float n = Ruido(x, y, 0.08f) * 0.03f + Ruido(x, y, 0.4f) * 0.015f;
            return new Color(0.93f + n, 0.92f + n, 0.89f + n);
        });
        var texConcreto = Textura("Concreto", (x, y) =>
        {
            float n = Ruido(x, y, 0.06f) * 0.06f + Ruido(x, y, 0.5f) * 0.03f;
            return new Color(0.43f + n, 0.44f + n, 0.45f + n);
        });
        var texPavimento = Textura("Pavimento", (x, y) =>
        {
            bool junta = x % 256 < 2 || y % 256 < 2;
            float n = Ruido(x, y, 0.1f) * 0.06f + Ruido(x, y, 0.6f) * 0.03f;
            return junta ? new Color(0.5f, 0.47f, 0.42f) : new Color(0.76f + n, 0.71f + n, 0.62f + n);
        });

        var texGranito = Textura("Granito", (x, y) =>
        {
            float g = 0.62f + Ruido(x, y, 0.9f) * 0.25f + Ruido(x, y, 0.05f) * 0.05f;
            return new Color(g, g, g * 1.01f);
        });
        var texMadera = Textura("Madera", (x, y) =>
        {
            float veta = Mathf.Sin((y + Ruido(x, y, 0.03f) * 40f) * 0.25f) * 0.05f;
            return new Color(0.42f + veta, 0.25f + veta * 0.6f, 0.14f + veta * 0.3f);
        });
        var texCorcho = Textura("Corcho", (x, y) =>
        {
            float n = Ruido(x, y, 0.7f) * 0.18f;
            return new Color(0.74f + n, 0.58f + n, 0.38f + n);
        });
        var texLadrillo = Textura("Ladrillo", (x, y) =>
        {
            int fila = y / 32;
            int xx = x + (fila % 2) * 32;
            bool junta = y % 32 < 3 || xx % 64 < 3;
            float n = Ruido(x, y, 0.2f) * 0.08f + ((xx / 64 + fila) % 3) * 0.03f;
            return junta ? new Color(0.62f, 0.58f, 0.52f) : new Color(0.66f + n, 0.33f + n * 0.5f, 0.24f + n * 0.4f);
        });
        var texAlfombra = Textura("AlfombraVerde", (x, y) =>
        {
            bool linea = x % 8 < 2 || y % 8 < 2;
            float n = Ruido(x, y, 0.1f) * 0.04f;
            return linea ? new Color(0.2f + n, 0.42f + n, 0.33f + n) : new Color(0.27f + n, 0.52f + n, 0.4f + n);
        });
        // Aproximaciones de los murales (sustituibles por fotos frontales)
        var texMuralIzq = Textura("MuralComputadora", (x, y) =>
        {
            bool pista = (x % 32 < 2 && (y / 32) % 3 != 0) || (y % 40 < 2 && (x / 40) % 2 == 0);
            bool nodo = (x % 32 < 5 && y % 40 < 5);
            float dx = (x - 128) / 60f, dy = (y - 140) / 90f;
            bool silueta = dx * dx + dy * dy < 1f && y > 60;
            if (y < 28) return new Color(0.95f, 0.95f, 0.95f);
            if (silueta) return new Color(0.12f, 0.12f, 0.12f);
            return pista || nodo ? new Color(0.35f, 0.8f, 0.35f) : new Color(0.05f, 0.16f, 0.08f);
        });
        var texMuralDer = Textura("MuralAnonymous", (x, y) =>
        {
            float dx = (x - 140) / 55f, dy = (y - 150) / 75f;
            bool mascara = dx * dx + dy * dy < 1f;
            bool cubos = ((x / 24) + (y / 24)) % 5 == 0 && x < 110 && y > 120;
            if (y < 28) return new Color(0.95f, 0.95f, 0.95f);
            if (mascara) return new Color(0.88f, 0.86f, 0.8f);
            if (cubos) return new Color(0.75f, 0.78f, 0.85f);
            return new Color(0.07f + Ruido(x, y, 0.05f) * 0.05f, 0.12f, 0.28f);
        });
        matMuralIzq = Material("Mat_MuralIzquierdo", texMuralIzq, Color.white, false, 0.1f);
        matMuralDer = Material("Mat_MuralDerecho", texMuralDer, Color.white, false, 0.1f);
        matGranito = Material("Mat_Granito", texGranito, Color.white, false, 0.5f);
        matMadera = Material("Mat_Madera", texMadera, Color.white, false, 0.3f);
        matCorcho = Material("Mat_Corcho", texCorcho, Color.white, false, 0.05f);
        matLadrillo = Material("Mat_Ladrillo", texLadrillo, Color.white, false, 0.1f);
        matAlfombra = Material("Mat_AlfombraVerde", texAlfombra, Color.white, false, 0.05f);
        matMetal = Material("Mat_Metal", null, new Color(0.72f, 0.73f, 0.75f), false, 0.7f);
        matBaldosa = Material("Mat_Baldosa", texBaldosa, Color.white, false, 0.35f);
        matYeso = Material("Mat_Yeso", texYeso, Color.white, false, 0.1f);
        matConcreto = Material("Mat_Concreto", texConcreto, Color.white, false, 0.15f);
        matNucleo = Material("Mat_NucleoAscensor", texConcreto, new Color(0.55f, 0.56f, 0.58f), false, 0.15f);   // gris oscuro (foto de los ascensores)
        matAscensor = Material("Mat_PuertaAscensor", null, new Color(0.78f, 0.71f, 0.55f), false, 0.75f);        // acero color champaña
        matPavimento = Material("Mat_Pavimento", texPavimento, Color.white, false, 0.1f);
        matVidrio = Material("Mat_Vidrio", null, new Color(0.65f, 0.85f, 0.95f, 0.25f), true, 0.9f);
        matFoco = Material("Mat_Foco", null, Color.white, false, 0.5f);   // tubo fluorescente del pasillo
        matSilla = Material("Mat_SillaAzul", null, new Color(0.1f, 0.35f, 0.8f), false, 0.55f);
        matCortina = Material("Mat_CortinaAzul", null, new Color(0.12f, 0.18f, 0.42f), false, 0.1f);
        matMesa = Material("Mat_MesaBlanca", null, new Color(0.93f, 0.91f, 0.86f), false, 0.4f);
        matPizarra = Material("Mat_PizarraBlanca", null, Color.white, false, 0.85f);
        matNaranja = Material("Mat_BordeGris", null, new Color(0.6f, 0.61f, 0.63f), false, 0.3f);   // antes era naranja, hoy está pintado de gris
        matNegro = Material("Mat_MetalNegro", null, new Color(0.08f, 0.08f, 0.09f), false, 0.5f);
        matTejado = Material("Mat_TejadoRojizo", null, new Color(0.7f, 0.32f, 0.22f), false, 0.25f);
        matRojo = Material("Mat_RojoIncendio", null, new Color(0.75f, 0.1f, 0.1f), false, 0.6f);
        matCeramica = Material("Mat_Ceramica", null, new Color(0.96f, 0.96f, 0.95f), false, 0.9f);
        matFoco.EnableKeyword("_EMISSION");
        matFoco.SetColor("_EmissionColor", new Color(1f, 0.98f, 0.92f) * 2.5f);
        matFoco.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
    }

    static float Ruido(int x, int y, float f) { return Mathf.PerlinNoise(x * f + 13.1f, y * f + 7.7f) - 0.5f; }

    static Texture2D Textura(string nombre, System.Func<int, int, Color> pixel)
    {
        string ruta = "Assets/Texturas/" + nombre + ".png";
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                tex.SetPixel(x, y, pixel(x, y));
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Material Material(string nombre, Texture2D tex, Color color, bool transparente, float suavidad)
    {
        string ruta = "Assets/Materiales/FICCT/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool nuevo = m == null;
        if (nuevo) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suavidad);
        if (transparente)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }
        if (nuevo) AssetDatabase.CreateAsset(m, ruta);
        EditorUtility.SetDirty(m);
        return m;
    }
}
