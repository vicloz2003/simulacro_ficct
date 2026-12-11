# Simulacro de incendio FICCT

Segundo parcial: simulacro de incendio en primera persona dentro de la FICCT (UAGRM), hecho con Unity 6.4 (6000.4.9f1, URP).

- Escena: `Assets/Scenes/FICCT_PlantaBaja.unity`
- Ejecutable de Windows: `Build/Windows/SimulacroFICCT.exe` (se genera con **Tools > Construir ejecutable Windows**)

## El edificio por fuera

![Vista aérea](Capturas/exterior_aereo.jpg)

| | |
|---|---|
| ![Frente desde la plaza](Capturas/exterior_frente_plaza.jpg) | ![Frente desde el estacionamiento](Capturas/exterior_frente_estacionamiento.jpg) |
| Frente, desde la plaza | Frente, desde el estacionamiento |
| ![Lado de la plaza](Capturas/exterior_lado_plaza.jpg) | ![Lado del estacionamiento](Capturas/exterior_lado_estacionamiento.jpg) |
| Lado de la plaza | Lado del estacionamiento |

![Fondo con la escalera de emergencia](Capturas/exterior_atras.jpg)

Fondo del edificio con la escalera de emergencia exterior (pisos 1 a 4).

Las fotos se vuelven a sacar con `CapturaPlanta.CapturarExterior` (carpeta `Capturas/`).

## Controles

| Tecla | Acción |
|---|---|
| WASD | Caminar |
| Ratón | Mirar |
| Shift | Correr |
| C (mantener) | Agacharse (en el humo se pierde vida más lento) |
| E | Usar: pulsador, extintor, ayudar a un herido, guiar a una persona |
| Clic izquierdo (mantener) | Usar el extintor |
| Enter | Empezar el simulacro |
| R | Reiniciar desde la pantalla de resultados |
| Esc | Salir (en el ejecutable) |

## Cómo se juega

El jugador empieza en el pasillo de aulas del piso 2. A los 8 segundos empieza el fuego en ese pasillo y se propaga a otras zonas. Desde que suena la alarma hay **1 minuto** para llegar al punto de encuentro (zona verde en la plaza, al oeste del edificio).

A los 15 segundos de la alarma se derrumba la escalera principal entre la planta baja y el piso 1. Desde ese momento hay que salir por la escalera de emergencia exterior (puerta roja al final del pasillo de los baños, pisos 1 a 4).

## Misiones

1. **Activar la alarma**: pulsador rojo en la pared del pasillo del piso 2. Si nadie lo usa en 20 s desde que empieza el fuego, la alarma salta sola y la misión queda sin cumplir.
2. **Rescatar a los 3 heridos** (E para que te sigan hasta el punto de encuentro):
   - aula oeste del piso 2, junto al pulsador (un fuego chico tapa la puerta: hay que apagarlo con el extintor);
   - vestíbulo de los baños del piso 2;
   - aula este del piso 1.
3. **Llegar al punto de encuentro** antes de que se acabe el tiempo.

Además hay una persona desorientada en el pasillo del piso 1. Al sonar la alarma se queda quieta hasta que el jugador la guía con E.

Al terminar, la pantalla de resultados muestra si el simulacro fue un éxito o un fracaso, el tiempo de evacuación, los objetivos cumplidos, las personas evacuadas, los heridos rescatados, el puntaje y las penalizaciones. Con R se reinicia.

## Dónde está cada requerimiento

