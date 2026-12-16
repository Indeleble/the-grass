# Historia 007: Ajustes de cámara y su validación

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r91-camara
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permiso del usuario para las carpetas `src/Presentation/Camera/` y `tests/Presentation.Tests/Camera/` (permiso P-C de la épica; concedido el 2026-12-13, D48).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), «Parámetros», «Validación al arrancar», F4, F5 y F7
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-30e
**Requisitos**: TR-camara-003
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: `Presentation` recibe los valores de diseño como datos tipados.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: error que nombra el parámetro.
- Prohibido: valores por defecto escritos en el código.
- Límite: ninguno.
**Comprobado en el código (2026-12-13)**: `src/Presentation` y `tests/Presentation.Tests` existen; no hay carpeta `Camera`. `TimeSettingsValidator` (`src/Presentation/Time/`) es el precedente de un validador de ajustes.

## Criterios de aceptación
- [x] CA-30e (`Ca30e_*`): cada fila (un solo valor cambiado respecto a los iniciales de «Parámetros») falla nombrando el parámetro; `altura_min_sobre_suelo_m` = 2,5 arranca.
- [x] Los valores iniciales de «Parámetros» pasan la validación con un mapa de 4000 m (`InitialValuesOfTheSpecification_WithA4kmMap_AreAccepted`).

## Notas de implementación
- La comprobación de `distancia_inicial_m` usa el menor valor posible de F4 (spec); la de `inclinacion_inicial_grados` usa F7. Las dos fórmulas van en `CameraFormulas.cs`, que la 008 amplía.
- El tamaño del mapa (`tamano_mapa_m`) entra como argumento de la validación.
- Nombres en inglés (ADR-0026), por ejemplo `pan_speed_factor`, `zoom_factor`, `min_distance_m`; el glosario no los tiene: los fija esta historia y la 015a los usa. `[PREGUNTA: aplicada la recomendada; van al glosario por la principal]`

## Fuera de alcance
- El archivo de `data/` (historia 015a) y la cámara.

## Archivos
- src/Presentation/Camera/CameraSettings.cs (nuevo)
- src/Presentation/Camera/CameraSettingsValidator.cs (nuevo)
- src/Presentation/Camera/CameraFormulas.cs (nuevo)
- tests/Presentation.Tests/Camera/CameraSettingsValidatorTests.cs (nuevo)
- tests/Presentation.Tests/Camera/CameraFixtures.cs (nuevo)

3 archivos de 6, sin contar el de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Camera"`: `Con error: 14, Superado: 1`; los 14 tests de `CameraSettingsValidatorTests` fallan con `System.NotImplementedException ... at CameraSettingsValidator.Validate` (el que pasa es anterior).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: 1140 (Presentation) y 6920 (Simulation) correctas, 0 fallos; build sin warnings; `dotnet format --verify-no-changes` limpio.

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md (el ensamblado existe)
- Desbloquea: historias 008 y 015a de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (con sugerencias).

## Nombres de los parámetros
Claves de `data/` que usa el validador y que la 015a escribirá: `pan_speed_factor`, `zoom_factor`, `min_distance_m`, `max_distance_cap_m`, `full_view_margin`, `field_of_view_deg`, `rotation_speed_deg_per_s`, `pitch_speed_deg_per_s`, `min_pitch_deg`, `initial_pitch_deg`, `initial_distance_m`, `min_height_above_ground_m`, `view_distance_m`, `far_min_pitch_deg`, `pitch_ref_distance_m`, `pitch_far_distance_m`, `min_flight_duration_s`, `max_flight_duration_s`.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CameraSettings.cs`, `CameraSettingsValidator.cs`, `CameraFormulas.cs`
1. El validador comprueba solo las relaciones de «Validación al arrancar», no el «Rango seguro» de cada parámetro (`CameraSettingsValidator.cs`) — Consecuencia: un `zoom_factor` de 1 o una velocidad negativa arrancan y la cámara no responde bien — Propuesta: deuda (disparador: 015a, que pone los rangos en `camera.schema.json`).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
