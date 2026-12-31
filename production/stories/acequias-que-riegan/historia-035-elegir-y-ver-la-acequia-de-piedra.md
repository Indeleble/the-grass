# Historia 035: Elegir la acequia de piedra y lo que gasta

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR7
> **Estado**: Bloqueada (033)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: con dos tipos, la herramienta tiene que dejar elegir.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 1 y 4; extensión, regla 32.
**Pruebas**: CA-68.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0016, ADR-0013; aprobados.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchTool` recibe un único `TypeId` fijo.
- En el MVP nada gasta material (D129): el resumen lo enseña, pero no se cobra.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] La herramienta ofrece los tipos que traiga `data/`; con uno solo, no enseña la opción.
- [ ] CA-68: la de tierra no pide material; la de piedra pide `bed_stone_m3_per_m2` × los m² de fondo y paredes, y el resumen lo suma.
- [ ] Cambiar el tipo parte el trazo, como cambiar el ancho.
- [ ] Los nombres de los tipos están en los dos idiomas.

## Archivos
Producción: 5 (≤ 5).
- `src/Presentation/Tools/DitchOptions.cs`
- `src/Presentation/Tools/DitchPlanController.cs`
- `src/Presentation/Tools/DitchPreview.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Presentation.Tests/Tools/DitchTypeOptionTests.cs`.

## Fuera de alcance
- El botón en el panel: [042](historia-042-elegir-el-tipo-en-el-panel.md). El aspecto de piedra: [039](historia-039-aspecto-de-la-acequia-de-piedra.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 033.
- **Desbloquea**: 039 y 042.
- **En serie con**: 031 (mismos archivos) y 015g a 015i de obras.

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
