# Simulacro de incendio FICCT

Segundo parcial: simulacro de incendio en primera persona dentro de la FICCT (UAGRM), hecho con Unity 6.4 (6000.4.9f1, URP).

- Escena: `Assets/Scenes/FICCT_PlantaBaja.unity`
- Ejecutable para Windows: [SimulacroFICCT_Windows.zip](https://github.com/vicloz2003/simulacro_ficct/releases/download/v1.0/SimulacroFICCT_Windows.zip) (release v1.0). Descomprimir y abrir `SimulacroFICCT.exe`, no necesita Unity.
- Video de una partida completa (2 min): [Video_partida_completa.mp4](https://github.com/vicloz2003/simulacro_ficct/releases/download/v1.0/Video_partida_completa.mp4)

## El edificio por fuera

![Vista aérea](Capturas/exterior_aereo.jpg)

| | |
|---|---|
| ![Frente desde la plaza](Capturas/exterior_frente_plaza.jpg) | ![Frente desde el estacionamiento](Capturas/exterior_frente_estacionamiento.jpg) |
| Frente, desde la plaza | Frente, desde el estacionamiento |
| ![Lado de la plaza](Capturas/exterior_lado_plaza.jpg) | ![Fondo con la escalera de emergencia](Capturas/exterior_atras.jpg) |
| Lado de la plaza | Fondo, con la escalera de emergencia exterior |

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

![Fuego en el pasillo del piso 2, con las luces de emergencia y el extintor en la mano](Capturas/juego_fuego.jpg)

El jugador empieza en el pasillo de aulas del piso 2. A los 8 segundos empieza el fuego en ese pasillo y se propaga a otras zonas. Desde que suena la alarma hay **3 minutos** para llegar al punto de encuentro (zona verde en la plaza, al oeste del edificio).

A los 15 segundos de la alarma se derrumba la escalera principal entre la planta baja y el piso 1. El letrero de la escalera principal del piso 1 pasa a rojo con «SALIDA BLOQUEADA»: desde los pisos de arriba se puede bajar por la escalera principal hasta el piso 1, y desde ahí hay que salir por la escalera de emergencia exterior (puerta roja al fondo del pasillo).

## Misiones

1. **Activar la alarma**: pulsador rojo en la pared del pasillo del piso 2. Si nadie lo usa en 20 s desde que empieza el fuego, la alarma salta sola y la misión queda sin cumplir.
2. **Rescatar a las 4 personas heridas o atrapadas** (el enunciado pide al menos 3): hay que acercarse, pulsar E y llevarlas hasta el punto de encuentro (te siguen). Cada una tiene una flecha amarilla sobre la cabeza:
   - piso 2: herida sentada en el aula que queda detrás del pulsador (un fuego chico tapa la puerta: hay que apagarlo con el extintor);
   - piso 2: herida en la segunda aula del otro lado del pasillo (frente al pulsador), a mitad del pasillo;
   - piso 1: herida en la primera aula a la derecha al salir de la escalera principal;
   - piso 1: persona atrapada en la puerta de vidrio de la terraza (al frente, pasando la escalera principal); al sonar la alarma se paraliza y no sale sola.
3. **Llegar al punto de encuentro** antes de que se acabe el tiempo.

Al terminar, la pantalla de resultados muestra si el simulacro fue un éxito o un fracaso, el tiempo de evacuación, los objetivos cumplidos, las personas salvadas por el jugador, las evacuadas en total, el puntaje y las penalizaciones. Con R se reinicia.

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
| 3. Salvar al menos 3 personas heridas o atrapadas con E (hay 4) | `PersonaFICCT` (`Tipo.Herida` y `Tipo.Desorientada`, hereda de `Interactuable`); cuenta y meta (todas las heridas y atrapadas) en `Assets/Scripts/FICCT/GestorPersonas.cs` |
| 3. Misión extra: pulsador | `Assets/Scripts/Simulacion/PulsadorAlarma.cs` + alarma automática en `Assets/Scripts/FICCT/SecuenciaEmergencia.cs` |
| 3. Pantalla de resultados y reinicio | `Assets/Scripts/Simulacion/PantallaResultados.cs` y `GestorSimulacion.Terminar` |
| 4.1 Extintor (raycast + partículas) | `Assets/Scripts/FICCT/Extintor.cs` (recoger con E) y `Assets/Scripts/FICCT/UsoExtintor.cs` (SphereCast + `ParticleSystem`); `Fuego.Apagar` no apaga los fuegos grandes |
| 4.2 Propagación del fuego y del humo | `Assets/Scripts/FICCT/PropagacionFuego.cs` (corrutina que enciende focos nuevos), `Fuego.Crecer` (corrutina), `HumoAmbiente` (niebla que se espesa) |
| 4.2 Humo: más daño de pie que agachado | `Assets/Scripts/Simulacion/ExposicionJugador.cs` (factor 0,3 agachado) + `ControladorPrimeraPersona.Agachado` + `SaludJugador.RecibirDanio` |
| 4.3 Ruta bloqueada con NavMeshObstacle carve | Derrumbe en la escalera principal: `BloqueoRuta` + `NavMeshObstacle` (carve), lo dispara `SecuenciaEmergencia`; las personas piden ruta cada 0,5 s y bajan por la escalera de emergencia |
| 4.4 Señales con Shader Graph | `Assets/Materiales/SG_Senal.shadergraph` + `Assets/Scripts/Interaccion/SenalEstado.cs` (`MostrarNormal`, `MostrarEmergencia`, `MostrarBloqueada`, tres estados: verde fijo «SALIDA», verde que parpadea en la emergencia y rojo «SALIDA BLOQUEADA») |
| 4.4 Corte de luces | `Assets/Scripts/FICCT/CorteLuces.cs` (apaga las luces normales y los focos) y `Assets/Scripts/Ambiente/ControladorIluminacion.cs` (luces rojas y Volume de emergencia) |

## Origen del código

- **Base del docente**: proyecto de clase (`ControladorPrimeraPersona`, `LimiteEscenario`, `Emergencia/*`) y el proyecto del tutorial [simulador-evacuacion-unity](https://github.com/kenjikv/simulador-evacuacion-unity) (`Interaccion/*`, `Simulacion/*`, `Ambiente/*`, `SG_Senal`, pictograma de salida). Los cambios hechos a esos scripts están marcados con el comentario «agregado».
- **Propio**: `Assets/Scripts/FICCT/*`, `Assets/Editor/GeneradorFICCT.cs` (arma el edificio desde código, a partir de fotos y planos del edificio real), `Assets/Editor/MontarSimulacion.cs` (coloca la simulación en la escena) y `Assets/Editor/ConstruirBuild.cs`.
