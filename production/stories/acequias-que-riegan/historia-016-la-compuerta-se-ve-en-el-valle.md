# Historia 016: La compuerta se ve en el valle

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (003, 012 y 040)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: la posición de la hoja se tiene que leer en el mundo, sin etiquetas.
**Especificación**: `agua/obras-hidraulicas` (aprobada), Requisitos visuales; extensión, regla 33.
**Pruebas**: CE-32 (se ve en su cara).
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0011, ADR-0020; aprobados.
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- No hay ningún nodo que dibuje obras hidráulicas aparte del agua (`DitchWaterView`).
- `ValleyView.cs` cuelga las vistas del valle y ya pasa de 400 líneas: aquí solo se añade el nodo.

## Criterios de aceptación
- [ ] Las tres posiciones se distinguen a la distancia normal de juego: hoja abajo, a media altura y arriba.
- [ ] Una compuerta de borde mira a su lado; una a través cruza la acequia y ocupa su ancho.
- [ ] Al confirmar aparece y al cambiar la apertura la hoja se mueve en la publicación siguiente.
- [ ] Con la compuerta de borde abierta se ve salir el agua al campo en el juego (agua en la GPU).
- [ ] Captura con las cuatro situaciones y revisión del usuario.

## Archivos
Producción: 3 (≤ 5).
- `src/Presentation/View/GateShape.cs` (nuevo)
- `src/Game/Water/GateView.cs` (nuevo)
- `src/Game/Valley/ValleyView.cs`
Tests: `tests/Presentation.Tests/View/GateShapeTests.cs`; el resto, por captura.

## Fuera de alcance
- La ficha: [017](historia-017-la-ficha-de-la-compuerta.md). El sonido.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: madera, una hoja con dos postes y sin animación en el MVP]`.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 003, 012 y 040.
- **Desbloquea**: 017.
- **En serie con**: 017f de obras.

## Evidencias
- **Tipo**: Visual · **Exigido**: captura revisada por el usuario y tests de la parte lógica.
- **Fallo inicial**: no se exige (Datos o Visual); si hay lógica, su aserción.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
