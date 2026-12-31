# Historia 031: La opción «pared» en la herramienta

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR6
> **Estado**: Bloqueada (029 y las cantidades de piedra y tierra)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: el jugador activa la pared y ve su altura y lo que gasta.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 3 y 4; extensión, regla 32.
**Pruebas**: CA-63 (el motivo), CA-08 (la tierra) y CE-27.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0016, ADR-0020; aprobados.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchOptions` guarda ancho, hondo, toma y pendiente por trazo.
- `ditch_wall_stone_m3_per_m2` y `ditch_wall_earth_m3_per_m2` están «por fijar» en la especificación.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] La pared es una opción del trazo, apagada por defecto, y deshacer la recupera.
- [ ] El resumen suma su piedra y su tierra; la tierra sale primero de lo excavado (CA-08).
- [ ] Por encima del máximo, el tramo sale con `ditch_wall_too_high` y su texto, en los dos idiomas.
- [ ] Cambiar la opción en un trazo seleccionado solo cambia ese trazo.

## Archivos
Producción: 5 (≤ 5).
- `src/Presentation/Tools/DitchOptions.cs`
- `src/Presentation/Tools/DitchPlanController.cs`
- `src/Presentation/Tools/DitchRejectionTexts.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Presentation.Tests/Tools/DitchWallOptionTests.cs`.

## Fuera de alcance
- Los dos datos de cantidades: se añaden en una ficha de datos en cuanto el usuario los fije (los cuatro archivos de los tipos de acequia).
- El botón en el panel del juego: [041](historia-041-boton-de-pared-en-el-panel.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 029; cantidades por m² decididas.
- **Desbloquea**: 032 y 041.
- **En serie con**: 015g a 015i de obras; 004, 014, 020 y 025 (archivos de idioma).

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
