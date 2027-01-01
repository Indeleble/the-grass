# Historia 020: Construir una acequia bajo un muro

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR3
> **Estado**: Bloqueada (004, 018 y 019)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: así se vacía un embalse: la acequia cruza la presa por debajo.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13; caso 25.
**Pruebas**: CA-43.
**Requisitos**: TR-agua-019, TR-ohid-001.
**ADR**: ADR-0020 (D5); aprobados.
**Ensamblados**: Simulation, Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `FaceChannelRow.IsConduit` ya existe, se guarda y entra en el hash, pero nadie lo pone.
- Un conducto marcado no lleva agua en la gemela, y en la GPU salta una excepción: **no se abre al jugador hasta la 022.**

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-43: muro de una celda cruzado en recto, con el borde bajo la coronación: se construye y sus dos caras quedan marcadas.
- [ ] Muro de dos celdas, o un giro dentro: `conduit_not_allowed` y no se construye nada.
- [ ] Con la solera a la altura de la coronación o más alta no es conducto y no hay límite de celdas ni de giros.
- [ ] Quitar la acequia cierra el paso.
- [ ] El motivo tiene texto en los dos idiomas.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/HydraulicWorks/BuildDitchHandler.cs`
- `src/Simulation/HydraulicWorks/DitchReasons.cs`
- `src/Presentation/Tools/DitchRejectionTexts.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchConduitTests.cs`.

## Fuera de alcance
- Demoler el muro: [026](historia-026-la-acequia-sigue-pasando-bajo-el-muro.md). El agua: [021](historia-021-conducto-en-la-gemela.md) y [022](historia-022-conducto-en-la-gpu.md).

## Preguntas abiertas
- Hasta la 022, la herramienta sigue rechazando el conducto (así no se rompe el agua de la GPU); el manejador lo construye solo en tests.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Sin conductos, el mismo hash.

## Dependencias
- **Depende de**: 004, 018 y 019.
- **Desbloquea**: 021, 023, 024 y 026.
- **En serie con**: `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
