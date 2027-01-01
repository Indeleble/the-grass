# Historia 008: Datos de la compuerta: media y pérdida

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1243: creada)

## Contexto
**Origen**: la posición media y la pérdida de la hoja son datos y hoy no están en ningún sitio.
**Especificación**: `agua/obras-hidraulicas` (aprobada), F2 y Parámetros.
**Pruebas**: las reglas de validación de la especificación (no hay CA propio); los casos van en `Ranges` y `JustOutsideRanges` de `WaterCoreDataTests`.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (nota de S-7e), ADR-0013; aprobados.
**Ensamblados**: Simulation, Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Los datos del cálculo del agua viven en `data/water/core/core.jsonc` y pasan por estos mismos cuatro archivos (precedente: la 047 de obras).

## Criterios de aceptación
- [ ] `half_opening_fraction` = 0,5 y `gate_loss` = 2,7 se cargan con esos valores.
- [ ] `gate_loss` fuera de 2,0–4,0, `half_opening_fraction` fuera de 0,1–0,9, o cualquiera de los dos ausente: la carga se detiene y el mensaje nombra el parámetro. No se recorta.
- [ ] Los dos cuentan en el hash del contenido.

## Archivos
Producción: 4 (≤ 5).
- `data/water/core/core.jsonc`
- `data/water/core/core.schema.json`
- `src/Content/WaterCoreBinding.cs`
- `src/Simulation/Content/WaterCoreParameters.cs`
Tests: los de contenido de `core` (casos nuevos).

## Fuera de alcance
- Usarlos en el agua: [009](historia-009-la-hoja-llega-al-agua.md) y [010](historia-010-compuerta-a-media-en-la-gemela.md).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: van con los datos del agua, no con los tipos de acequia, porque la especificación no los da por tipo]`.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
**Cambia el hash del contenido**; el de la partida, no.

## Dependencias
- **Depende de**: ninguna.
- **Desbloquea**: 009 y 010.
- **En serie con**: 019, 028 y 033 no: son otros archivos.

## Evidencias
- **Tipo**: Datos · **Exigido**: tests de carga en verde.
- **Fallo inicial**: no se exige (Datos o Visual); si hay lógica, su aserción.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
