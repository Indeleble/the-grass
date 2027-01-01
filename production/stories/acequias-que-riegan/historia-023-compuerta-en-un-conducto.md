# Historia 023: Compuerta en un conducto: abierta o cerrada

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR3
> **Estado**: Bloqueada (006, 011 y 022)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: es la toma de un embalse. A media no se ofrece, porque no está medida.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13; caso 19.
**Pruebas**: CA-48.
**Requisitos**: TR-ohid-003, TR-agua-019.
**ADR**: ADR-0020 (nota de la compuerta en conducto); aprobados.
**Ensamblados**: Simulation, Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- La orden de la 006 no sabe si la cara es de conducto.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-48: pedir la media en una cara de conducto se rechaza con su motivo y la apertura no cambia; abierta y cerrada se aceptan.
- [ ] Cerrada en cualquiera de las dos caras, no pasa agua por el conducto, en la gemela y en la GPU.
- [ ] Cuando la cara deja de ser conducto, la media se acepta.
- [ ] El motivo tiene texto en los dos idiomas.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/HydraulicWorks/SetGateOpeningHandler.cs` (lo crea la 006)
- `src/Simulation/HydraulicWorks/DitchReasons.cs`
- `src/Presentation/Tools/DitchRejectionTexts.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Simulation.Tests/HydraulicWorks/GateInConduitTests.cs`.

## Fuera de alcance
- Demoler el muro de verdad: [026](historia-026-la-acequia-sigue-pasando-bajo-el-muro.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Sin conductos, el mismo hash.

## Dependencias
- **Depende de**: 006, 011 y 022.
- **Desbloquea**: 027.
- **En serie con**: —.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
