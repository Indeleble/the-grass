# Historia 007: Ajustes de cámara y su validación

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (pide permiso)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-007-ajustes-de-camara
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permiso del usuario para las carpetas `src/Presentation/Camera/` y `tests/Presentation.Tests/Camera/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), «Parámetros» y «Validación al arrancar»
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

## Criterios de aceptación
- [ ] CA-30e: cada fila (un solo valor cambiado respecto a los iniciales de «Parámetros») falla nombrando el parámetro; `altura_min_sobre_suelo_m` = 2,5 arranca.
- [ ] Los valores iniciales de «Parámetros» pasan la validación con un mapa de 4000 m.

## Notas de implementación
- La comprobación de `distancia_inicial_m` usa el menor valor posible de F4 (spec).
- Nombres en inglés (ADR-0026), por ejemplo `pan_speed_factor`, `zoom_factor`, `min_distance_m`.

## Fuera de alcance
- El archivo de `data/` (historia 015a) y la cámara.

## Archivos
- src/Presentation/Camera/CameraSettings.cs
- src/Presentation/Camera/CameraSettingsValidator.cs
- tests/Presentation.Tests/Camera/CameraSettingsValidatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md
- Desbloquea: historias 008 y 015a de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
