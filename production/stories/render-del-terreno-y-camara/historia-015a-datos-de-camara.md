# Historia 015a: Parámetros de cámara en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-015a-datos-de-camara
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permiso del usuario para la carpeta `data/game/camera/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), «Parámetros» y «Validación al arrancar»
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-30e sobre los datos reales
**Requisitos**: TR-camara-003
**ADR**: ADR-0017 (estado: aprobado), «Propagaciones»; ADR-0007 (estado: aprobado), punto 11; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: parámetros de presentación en datos, registrados en la lista única y fuera del hash.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema e IDs en inglés.
- Prohibido: parámetros de presentación en el código.
- Límite: `distancia_max_m` no es un parámetro (sale de F4).

## Criterios de aceptación
- [ ] Los valores iniciales de «Parámetros» de los campos de `CameraSettings` (historia 007) están en datos, cumplen su esquema y pasan `CameraSettingsValidator` con un mapa de 4000 m.
- [ ] GIVEN un valor que incumple el esquema THEN la carga falla nombrando archivo y parámetro.
- [ ] El archivo se registra con `TableBinding.Presentation` (una tabla de una sola entrada): el hash de `data/` es el mismo con él y sin él.

## Notas de implementación
- `ParameterBinding` entra en el conjunto de contenido y en su hash: aquí no sirve.
- `Content` no referencia `Presentation`: entrega registros propios y `Game` los convierte a `CameraSettings`; por eso el validador sobre los datos reales se prueba en `tests/Presentation.Tests/`.
- Registro y tests de carga como en la 006a. 006a, 006b, 015a y 015b tocan `BaseGameContent.cs`: van en serie.

## Fuera de alcance
- Datos del terreno dibujado (015b). Seguimiento y modo adaptativo.

## Archivos
- data/game/camera/camera.jsonc
- data/game/camera/camera.schema.json
- src/Content/CameraBinding.cs
- src/Content/BaseGameContent.cs
- tests/Presentation.Tests/Camera/CameraDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes y en verde.
**Fallo inicial**: el test no compilaba: `CameraParameters` y `BaseGameContent.Camera` no existían (commit 5ff44feb).
**Verde final**: CameraDataTests (6) y 1986 rápidas de Content, Architecture y Time en verde; `dotnet format` limpio. `SightHysteresisDeg` (r169) = 2 con rango 0,5–5 en el esquema. La conversión a `CameraSettings` la hará Game (el test la hace campo a campo).

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `camera.jsonc` y su esquema, `CameraBinding.cs`, `BaseGameContent.cs`, `CameraDataTests.cs`
Revisión del módulo en una pasada (r203), tras el filtro sin modelo. Batería citada: `production/informes/baterias/2026-12-16-bateria.md` (b12ea44a). TDD: test 5ff44feb antes que af6c74e2.
1. La conversión `CameraParameters` → `CameraSettings` solo existe en el test (`CameraDataTests.cs:75`) y `CameraSettingsValidator` no se llama todavía en `src/`. — Consecuencia: un campo olvidado o cruzado en la conversión de `Game` pasaría con este test en verde, y las reglas entre parámetros no se comprobarían al arrancar. — Propuesta: deuda (disparador: render 019: conversión única en producción, probada, y validador al arrancar).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-007-ajustes-de-camara.md y production/stories/montaje/historia-004-lista-unica-del-juego-base.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: datos y controles sin parte visible; decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED WITH SUGGESTIONS
