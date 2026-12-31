# Historia 012: Publicar las compuertas a la vista

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (007)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: la vista solo lee lo publicado: para dibujar una compuerta o abrir su ficha hay que publicarla.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6 y Requisitos visuales.
**Pruebas**: CA-11, desde lo publicado.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020, ADR-0011; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchPublisher` solo rehace su lista cuando cambian los ids de las acequias: un cambio de apertura no se vería. La compuerta lleva publicación propia.
- `GameSession` registra los publicadores uno a uno.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Lo publicado trae, por compuerta: id, cara, acequia, si es de borde y apertura.
- [ ] Cambiar la apertura publica una lista nueva en ese paso; un paso sin cambios comparte la anterior.
- [ ] La lista va por id, siempre en el mismo orden.
- [ ] Tras cargar, la primera publicación ya las trae.

## Archivos
Producción: 4 (≤ 5).
- `src/Simulation/Publication/PublishedGates.cs` (nuevo)
- `src/Simulation/HydraulicWorks/GatePublisher.cs` (nuevo)
- `src/Simulation/Session/SessionDitches.cs`
- `src/Simulation/Session/GameSession.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/GatePublisherTests.cs`.

## Fuera de alcance
- Dibujarlas: [016](historia-016-la-compuerta-se-ve-en-el-valle.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
No cambia el hash.

## Dependencias
- **Depende de**: 007.
- **Desbloquea**: 013, 016 y 017.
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