| Requerimiento | Implementación |
|---|---|
| 1. Edificio de 4 pisos, aulas, escalera, patio | `Assets/Editor/GeneradorFICCT.cs`: planta baja + pisos 1 a 4, aulas, auditorio, oficinas, biblioteca, baños, escalera principal; plaza de ladrillo como punto de encuentro |
| 1. Laboratorio | Piso 4, primera aula del lado este (`MobiliarioAula`, parámetro `laboratorio`) |
| 1. Dos salidas, una de emergencia | Entrada principal y salida a la plaza en planta baja; escalera de emergencia exterior (`EscaleraEmergencia` en `GeneradorFICCT.cs`) |
| 1. Colisiones | Todas las paredes y muebles con `BoxCollider`; `Assets/Scripts/LimiteEscenario.cs` devuelve al jugador si sale del escenario |
| 2. 20+ personas con NavMesh | 22 personas en `Assets/Scripts/FICCT/PersonaFICCT.cs`, colocadas por `Assets/Editor/MontarSimulacion.cs` (`Personas`); NavMesh de todo el edificio en `GeneradorFICCT.Generar` |
| 2. Actividad antes de la alarma | `PersonaFICCT.Rutina`: caminan entre el pasillo y las aulas de su piso |
| 2. Comportamientos distintos | Velocidad, tiempo de reacción y ruta al azar (una de cada tres usa la escalera de emergencia); persona desorientada (`Tipo.Desorientada`) |
| 2. Figura de las personas | `Assets/Scripts/FICCT/FiguraPersona.cs`: cuerpo armado con primitivas, colores variados, brazos y piernas que se mueven al caminar |
| 3. Salvar 3 personas con E | `PersonaFICCT` (`Tipo.Herida`, hereda de `Interactuable`); cuenta en `Assets/Scripts/FICCT/GestorPersonas.cs` |
| 3. Misión extra: pulsador | `Assets/Scripts/Simulacion/PulsadorAlarma.cs` + alarma automática en `Assets/Scripts/FICCT/SecuenciaEmergencia.cs` |
| 3. Pantalla de resultados y reinicio | `Assets/Scripts/Simulacion/PantallaResultados.cs` y `GestorSimulacion.Terminar` |
| 4.1 Extintor (raycast + partículas) | `Assets/Scripts/FICCT/Extintor.cs` (recoger con E) y `Assets/Scripts/FICCT/UsoExtintor.cs` (SphereCast + `ParticleSystem`); `Fuego.Apagar` no apaga los fuegos grandes |
| 4.2 Propagación del fuego y del humo | `Assets/Scripts/FICCT/PropagacionFuego.cs` (corrutina que enciende focos nuevos), `Fuego.Crecer` (corrutina), `HumoAmbiente` (niebla que se espesa) |
| 4.2 Humo: más daño de pie que agachado | `Assets/Scripts/Simulacion/ExposicionJugador.cs` (factor 0,3 agachado) + `ControladorPrimeraPersona.Agachado` + `SaludJugador.RecibirDanio` |
| 4.3 Ruta bloqueada con NavMeshObstacle carve | Derrumbe en la escalera principal: `BloqueoRuta` + `NavMeshObstacle` (carve), lo dispara `SecuenciaEmergencia`; las personas piden ruta cada 0,5 s y bajan por la escalera de emergencia |
| 4.4 Señales con Shader Graph | `Assets/Materiales/SG_Senal.shadergraph` + `Assets/Scripts/Interaccion/SenalEstado.cs` (`MostrarNormal`, `MostrarEmergencia`, `MostrarBloqueada`) |
| 4.4 Corte de luces | `Assets/Scripts/FICCT/CorteLuces.cs` (apaga las luces normales y los focos) y `Assets/Scripts/Ambiente/ControladorIluminacion.cs` (luces rojas y Volume de emergencia) |

## Origen del código

- **Base del docente**: proyecto de clase (`ControladorPrimeraPersona`, `LimiteEscenario`, `Emergencia/*`) y el proyecto del tutorial [simulador-evacuacion-unity](https://github.com/kenjikv/simulador-evacuacion-unity) (`Interaccion/*`, `Simulacion/*`, `Ambiente/*`, `SG_Senal`, pictograma de salida). Los cambios hechos a esos scripts están marcados con el comentario «agregado».
- **Propio**: `Assets/Scripts/FICCT/*`, `Assets/Editor/GeneradorFICCT.cs` (arma el edificio desde código, a partir de fotos y planos del edificio real), `Assets/Editor/MontarSimulacion.cs` (coloca la simulación en la escena) y `Assets/Editor/ConstruirBuild.cs`.

Para volver a generar la escena: **Tools > Generar FICCT**.
