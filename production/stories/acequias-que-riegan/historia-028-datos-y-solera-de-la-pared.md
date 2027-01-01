# Historia 028: Pared: datos y perfil del fondo

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR6
> **Estado**: Bloqueada (001 y la decisión C7)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1245: decisiones del usuario; r1243: creada)

## Contexto
**Origen**: con pared, el fondo no se hunde en la hondonada: sigue a su altura y se levanta pared.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 3 y 4, F1 y Parámetros.
**Pruebas**: CA-62, CA-63 y CA-72 (las cotas).
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (D2 y notas del 2026-12-31), ADR-0013; aprobados.
**Ensamblados**: Simulation, Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchBed` hunde el fondo con el terreno.
- Los tipos de acequia pasan por cuatro archivos.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-62: terreno a 10,00, hondonada de tres caras a 9,40, hondo 0,5 y pendiente 0: todas las soleras a 9,50; pared de 0,60 m en esas tres caras y 0 en las demás; la hondonada no suma excavación.
- [ ] CA-63: hondonada a 9,00, pared de 1,00 m, vale; a 8,99, no vale.
- [ ] Sin pared, F1 da lo mismo que hoy.
- [ ] `max_ditch_wall_height_m` = 1 se carga; fuera de 0,2–1, la carga se detiene.
- [ ] CA-72, a nivel con pared: puntas a 10,50 y 10,00, hondonada a 9,40, toma en 9,50 y pendiente 0: todas las soleras a 9,50 y pared de 0,60 m solo en la hondonada; a 9,00 vale y a 8,99, no.

## Archivos
Producción: 5 (≤ 5).
- `data/water/hydraulic_works/ditch_types.jsonc`
- `data/water/hydraulic_works/ditch_types.schema.json`
- `src/Content/DitchTypeBinding.cs`
- `src/Simulation/HydraulicWorks/DitchType.cs`
- `src/Simulation/HydraulicWorks/DitchBed.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchWallBedTests.cs`.

## Fuera de alcance
- `ditch_wall_stone_m3_per_m2` y `ditch_wall_earth_m3_per_m2`: van con la [031](historia-031-la-opcion-de-pared-en-la-herramienta.md), que es quien los enseña.
- Que «a nivel» elija esa toma cuando hay pared: lo hace la vista previa, en la [041](historia-041-boton-de-pared-en-el-panel.md).

## Preguntas abiertas
- S1, cerrada (decisión del usuario, 2026-12-31): a nivel con pared, el fondo va a la altura de la punta más baja.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Cambia el hash del contenido.

## Dependencias
- **Depende de**: 001; C7 (qué celdas ocupa la pared).
- **Desbloquea**: 029.
- **En serie con**: 019 y 033 (tipos de acequia); 015g y 015h de obras (`DitchBed.cs`).

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
