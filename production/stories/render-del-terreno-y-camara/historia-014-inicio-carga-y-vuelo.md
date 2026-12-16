# Historia 014: Vista inicial, restauración y vuelo a un punto

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-014-inicio-carga-y-vuelo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 6 y 7; F6; brújula
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-14, CA-15, CA-16, CA-17, CA-36, CA-36b, CA-48, CA-53f (sin colonos)
**Requisitos**: TR-camara-006
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: la cámara es lógica de `Presentation` con tiempo inyectado.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: «Reducir movimiento» llega como dato.
- Prohibido: tipos de Godot.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-14, CA-15: partida nueva con el punto de inicio y los valores iniciales; al restaurar, los cuatro valores deseados.
- [ ] CA-16, CA-36, CA-36b: vuelo con F6; la última petición manda; destino recortado al mapa.
- [ ] CA-17: mover la cámara interrumpe el vuelo donde está.
- [ ] CA-48: norte arriba por el camino más corto, sin mover el pivote.
- [ ] CA-53f: con «Reducir movimiento», salto en el mismo fotograma.

## Notas de implementación
- Guardar y cargar la posición en el archivo de guardado es de la épica de guardado; aquí solo los cuatro valores.

## Fuera de alcance
- Seguir entidades y modo adaptativo (TR-camara-004 y 005); pulso de llegada.

## Archivos
- src/Presentation/Camera/CameraFlight.cs
- src/Presentation/Camera/CameraRig.cs
- tests/Presentation.Tests/Camera/CameraFlightTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-13, `25a802f1`): no compila; faltan `CameraRig.NewGame`, `FlyTo`, `Flying`, `StopFlight` y `TurnNorth` (CS0117, CS1061).
**Verde final** (2026-12-13, `bd987e4d`): 139/139 en `tests/Presentation.Tests` filtrado por `Camera`; `dotnet format --verify-no-changes` limpio.

## Notas de implementación (cierre)
- Archivos tocados además de los previstos: `CameraSettings.cs` (`InitialYawDeg`, `FlightRefDistanceM`), `CameraFormulas.cs` (F6) y `CameraConstraints.cs` (`Jump`, para que con «Reducir movimiento» la altura no se deslice).
- La curva del vuelo y del giro al norte (arranca y para suave) no la fija la especificación. [PREGUNTA: aplicada la recomendada, curva suave; alternativa: velocidad constante]
- Con el norte justo detrás (180°), la brújula gira en sentido antihorario.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Presentation/Camera/*`, `CameraFixtures.cs`, `CameraFlightTests.cs`
1. Los datos de cámara deben incluir `InitialYawDeg` y `FlightRefDistanceM` (> 0) — Consecuencia: con 0, un vuelo de 0 m no termina — Propuesta: deuda (disparador: historia 015a, en su esquema).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-008-estado-y-teclado.md y production/stories/render-del-terreno-y-camara/historia-012-limites-de-suelo-y-agua.md (las dos modifican `CameraRig.cs`: en serie)
- Desbloquea: historias 011 y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
