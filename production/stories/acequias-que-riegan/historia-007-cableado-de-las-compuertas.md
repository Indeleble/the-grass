# Historia 007: Las compuertas, en la partida

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (003, 005 y 006)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: cableado pronto: sin esto nada de lo anterior corre en una partida ni pasa el soak.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6.
**Pruebas**: CA-11, CA-12 y CA-64, en una partida montada.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D6), ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `SessionDitches` monta el registro y el manejador de las acequias. El agua se monta **antes** que las acequias (`SessionWorldSystems`), así que el puerto de compuertas necesita un intermediario, como `DeferredRoadFootprints` con los caminos.
- `SessionCommands` registra las órdenes y sus códecs.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Una partida construye una acequia con compuerta de borde, la abre y el agua sale al campo con balance exacto; al cerrarla deja de salir.
- [ ] Guardar con una compuerta abierta y otra cerrada, cargar y seguir da el mismo hash que no parar.
- [ ] Con 1 y con 16 hilos, el mismo hash.
- [ ] SimCli corre con el registro montado. Soak corto (`--seed 1 --days 10`), dos ejecuciones con el mismo resultado.

## Archivos
Producción: 4 (≤ 5).
- `src/Simulation/Session/SessionDitches.cs`
- `src/Simulation/Session/SessionWorldSystems.cs`
- `src/Simulation/Session/SessionWater.cs`
- `src/Simulation/Session/SessionCommands.cs`
Tests: `tests/Simulation.Tests/Session/SessionGatesTests.cs`.

## Fuera de alcance
- Publicarlas a la vista: [012](historia-012-publicar-las-compuertas.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
**El hash cambia**: entra el estado `gates`, aunque esté vacío. Se renueva la línea base del soak con permiso del usuario, y el punto del día 1 a las 12:00.

## Dependencias
- **Depende de**: 003, 005 y 006.
- **Desbloquea**: 009, 012, 016 y 037.
- **En serie con**: cualquier historia que monte algo en `Session/`.

## Evidencias
- **Tipo**: Integración · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
