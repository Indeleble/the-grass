# Historia 096: Con la herramienta de caminos, la zanja sin confirmar se ve tenue y «pendiente»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la 095)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r741, de la previa r740)

## Contexto
**Origen**: previa r740 de la 088c (captura 4: la zanja se ve a plena intensidad desde Caminos). Parte 2 de 2; la 1 es la 095.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 7; requisitos visuales, «Plano sin confirmar».
**Pruebas**: CA-03e (la parte del terreno).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6; ADR-0017 (aprobado).
**Ensamblados**: Presentation y Game · **APIs de Godot**: las de la 095

### Qué hay hoy (leído en el código, `61e283c5`)
- `TrenchSight.Excavates` (`TrenchSight.cs:65`) es cierto con cualquier herramienta abierta si la última subherramienta de terreno es Excavar: desde Caminos la zanja se ve como activa; con otra subherramienta de terreno no se ve.
- `TakeDrawing` solo rehace el dibujo si cambian la versión o el resultado (`:76-77`): pasar de Caminos a Terreno no cambia ninguno de los dos.

## Criterios de aceptación
- [ ] CA-H096-1: con Caminos activa y una zanja sin confirmar, `TakeDrawing` da un dibujo marcado pendiente, con la única marca de texto `tools.mark.pending_plan`, sin avisos de «tramo sin excavar», y sin fantasma. Test antes que el cambio (firma que compile primero; aserción que falla: el dibujo no está marcado pendiente). `[PREGUNTA: aplicada la recomendada: los avisos del plano pendiente no se muestran hasta volver a su herramienta]`
- [ ] CA-H096-2: se ve así sea cual sea la última subherramienta de terreno elegida.
- [ ] CA-H096-3: cambiar de Terreno a Caminos y volver da un dibujo nuevo en cada cambio, aunque la versión del plano no cambie; sin cambios, `TakeDrawing` devuelve null.
- [ ] CA-H096-4: sin herramienta abierta no se dibuja nada (tests de la 088c en verde sin cambiarlos); sin contenido no hay marca.
- [ ] Captura (la revisa el usuario): desde Caminos, la zanja pendiente tenue y con «pendiente»; junto con la de la 095, los dos sentidos de CA-03e.

## Archivos
Producción: 2 (≤ 5).
- src/Presentation/Tools/TrenchSight.cs
- src/Game/Tools/TerrainToolNode.cs (pasa el estado al dibujo)
Tests: `tests/Presentation.Tests/Tools/TrenchSightTests.cs`.

## Fuera de alcance
Los planos de área (089b) y de muro (088d): quien los añada mantiene la regla para ellos.

## Dependencias
Depende de: 095 (parámetro de `PlanDrawing` y clave de texto). En serie con 097, 089b y 088d (`TerrainToolNode.cs`).

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
