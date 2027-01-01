# Historia 032: La pared se ve en el valle

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR6
> **Estado**: Bloqueada (030, 031 y la 045 de obras)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: una sola pared genérica en el MVP; las formas realistas son AR9.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 (pared).
**Pruebas**: CA-62 (se ve donde hay pared); captura.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0011, ADR-0020; aprobados.
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `WallRibbon` y `BuiltWallsNode` ya dibujan los muros como cintas.
- El terreno talla la zanja en el suelo; sobre la pared no hay suelo que tallar.

## Criterios de aceptación
- [ ] La pared se ve a los dos lados de la acequia donde el terreno no llega, con su coronación en el borde.
- [ ] Empalma con el terreno en los extremos de la hondonada, sin huecos.
- [ ] El agua se ve dentro, no por encima ni atravesándola.
- [ ] `godot-shaders-specialist` revisa si se toca un sombreador.
- [ ] Captura de una hondonada, una esquina y un extremo, y revisión del usuario.

## Archivos
Producción: 3 (≤ 5).
- `src/Presentation/View/DitchWallShape.cs` (nuevo)
- `src/Game/Water/DitchWallView.cs` (nuevo)
- `src/Game/Valley/ValleyView.cs`
Tests: `tests/Presentation.Tests/View/DitchWallShapeTests.cs`; el resto, por captura.

## Fuera de alcance
- Formas y materiales realistas: AR9 de la épica.

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 030, 031 y la 045 de obras.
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
