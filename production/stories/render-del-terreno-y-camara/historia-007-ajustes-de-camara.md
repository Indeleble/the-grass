# Historia 007: Ajustes de cámara y su validación

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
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
- [ ] CA-30e: cada fila (un solo valor cambiado respecto a los iniciales de «Parámetros») falla nombrando el parámetro; `altura_min_sobre_suelo_m` = 2,5 arranca.
- [ ] Los valores iniciales de «Parámetros» pasan la validación con un mapa de 4000 m.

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

3 archivos de 6, sin contar el de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Camera"`: `Con error: 14, Superado: 1`; los 14 tests de `CameraSettingsValidatorTests` fallan con `System.NotImplementedException ... at CameraSettingsValidator.Validate` (el que pasa es anterior).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md (el ensamblado existe)
- Desbloquea: historias 008 y 015a de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
