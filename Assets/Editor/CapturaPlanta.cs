using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Renderiza vistas de la planta baja a PNG, para revisar la escena sin abrir el editor.
public static class CapturaPlanta
{
    public static void Capturar()
    {
        string carpeta = System.Environment.GetEnvironmentVariable("CAPTURA_DIR");
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT_PlantaBaja.unity");
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
        var hud = GameObject.Find("HUD"); if (hud != null) hud.SetActive(false);

        var techos = GameObject.Find("Techos");
        if (techos != null) techos.SetActive(false);
        Foto(carpeta + "/cenital.png", 800, 1200, new Vector3(10f, 40f, 32.5f), Quaternion.Euler(90f, 0f, 0f), true, 36f);
        if (techos != null) techos.SetActive(true);

        Foto(carpeta + "/entrada.png", 1280, 720, new Vector3(10.45f, 1.65f, -3f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/como_foto105.png", 1280, 720, new Vector3(11.5f, 1.65f, -2f), Quaternion.Euler(-8f, -25f, 0f), false, 0f);
        Foto(carpeta + "/barandas.png", 1280, 720, new Vector3(10.45f, 1.65f, -6f), Quaternion.Euler(-18f, 0f, 0f), false, 0f);
        Foto(carpeta + "/mural_derecho.png", 1280, 720, new Vector3(9f, 1.65f, -1f), Quaternion.Euler(-10f, 70f, 0f), false, 0f);
        Foto(carpeta + "/como_foto97.png", 1280, 720, new Vector3(10.45f, 1.65f, 5f), Quaternion.Euler(2f, 3f, 0f), false, 0f);
        Foto(carpeta + "/como_foto98.png", 1280, 720, new Vector3(13f, 1.65f, 9f), Quaternion.Euler(3f, 90f, 0f), false, 0f);
        Foto(carpeta + "/como_foto89.png", 1280, 720, new Vector3(11.5f, 1.65f, 12f), Quaternion.Euler(3f, -28f, 0f), false, 0f);
        Foto(carpeta + "/como_foto81.png", 1280, 720, new Vector3(6.5f, 1.65f, 8f), Quaternion.Euler(3f, 18f, 0f), false, 0f);
        Foto(carpeta + "/escalera.png", 1280, 720, new Vector3(11.2f, 1.65f, 20.7f), Quaternion.Euler(10f, -90f, 0f), false, 0f);
        Foto(carpeta + "/caja.png", 1280, 720, new Vector3(10.45f, 1.65f, 18f), Quaternion.Euler(5f, -15f, 0f), false, 0f);
        Foto(carpeta + "/puerta_caja.png", 1280, 720, new Vector3(11f, 1.65f, 19.6f), Quaternion.Euler(5f, -40f, 0f), false, 0f);
        Foto(carpeta + "/descanso.png", 1280, 720, new Vector3(2.4f, 2.3f + 1.65f, 19.1f), Quaternion.Euler(12f, 0f, 0f), false, 0f);
        Foto(carpeta + "/ascensor.png", 1280, 720, new Vector3(9.6f, 1.65f, 21.1f), Quaternion.Euler(3f, 90f, 0f), false, 0f);
        Foto(carpeta + "/salida_ascensor_p1.png", 1280, 720, new Vector3(11.8f, 4.3f + 1.65f, 21.1f), Quaternion.Euler(5f, -90f, 0f), false, 0f);
        Foto(carpeta + "/lateral_oeste.png", 1280, 720, new Vector3(-28f, 11f, 22f), Quaternion.Euler(5f, 90f, 0f), false, 0f);
        Foto(carpeta + "/terraza.png", 1280, 720, new Vector3(10.45f, 4.3f + 1.65f, 13.3f), Quaternion.Euler(8f, 180f, 0f), false, 0f);
        Foto(carpeta + "/terraza_pared.png", 1280, 720, new Vector3(10.45f, 4.3f + 1.65f, 5f), Quaternion.Euler(3f, 0f, 0f), false, 0f);
        Foto(carpeta + "/piso1_u_delante.png", 1280, 720, new Vector3(9.8f, 4.3f + 1.65f, 18.5f), Quaternion.Euler(5f, 80f, 0f), false, 0f);
        Foto(carpeta + "/piso1_u_detras.png", 1280, 720, new Vector3(10.4f, 4.3f + 1.65f, 26.5f), Quaternion.Euler(5f, 120f, 0f), false, 0f);
        Foto(carpeta + "/piso1_habitaciones.png", 1280, 720, new Vector3(10.45f, 4.3f + 1.65f, 12.5f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/piso1_pasillo.png", 1280, 720, new Vector3(10.25f, 4.3f + 1.65f, 14.8f), Quaternion.Euler(3f, 10f, 0f), false, 0f);
        Foto(carpeta + "/piso1_aulas_pasillo.png", 1280, 720, new Vector3(11f, 4.3f + 1.65f, 24.5f), Quaternion.Euler(3f, 0f, 0f), false, 0f);
        Foto(carpeta + "/piso1_puertas.png", 1280, 720, new Vector3(11f, 4.3f + 1.65f, 34f), Quaternion.Euler(3f, -35f, 0f), false, 0f);
        Foto(carpeta + "/piso1_aula.png", 1280, 720, new Vector3(16f, 4.3f + 1.65f, 27f), Quaternion.Euler(3f, 30f, 0f), false, 0f);
        Foto(carpeta + "/piso1_ventana_escalera.png", 1280, 720, new Vector3(8.4f, 4.3f + 1.65f, 20.5f), Quaternion.Euler(5f, -70f, 0f), false, 0f);
        Foto(carpeta + "/descanso_saliente.png", 1280, 720, new Vector3(2.5f, 6.3f + 1.65f, 21.6f), Quaternion.Euler(5f, -60f, 0f), false, 0f);
        Foto(carpeta + "/saliente_dentro.png", 1280, 720, new Vector3(-0.6f, 6.3f + 1.65f, 20f), Quaternion.Euler(0f, 0f, 0f), false, 0f);
        Foto(carpeta + "/saliente_frente.png", 1280, 720, new Vector3(-9f, 2f, 8f), Quaternion.Euler(-15f, 25f, 0f), false, 0f);
        Foto(carpeta + "/descanso_pb.png", 1280, 720, new Vector3(3.5f, 2.15f + 1.65f, 21.6f), Quaternion.Euler(5f, -80f, 0f), false, 0f);
        Foto(carpeta + "/piso2_u.png", 1280, 720, new Vector3(9.8f, 8.3f + 1.65f, 17.8f), Quaternion.Euler(5f, 75f, 0f), false, 0f);
        Foto(carpeta + "/piso2_aula3_izq.png", 1280, 720, new Vector3(4.5f, 8.3f + 1.65f, 55f), Quaternion.Euler(3f, 150f, 0f), false, 0f);
        Foto(carpeta + "/piso1_fachada.png", 1280, 720, new Vector3(-7f, 3f, 38f), Quaternion.Euler(-12f, 165f, 0f), false, 0f);
        Foto(carpeta + "/piso1_aula_puerta.png", 1280, 720, new Vector3(4f, 4.3f + 1.65f, 34f), Quaternion.Euler(3f, 60f, 0f), false, 0f);
        Foto(carpeta + "/piso1_descanso.png", 1280, 720, new Vector3(12f, 4.3f + 1.65f, 51f), Quaternion.Euler(3f, -50f, 0f), false, 0f);
        Foto(carpeta + "/piso1_subir_escalera.png", 1280, 720, new Vector3(6f, 4.3f + 1.65f, 23.5f), Quaternion.Euler(3f, 90f, 0f), false, 0f);
        // Planta del piso 1 vista desde arriba (sin los pisos de encima)
        if (techos != null)
        {
            foreach (int piso in new[] { 1, 2, 3 })
            {
                var ocultos = new System.Collections.Generic.List<GameObject>();
                foreach (Transform t in techos.transform)
                {
                    bool arriba = t.name.StartsWith("Techo") || t.name.StartsWith("Ventana") || t.name.StartsWith("Nucleo");
                    for (int k = piso + 1; k <= 4; k++) if (t.name.StartsWith("Piso" + k)) arriba = true;
                    if (arriba) { t.gameObject.SetActive(false); ocultos.Add(t.gameObject); }
                }
                Foto(carpeta + "/planta_piso" + piso + ".png", 800, 1200, new Vector3(11.25f, 40f, 37f), Quaternion.Euler(90f, 0f, 0f), true, 37f);
                foreach (var o in ocultos) o.SetActive(true);
            }
        }
        Foto(carpeta + "/piso2_escalera_madera.png", 1280, 720, new Vector3(11f, 8.3f + 1.65f, 16.8f), Quaternion.Euler(12f, 180f, 0f), false, 0f);
        Foto(carpeta + "/piso2_escalera_frente.png", 1280, 720, new Vector3(11.2f, 8.3f + 1.65f, 7.4f), Quaternion.Euler(-8f, -10f, 0f), false, 0f);
        Foto(carpeta + "/piso3_paso.png", 1280, 720, new Vector3(12.2f, 12.3f + 1.65f, 7.5f), Quaternion.Euler(10f, -10f, 0f), false, 0f);
        Foto(carpeta + "/piso4_auditorio.png", 1280, 720, new Vector3(11f, 16.3f + 1.65f, 16.5f), Quaternion.Euler(5f, 180f, 0f), false, 0f);
        Foto(carpeta + "/azotea.png", 1280, 720, new Vector3(16f, 20.3f + 1.65f, 30f), Quaternion.Euler(5f, -125f, 0f), false, 0f);
        Foto(carpeta + "/piso4_escalera.png", 1280, 720, new Vector3(8.4f, 16.3f + 1.65f, 20.5f), Quaternion.Euler(-15f, -70f, 0f), false, 0f);
        Foto(carpeta + "/fachada_plaza.png", 1280, 720, new Vector3(-14f, 1.7f, -4f), Quaternion.Euler(-12f, 30f, 0f), false, 0f);
        Foto(carpeta + "/fachada_plaza_fondo.png", 1280, 720, new Vector3(-12f, 1.7f, 62f), Quaternion.Euler(-12f, 160f, 0f), false, 0f);
        Foto(carpeta + "/aula_oeste.png", 1280, 720, new Vector3(4.5f, 8.3f + 1.65f, 34.8f), Quaternion.Euler(8f, 180f, 0f), false, 0f);
        Foto(carpeta + "/aula_este.png", 1280, 720, new Vector3(17.7f, 4.3f + 1.65f, 34.6f), Quaternion.Euler(8f, 180f, 0f), false, 0f);
        Foto(carpeta + "/aula_oeste2.png", 1280, 720, new Vector3(4.5f, 8.3f + 1.65f, 36.6f), Quaternion.Euler(8f, 0f, 0f), false, 0f);
        Foto(carpeta + "/biblioteca_entrada.png", 1280, 720, new Vector3(21.6f, 1.65f, 33f), Quaternion.Euler(3f, -25f, 0f), false, 0f);
        Foto(carpeta + "/docentes_puerta.png", 1280, 720, new Vector3(11.8f, 1.65f, 10f), Quaternion.Euler(3f, -145f, 0f), false, 0f);
        Foto(carpeta + "/piso1_reja.png", 1280, 720, new Vector3(11.5f, 4.3f + 1.65f, 20.5f), Quaternion.Euler(5f, -80f, 0f), false, 0f);
        Foto(carpeta + "/banos_pasillo.png", 1280, 720, new Vector3(11f, 4.3f + 1.65f, 58f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/banos_dentro.png", 1280, 720, new Vector3(5.2f, 4.3f + 1.65f, 67.8f), Quaternion.Euler(12f, 40f, 0f), false, 0f);
        Foto(carpeta + "/kiosko_plaza.png", 1280, 720, new Vector3(-6f, 1.65f, 55f), Quaternion.Euler(3f, 70f, 0f), false, 0f);
        Foto(carpeta + "/sala11_puerta.png", 1280, 720, new Vector3(20.9f, 1.65f, 52.5f), Quaternion.Euler(3f, -12f, 0f), false, 0f);
        Foto(carpeta + "/salida_plaza.png", 1280, 720, new Vector3(19f, 1.65f, 63f), Quaternion.Euler(3f, -90f, 0f), false, 0f);
        Foto(carpeta + "/piso3_banos.png", 1280, 720, new Vector3(11f, 12.3f + 1.65f, 60f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/cuartos_traseros.png", 1280, 720, new Vector3(11f, 1.65f, 62f), Quaternion.Euler(3f, 0f, 0f), false, 0f);
        Foto(carpeta + "/cuartos_izq.png", 1280, 720, new Vector3(1.5f, 1.65f, 65.8f), Quaternion.Euler(3f, 60f, 0f), false, 0f);
        Foto(carpeta + "/bancas_hall.png", 1280, 720, new Vector3(15f, 1.65f, 20f), Quaternion.Euler(12f, 170f, 0f), false, 0f);
        Foto(carpeta + "/fachada_estacionamiento.png", 1280, 720, new Vector3(40f, 2f, -6f), Quaternion.Euler(-14f, -50f, 0f), false, 0f);
        Foto(carpeta + "/terraza_bancas.png", 1280, 720, new Vector3(6f, 4.3f + 1.65f, 4.6f), Quaternion.Euler(8f, 10f, 0f), false, 0f);
        Foto(carpeta + "/descanso_bancas.png", 1280, 720, new Vector3(10.5f, 4.3f + 1.65f, 57f), Quaternion.Euler(10f, -40f, 0f), false, 0f);
        Foto(carpeta + "/piso2_puertas_pasillo.png", 1280, 720, new Vector3(11f, 8.3f + 1.65f, 20.5f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/frente_edificio.png", 1280, 720, new Vector3(11.25f, 2f, -28f), Quaternion.Euler(-18f, 0f, 0f), false, 0f);
        Foto(carpeta + "/frente_piso4.png", 1280, 720, new Vector3(11.25f, 14f, -9f), Quaternion.Euler(-12f, 0f, 0f), false, 0f);
        Foto(carpeta + "/tejado_aereo.png", 1280, 720, new Vector3(-25f, 45f, -20f), Quaternion.Euler(35f, 45f, 0f), false, 0f);
        Foto(carpeta + "/casillero.png", 1280, 720, new Vector3(9.6f, 4.3f + 1.65f, 65.5f), Quaternion.Euler(8f, -45f, 0f), false, 0f);
        Foto(carpeta + "/auditorio_puerta.png", 1280, 720, new Vector3(11f, 16.3f + 1.65f, 22f), Quaternion.Euler(3f, 180f, 0f), false, 0f);
        Foto(carpeta + "/oficina_piso2.png", 1280, 720, new Vector3(20.5f, 8.3f + 1.65f, 10.3f), Quaternion.Euler(15f, -150f, 0f), false, 0f);
        Foto(carpeta + "/auditorio_pupitres.png", 1280, 720, new Vector3(2f, 16.3f + 2.2f, 1f), Quaternion.Euler(15f, 60f, 0f), false, 0f);
        Foto(carpeta + "/docentes_muebles.png", 1280, 720, new Vector3(8.3f, 2.2f, 16.8f), Quaternion.Euler(20f, -150f, 0f), false, 0f);
        Foto(carpeta + "/biblioteca_mostrador.png", 1280, 720, new Vector3(16.5f, 1.7f, 38.3f), Quaternion.Euler(10f, -100f, 0f), false, 0f);
        Foto(carpeta + "/kiosko_dentro.png", 1280, 720, new Vector3(8.5f, 1.7f, 60.4f), Quaternion.Euler(10f, -140f, 0f), false, 0f);
        Foto(carpeta + "/oficina_ascensor.png", 1280, 720, new Vector3(19f, 8.3f + 1.65f, 24.8f), Quaternion.Euler(15f, 140f, 0f), false, 0f);
        Foto(carpeta + "/kiosko11.png", 1280, 720, new Vector3(17.6f, 1.7f, 60.5f), Quaternion.Euler(10f, -140f, 0f), false, 0f);
        Foto(carpeta + "/biblioteca_vidrio.png", 1280, 720, new Vector3(9f, 1.7f, 40f), Quaternion.Euler(8f, 200f, 0f), false, 0f);
        Foto(carpeta + "/biblioteca_galeria.png", 1280, 720, new Vector3(21f, 1.7f, 27f), Quaternion.Euler(0f, -15f, 0f), false, 0f);
        Foto(carpeta + "/caja_acceso.png", 1280, 720, new Vector3(17.5f, 1.7f, 27f), Quaternion.Euler(5f, -90f, 0f), false, 0f);
        Foto(carpeta + "/biblioteca_mesas.png", 1280, 720, new Vector3(1f, 2.2f, 50.3f), Quaternion.Euler(15f, 120f, 0f), false, 0f);
        Foto(carpeta + "/inicio_jugador.png", 1280, 720, new Vector3(11f, 10f, 27.1f), Quaternion.Euler(5f, -10f, 0f), false, 0f);
        Foto(carpeta + "/personas_piso2.png", 1280, 720, new Vector3(11f, 10f, 27.1f), Quaternion.Euler(8f, 0f, 0f), false, 0f);
        Foto(carpeta + "/personas_pb.png", 1280, 720, new Vector3(20.5f, 1.7f, 20f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/herida_piso2.png", 1280, 720, new Vector3(8f, 9.9f, 35f), Quaternion.Euler(25f, -140f, 0f), false, 0f);
        Foto(carpeta + "/senal_emergencia.png", 1280, 720, new Vector3(11f, 10f, 56f), Quaternion.Euler(-3f, 0f, 0f), false, 0f);
        Foto(carpeta + "/senal_escalera.png", 1280, 720, new Vector3(11f, 10f, 31f), Quaternion.Euler(-3f, 180f, 0f), false, 0f);
        Foto(carpeta + "/laboratorio.png", 1280, 720, new Vector3(14.5f, 18.3f, 35.5f), Quaternion.Euler(25f, 150f, 0f), false, 0f);
        Foto(carpeta + "/extintor.png", 1280, 720, new Vector3(10.5f, 10f, 27.5f), Quaternion.Euler(15f, 50f, 0f), false, 0f);
        Foto(carpeta + "/placa_piso2.png", 1280, 720, new Vector3(5f, 10f, 20f), Quaternion.Euler(0f, 20f, 0f), false, 0f);
        Foto(carpeta + "/placa_piso1.png", 1280, 720, new Vector3(5f, 6f, 20f), Quaternion.Euler(0f, 20f, 0f), false, 0f);
        Foto(carpeta + "/placa_pb.png", 1280, 720, new Vector3(5f, 1.7f, 19f), Quaternion.Euler(0f, 0f, 0f), false, 0f);
        Foto(carpeta + "/emergencia_exterior.png", 1280, 720, new Vector3(-6f, 9f, 84f), Quaternion.Euler(15f, 140f, 0f), false, 0f);
        Foto(carpeta + "/emergencia_puerta.png", 1280, 720, new Vector3(9.4f, 9.6f, 67f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/emergencia_descanso.png", 1280, 720, new Vector3(8.4f, 9.9f, 71f), Quaternion.Euler(25f, 90f, 0f), false, 0f);
        Foto(carpeta + "/galeria.png", 1280, 720, new Vector3(18f, 1.65f, 21f), Quaternion.Euler(5f, 0f, 0f), false, 0f);
        Foto(carpeta + "/hall.png", 1280, 720, new Vector3(5.5f, 1.65f, 3f), Quaternion.Euler(5f, 50f, 0f), false, 0f);
        Debug.Log("FICCT: capturas guardadas");
    }

    // Fotos del edificio por fuera para el README (carpeta Capturas en la raíz del repositorio).
    public static void CapturarExterior()
    {
        string carpeta = System.IO.Path.GetFullPath("Capturas");
        System.IO.Directory.CreateDirectory(carpeta);
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT_PlantaBaja.unity");
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
        var hud = GameObject.Find("HUD"); if (hud != null) hud.SetActive(false);
        // en el editor las luces rojas y las del fuego están prendidas (en el juego se encienden con la emergencia)
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.name == "Luz_emergencia" || l.GetComponentInParent<Fuego>() != null) l.enabled = false;
        var zona = GameObject.Find("Zona_segura"); if (zona != null) zona.SetActive(false);
        campoVision = 50f;
        Foto(carpeta + "/exterior_frente_plaza.jpg", 1920, 1080, new Vector3(-24f, 9f, -24f), Quaternion.Euler(8f, 42f, 0f), false, 0f);
        Foto(carpeta + "/exterior_frente_estacionamiento.jpg", 1920, 1080, new Vector3(46f, 9f, -24f), Quaternion.Euler(8f, -42f, 0f), false, 0f);
        Foto(carpeta + "/exterior_lado_plaza.jpg", 1920, 1080, new Vector3(-62f, 11f, 35f), Quaternion.Euler(5f, 90f, 0f), false, 0f);
        Foto(carpeta + "/exterior_aereo.jpg", 1920, 1080, new Vector3(-38f, 48f, -30f), Quaternion.Euler(33f, 42f, 0f), false, 0f);
        Foto(carpeta + "/exterior_atras.jpg", 1920, 1080, new Vector3(-14f, 10f, 100f), Quaternion.Euler(6f, 150f, 0f), false, 0f);
        campoVision = 65f;
        Debug.Log("FICCT: fotos exteriores en " + carpeta);
    }

    // Toma desde los ojos del jugador en el pasillo del piso 2, con la emergencia en marcha:
    // fuegos encendidos, luces normales cortadas, luces rojas, letreros en verde y extintor en la mano
    public static void CapturarJuego()
    {
        string carpeta = System.Environment.GetEnvironmentVariable("CAPTURA_DIR");
        if (string.IsNullOrEmpty(carpeta)) carpeta = System.IO.Path.GetFullPath("Capturas");
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT_PlantaBaja.unity");
        var jugador = Object.FindFirstObjectByType<ControladorPrimeraPersona>();
        var camara = jugador.GetComponentInChildren<Camera>();
        Object.FindFirstObjectByType<CorteLuces>().Cortar();
        Object.FindFirstObjectByType<ControladorIluminacion>().ActivarEmergencia();
        foreach (var senal in Object.FindObjectsByType<SenalEstado>(FindObjectsSortMode.None))
        {
            var panel = new SerializedObject(senal).FindProperty("panel").objectReferenceValue as Renderer;
            if (panel == null) continue;
            var bloque = new MaterialPropertyBlock();
            bloque.SetColor("_ColorBase", new Color(0.1f, 0.7f, 0.25f));
            bloque.SetFloat("_Pulso", 0f);
            panel.SetPropertyBlock(bloque);
        }
        foreach (var f in Object.FindObjectsByType<Fuego>(FindObjectsSortMode.None))
        {
            bool visible = f.name == "Fuego_pasillo_piso2" || f.name == "Fuego_puerta_aula_piso2";
            foreach (var ps in f.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (visible) ps.Simulate(3f, true, true); else ps.Clear();
            }
            foreach (var l in f.GetComponentsInChildren<Light>(true)) l.enabled = visible;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.25f, 0.22f, 0.2f);
        RenderSettings.fogDensity = 0.03f;
        var mano = camara.transform.Find("Extintor_en_mano");
        if (mano != null)
        {
            mano.gameObject.SetActive(true);
            foreach (var ps in mano.GetComponentsInChildren<ParticleSystem>(true)) ps.Simulate(1.2f, true, true);
        }
        {
            jugador.transform.rotation = Quaternion.identity;
            camara.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            camara.targetTexture = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            camara.enabled = true;
            camara.Render();
            RenderTexture.active = camara.targetTexture;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            System.IO.File.WriteAllBytes(carpeta + "/juego_fuego.jpg", tex.EncodeToJPG(88));
            RenderTexture.active = null;
        }
        Debug.Log("FICCT: tomas del juego en " + carpeta);
    }

    public static void CapturarFlecha()
    {
        string carpeta = System.Environment.GetEnvironmentVariable("CAPTURA_DIR");
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT_PlantaBaja.unity");
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
        var hud = GameObject.Find("HUD"); if (hud != null) hud.SetActive(false);
        foreach (var p in Object.FindObjectsByType<PersonaFICCT>(FindObjectsSortMode.None))
        {
            if (p.TipoPersona != PersonaFICCT.Tipo.Herida) continue;
            foreach (Transform hijo in p.transform)
                if (hijo.name == "Flecha_ayuda" || hijo.name == "Cartel_ayuda") hijo.gameObject.SetActive(true);
        }
        // herida del piso 2 en el vestíbulo de los baños (11.2, y2, 66.4)
        Foto(carpeta + "/flecha_herida.png", 1280, 720, new Vector3(11.2f, 8.3f + 1.7f, 61.5f), Quaternion.Euler(8f, 0f, 0f), false, 0f);
        // desde el pasillo del piso 2: la herida del aula queda detrás de la pared
        var ojo = new Vector3(11f, 8.3f + 1.7f, 42f);
        Foto(carpeta + "/flecha_tras_pared.png", 1280, 720, ojo, Quaternion.LookRotation(new Vector3(5.8f, 8.3f + 1.8f, 32f) - ojo), false, 0f);
    }

    static float campoVision = 65f;

    static void Foto(string ruta, int w, int h, Vector3 pos, Quaternion rot, bool orto, float tam)
    {
        var go = new GameObject("CamaraCaptura");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = orto;
        if (orto) cam.orthographicSize = tam; else cam.fieldOfView = campoVision;
        cam.transform.SetPositionAndRotation(pos, rot);
        if (orto) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.white; }
        cam.nearClipPlane = 0.05f;
        var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.aspect = (float)w / h;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        System.IO.File.WriteAllBytes(ruta, ruta.EndsWith(".jpg") ? tex.EncodeToJPG(88) : tex.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
}
