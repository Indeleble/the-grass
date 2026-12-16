# Historia 008: Estado de la cámara y movimiento con teclado

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r91-camara
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1–5 y 9; F1, F2, F4
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-01, CA-02, CA-02b, CA-07, CA-09, CA-09b, CA-10, CA-19, CA-35, CA-39, CA-46d
**Requisitos**: TR-camara-006
**ADR**: ADR-0011 (estado: aprobado); ADR-0017 (estado: aprobado), D12
**Resumen del ADR**: valores deseados y efectivos en `Presentation`, con tiempo inyectado.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tiempo real inyectado; mismo resultado con cualquier tasa de fotogramas.
- Prohibido: usar el tiempo de la simulación; tipos de Godot.
- Límite: sin asignaciones por fotograma.

## Criterios de aceptación
- [x] CA-01, CA-02, CA-02b (`Ca01_*`, `Ca02_*`, `Ca02b_*`): cada control cambia solo su valor; W avanza según la rotación con la velocidad de F1; las diagonales no suman velocidad.
- [x] CA-07 (`Ca07_*`): la inclinación deseada se queda entre `inclinacion_min_grados` y 90°; Q y E rotan a su velocidad.
- [x] CA-09, CA-09b, CA-35 (`Ca09_*`, `Ca35_*`): zoom por pasos (F2), también fraccionarios, entre `distancia_min_m` y F4.
- [x] CA-10, CA-39 (`Ca10_*`, `Ca39_*`): el pivote no sale del mapa y desliza por el borde; teclas opuestas se anulan.
- [x] CA-19 (`Ca19_*`: el rig no recibe nada de la simulación ni de su reloj): se mueve igual con el juego en pausa.
- [x] CA-46d (`Ca46d_*`): F4 da los valores de la tabla de casos.

## Notas de implementación
- La altura del pivote y los límites de suelo llegan en la historia 012; aquí el suelo no existe.

## Fuera de alcance
- Ratón (011), terreno y agua (012, 013), vuelos (014).

## Archivos
- src/Presentation/Camera/CameraState.cs
- src/Presentation/Camera/CameraFormulas.cs
- src/Presentation/Camera/CameraRig.cs
- tests/Presentation.Tests/Camera/CameraRigTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Camera"`: `Con error: 42, Superado: 16`; los tests nuevos de `CameraRigTests` fallan con `System.NotImplementedException`. El único nuevo que pasa sin implementación es `Ca19_TheRig_TakesNothingFromTheSimulationOrItsClock`, que es una comprobación de la firma (los otros 15 son de la 007).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: 1186 (Presentation) y 6920 (Simulation) correctas, 0 fallos; build sin warnings; `dotnet format --verify-no-changes` limpio.

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-007-ajustes-de-camara.md
- Desbloquea: historias 009, 012 y 014 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (con sugerencias).

## Decisiones propias
- Ejes: el pivote va en metros desde la esquina (0, 0); el norte es −Z, como en `TerrainHeightSampler`, y la rotación crece en el sentido de las agujas del reloj (`CameraState.cs`).
- Las teclas llegan como banderas (`CameraMoves`) y los pasos de zoom como número; el tiempo, como duración del fotograma (`CameraRig.Update`). La traducción de acciones a banderas es de quien lo llame (018).
- Girando y desplazando a la vez, el pivote recorre la cuerda del arco, para que no dependa de la tasa de fotogramas.
- Sin suelo en esta historia, el efectivo es el deseado con la distancia recortada a F4; los límites de suelo y F7 llegan en la 012 y la 013.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CameraState.cs`, `CameraRig.cs`, `CameraFormulas.cs`
1. Con la ventana minimizada (proporción `NaN`, 0 o infinita) la distancia efectiva salía `NaN`, contra los casos límite de la especificación — Consecuencia: la cámara se rompía al minimizar — Propuesta: arreglado (test `WithTheWindowMinimised_TheCameraIsFrozen` y su `fix`).
2. El constructor acepta el estado inicial sin recortar (pivote fuera del mapa, distancia o inclinación fuera de rango) — Consecuencia: una cámara cargada con valores fuera de rango se ve así hasta que se mueve — Propuesta: deuda (disparador: 014, carga y CA-40).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
