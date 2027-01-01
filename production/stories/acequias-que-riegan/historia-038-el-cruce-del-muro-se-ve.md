# Historia 038: El hueco del bancal y las bocas del conducto se ven

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR3
> **Estado**: Bloqueada (024 y la 017f de obras)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: la acequia cruza el muro, y el muro dibujado tiene que mostrarlo.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13 y Requisitos visuales.
**Pruebas**: CA-65 (solo se abre esa celda), por captura.
**Requisitos**: TR-ohid-001, TR-agua-019.
**ADR**: ADR-0011, ADR-0020; aprobados.
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Los muros construidos se dibujan enteros (`BuiltWalls`, `WallRibbon`); nada los corta.

## Criterios de aceptación
- [ ] En un bancal, el muro tiene un hueco del ancho de la acequia y el agua cae por él.
- [ ] En una presa, el muro sigue entero y a cada lado se ve la boca del conducto.
- [ ] Sobre la coronación de la presa no se ve la zanja tallada.
- [ ] Quitar la acequia cierra el hueco en la publicación siguiente.
- [ ] Captura de los dos casos y revisión del usuario.

## Archivos
Producción: 3 (≤ 5).
- `src/Presentation/Tools/BuiltWalls.cs`
- `src/Game/Tools/WallRibbon.cs`
- `src/Game/Tools/BuiltWallsNode.cs`
Tests: `tests/Presentation.Tests/Tools/BuiltWallsTests.cs`; el resto, por captura.

## Fuera de alcance
Nada más.

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 024 y la 017f de obras.
- **Desbloquea**: —.
- **En serie con**: —.

## Evidencias
- **Tipo**: Visual · **Exigido**: captura revisada por el usuario y tests de la parte lógica.
- **Fallo inicial**: no se exige (Datos o Visual); si hay lógica, su aserción.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
