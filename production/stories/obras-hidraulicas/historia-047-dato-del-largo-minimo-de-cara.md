# Historia 047: Dato del largo mínimo de cara

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (decisión del usuario sobre el hallazgo 1 de la revisión r1140)

## Contexto
**Especificación**: `agua/obras-hidraulicas` (aprobada), casos límite 17 y 18.
**ADR**: ADR-0020 (aprobado), nota del 2026-12-29 «largo mínimo de cara».
**Ensamblados**: Content, Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `data/water/core` tiene `min_channel_face_length_m`, obligatorio, de 0,1 a 1,41, con valor 1. Test antes (aserción que falla: el esquema rechaza la clave).
- [ ] El valor llega a `WaterCoreParameters` y entra en el hash del contenido.

`[PREGUNTA: aplicada la recomendada: 1 m, sin medir; la 048 lo mide]`

## Archivos
Producción: 4.
- data/water/core/core.jsonc
- data/water/core/core.schema.json
- src/Content/WaterCoreBinding.cs
- src/Simulation/Content/WaterCoreParameters.cs
Tests: `WaterCoreDataTests.cs` y donde se crean los parámetros.

## Fuera de alcance
- Usar el valor (048).

## Qué cambia en el hash, la huella y el soak
Cambia `data_hash`. El de la partida, no.

## Dependencias
- Depende de: 010.
- Desbloquea: 048.

## Evidencias
**Tipo**: Datos · **Exigido**: tests en verde; el test antes que la implementación.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
