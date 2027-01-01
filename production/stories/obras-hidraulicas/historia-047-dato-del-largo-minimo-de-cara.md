# Historia 047: Dato del largo mínimo de cara

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r1143-caras-cortas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (decisión del usuario sobre el hallazgo 1 de la revisión r1140)

## Contexto
**Especificación**: `agua/obras-hidraulicas` (aprobada), casos límite 17 y 18.
**ADR**: ADR-0020 (aprobado), nota del 2026-12-29 «largo mínimo de cara».
**Ensamblados**: Content, Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `data/water/core` tiene `min_channel_face_length_m`, obligatorio, de 0,1 a 1,41, con valor 1. Test antes (aserción que falla: el esquema rechaza la clave). `WaterCoreDataTests`: `BaseData_Parameters_AreThoseOfTheWaterCoreDocument`, los de rango y `Load_WithoutAParameter_IsRejectedByName`.
- [x] El valor llega a `WaterCoreParameters` y entra en el hash del contenido. `ContentHash_AnySolverParameterChanged_Differs`.

`[PREGUNTA: aplicada la recomendada: 1 m, sin medir; la 048 lo mide]` Medido en la 048: se mantiene 1 m.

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
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterCoreDataTests" -m:1` → 64 fallan, 16 pasan. El esquema rechaza la clave:
```
ContentLoadException : water/core/core.jsonc:13 [min_channel_face_length_m] key not allowed (All values fail against the false schema)
```
**Verde final**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Content&Category!=Slow" -m:1` → 1906 pasan, 0 fallan.

## Revisión de código
Repaso de la propia sesión, sin defectos abiertos. Falta la revisión independiente de la rama (`sesiones.md`, «Revisión independiente antes de integrar»).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
