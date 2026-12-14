# Historia 013: Inclinación a distancia (F7) y terreno interpuesto

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r169-camara
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 5; F7
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-11e, CA-12, CA-12b, CA-38, CA-40, CA-46e
**Requisitos**: TR-camara-006
**ADR**: ADR-0017 (estado: aprobado), D12
**Resumen del ADR**: valores efectivos con límite suave a distancia e histéresis al rodear una loma.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la línea de vista nunca corta el terreno.
- Prohibido: tipos de Godot.
- Límite: la distancia efectiva nunca baja de `distancia_min_m`.

## Criterios de aceptación
- [ ] CA-11e, CA-46e: F7 con sus valores, suave en los dos sentidos; se expone «limitada por la distancia».
- [ ] CA-12: al rotar con una loma sube y baja una sola vez, con `histeresis_vista_grados`.
- [ ] CA-12b: si ni a 90° se ve el pivote, baja la distancia.
- [ ] CA-38: terreno que sube o baja bajo la cámara.
- [ ] CA-40: recorte de valores fuera de rango y la efectiva de F7.

## Notas de implementación
- Un obstáculo alto de prueba entra por el mismo proveedor de alturas que el terreno.

## Fuera de alcance
- Textos de los indicadores (UI).

## Archivos
- src/Presentation/Camera/LineOfSight.cs
- src/Presentation/Camera/CameraConstraints.cs
- tests/Presentation.Tests/Camera/LineOfSightTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LineOfSightTests"` → 12 fallan, 1 pasa (CA-38, que ya cumplía la 012). Ejemplos: `Ca46e(6000)` esperaba 30 y hay 5; `Ca12b(20)` esperaba 20 m y hay 200; `Ca12_Turning…` «cut at yaw 74,88»; `Ca46e(1000)` NotImplementedException (`LimitedByDistance`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-012-limites-de-suelo-y-agua.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
