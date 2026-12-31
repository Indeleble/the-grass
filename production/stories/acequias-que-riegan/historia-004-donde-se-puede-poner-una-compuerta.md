# Historia 004: Dónde se puede poner una compuerta

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (002)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: una sola comprobación para el manejador y para la vista previa, como ya hace la acequia, con los motivos que ve el jugador.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6; extensión, regla 33 y tabla de causas.
**Pruebas**: CE-32 (los rechazos).
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D6), ADR-0016; aprobados.
**Ensamblados**: Simulation, Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchReasons.Numbered` da los números: los nuevos van al final. `DitchReasonTextsTests` exige entrada en `DitchRejectionTexts` y texto en los dos idiomas.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Sobre una cara con canal: a través. Sobre un lado sin canal de una celda con acequia: de borde. Lejos de una acequia: se rechaza con «aquí no hay acequia».
- [ ] Sobre una cara que ya tiene compuerta, también dentro de la misma orden: «la cara ya tiene compuerta».
- [ ] Un lado que da fuera del mapa se rechaza como «aquí no hay acequia».
- [ ] Vale igual sobre las acequias construidas y sobre las que trae la propia orden.
- [ ] Los motivos nuevos tienen texto en inglés y en español, sin cambiar el número de los que existen.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/HydraulicWorks/GatePlacement.cs` (nuevo)
- `src/Simulation/HydraulicWorks/DitchReasons.cs`
- `src/Presentation/Tools/DitchRejectionTexts.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Simulation.Tests/HydraulicWorks/GatePlacementTests.cs`; `DitchReasonTextsTests` (ya vigila los textos).

## Fuera de alcance
- Colocarla: [005](historia-005-poner-compuertas-con-la-orden-de-construir.md). El clic del jugador: [015](historia-015-poner-una-compuerta-en-el-plano.md).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: ids gate_already_there y no_ditch_here]`; no están en el glosario (lo actualiza la principal).

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 002.
- **Desbloquea**: 005 y 013.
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
