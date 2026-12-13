# Historia 008: Estado de la cámara y movimiento con teclado

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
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
- [ ] CA-01, CA-02, CA-02b: cada control cambia solo su valor; W avanza según la rotación con la velocidad de F1; las diagonales no suman velocidad.
- [ ] CA-07: la inclinación deseada se queda entre `inclinacion_min_grados` y 90°; Q y E rotan a su velocidad.
- [ ] CA-09, CA-09b, CA-35: zoom por pasos (F2), también fraccionarios, entre `distancia_min_m` y F4.
- [ ] CA-10, CA-39: el pivote no sale del mapa y desliza por el borde; teclas opuestas se anulan.
- [ ] CA-19: se mueve igual con el juego en pausa.
- [ ] CA-46d: F4 da los valores de la tabla de casos.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-007-ajustes-de-camara.md
- Desbloquea: historias 009, 012 y 014 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
