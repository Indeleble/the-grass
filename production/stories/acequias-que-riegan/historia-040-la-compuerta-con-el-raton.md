# Historia 040: Poner compuertas en el valle con el ratón

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (015 y la 016b de obras)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: une la lógica de la 015 con el ratón y dibuja en el plano la compuerta aún sin construir.
**Especificación**: `agua/obras-hidraulicas` (aprobada), extensión, regla 33.
**Pruebas**: CE-32 y CE-33, jugados en el valle.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0011, ADR-0016; aprobados.
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- La herramienta de acequias llega al valle con la 016a de obras y su plano se dibuja con la 016b.

## Criterios de aceptación
- [ ] Con la subherramienta Compuerta, el cursor enseña en qué cara caerá y si irá a través o en el borde.
- [ ] Un clic la pone en el plano y se ve en su cara; uno rechazado enseña su motivo junto al cursor.
- [ ] Confirmar construye acequia y compuertas a la vez.
- [ ] Captura de una a través y otra de borde en el plano, y revisión del usuario.

## Archivos
Producción: 3 (≤ 5).
- `src/Presentation/Tools/DitchToolFeed.cs` (lo crea la 016a de obras)
- `src/Presentation/Tools/DitchSight.cs` (lo crea la 016b de obras)
- `src/Game/Tools/DitchToolNode.cs` (lo crea la 016a de obras)
Tests: `tests/Presentation.Tests/Tools/DitchSightTests.cs` (casos nuevos); el resto, por captura.

## Fuera de alcance
- La compuerta construida: [016](historia-016-la-compuerta-se-ve-en-el-valle.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 015 y la 016b de obras.
- **Desbloquea**: 016.
- **En serie con**: 016c, 016e y 016f de obras.

## Evidencias
- **Tipo**: Visual · **Exigido**: captura revisada por el usuario y tests de la parte lógica.
- **Fallo inicial**: no se exige (Datos o Visual); si hay lógica, su aserción.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
