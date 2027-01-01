# Historia 039: La acequia de piedra se ve de piedra

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR7
> **Estado**: Bloqueada (035 y la 045 de obras)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: el jugador tiene que distinguirla de la de tierra sin abrir nada.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 1 y Requisitos visuales.
**Pruebas**: CA-68 (el tipo elegido se ve), por captura.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0011; aprobados.
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchField` lleva a la tarjeta la forma de la zanja, no su tipo.
- La 045 de obras cambia ese campo para las acequias estrechas: esta va detrás.

## Criterios de aceptación
- [ ] Fondo y paredes de piedra, distinguibles de la tierra a la distancia normal de juego.
- [ ] La unión de una de tierra con una de piedra no parpadea ni deja huecos.
- [ ] La de tierra se ve igual que antes.
- [ ] `godot-shaders-specialist` revisa el sombreador antes de pasarla a `Implementada`.
- [ ] Captura y revisión del usuario; coste de GPU anotado.

## Archivos
Producción: 3 (≤ 5).
- `src/Presentation/View/DitchField.cs`
- `src/Game/Terrain/ditch_field.gdshaderinc`
- `src/Game/Terrain/terrain_surface.gdshader`
Tests: `tests/Presentation.Tests/View/DitchFieldTests.cs`; el resto, por captura.

## Fuera de alcance
Nada más.

## Preguntas abiertas
- El recuento se repite tras la 045 de obras.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 035 y la 045 de obras.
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
