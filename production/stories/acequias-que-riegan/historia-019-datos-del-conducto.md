# Historia 019: Datos del conducto: altura y pérdida

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR3
> **Estado**: Lista (tras integrar r1238-031-032)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1243: creada)

## Contexto
**Origen**: el conducto bajo un muro necesita su altura y su pérdida, por tipo de acequia.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13 y Parámetros.
**Pruebas**: CA-44.
**Requisitos**: TR-agua-019.
**ADR**: ADR-0020 (D5), ADR-0013; aprobados.
**Ensamblados**: Simulation, Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ditch_types.jsonc` trae un tipo, `earth`, sin estos dos datos.

## Criterios de aceptación
- [ ] `earth` carga `conduit_local_loss` = 1,5 y `conduit_height_m` = 0,5.
- [ ] `conduit_local_loss` fuera de 1,0–2,8, `conduit_height_m` fuera de 0,2–1 o cualquiera de los dos ausente: la carga se detiene y el mensaje nombra el parámetro (CA-44).
- [ ] Cuentan en el hash del contenido.

## Archivos
Producción: 4 (≤ 5).
- `data/water/hydraulic_works/ditch_types.jsonc`
- `data/water/hydraulic_works/ditch_types.schema.json`
- `src/Content/DitchTypeBinding.cs`
- `src/Simulation/HydraulicWorks/DitchType.cs`
Tests: `DitchTypeBindingTests` (casos nuevos). Los campos de `DitchType` son obligatorios: hay que añadirlos también a los tipos de prueba de `BuildDitchTests`, `DitchBedTests`, `DitchesTests`, `ChannelMouthTests`, `DitchPlanEvaluatorTests` y `DitchPlanControllerHarness`.

## Fuera de alcance
- Usarlos: [021](historia-021-conducto-en-la-gemela.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
**Cambia el hash del contenido.**

## Dependencias
- **Depende de**: ninguna.
- **Desbloquea**: 020 y 021.
- **En serie con**: `r1238-031-032` (reclama `src/Simulation/HydraulicWorks/*`, donde está `DitchType.cs`): se reparte cuando esté integrada; 028 y 033 (mismos cuatro archivos): conviene una sola sesión para las que estén libres.

## Evidencias
- **Tipo**: Datos · **Exigido**: tests de carga en verde.
- **Fallo inicial**: no se exige (Datos o Visual); si hay lógica, su aserción.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
