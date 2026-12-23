# Historia 092: El clic que no se puede colocar por mezclar excavar y rellenar dice por qué

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 089b)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r725: ficha nueva; sale de la 089b)

## Contexto
**Origen**: la [089b](historia-089b-rellenar-un-area-en-el-valle.md) ignora sin mensaje el clic en Rellenar con una zanja pendiente, y al revés. No cabe en sus 5 archivos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), casos límite: «Si un clic se rechaza […]: no se coloca nada y un mensaje breve dice por qué».
**Requisitos**: TR-trazado-010.
**ADR** (aprobados): ADR-0016, D6 y D7; ADR-0027 (textos en archivos de idioma).
**Ensamblados**: Presentation, Game · **APIs de Godot**: la etiqueta junto al cursor de la 088c

## Criterios de aceptación
- [ ] El controlador da el motivo (una clave de texto) del clic que no se puede colocar: cuando la subherramienta es de una acción distinta de la del plan pendiente (excavar, rellenar o, si la 088d ya está integrada, muro: en cualquier combinación); sin mezcla no da ninguno. Test antes que la implementación (firma que compile primero; aserción que falla: la clave en Rellenar con zanja pendiente).
- [ ] El rechazo no añade pasos al historial ni cambia el plano. Test.
- [ ] Si la 092 se hace antes que la 088d, la 088d añade el muro al motivo y su texto.
- [ ] Un texto por cada acción pendiente (excavar, rellenar y, con la 088d, muro) existe en `en` y `es`, dice qué plan está pendiente y que hay que confirmarlo o descartarlo.
- [ ] Cableado y captura (la revisa el usuario): tras el clic rechazado el mensaje se ve junto al cursor, y se quita en cuanto el motivo deja de cumplirse (por ejemplo, al deshacer hasta vaciar el plano; test en el controlador), con el siguiente clic admitido, al cambiar de subherramienta o de herramienta, al confirmar y al descartar. `[PREGUNTA: aplicada la recomendada: sin temporizador, porque la especificación no fija la duración de «breve» y un parámetro nuevo en data/ pasaría de 5 archivos]`

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/TerrainPlanController.cs (el motivo del clic rechazado)
- src/Game/Tools/TerrainToolNode.cs (lo muestra y lo quita)
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `tests/Presentation.Tests/Tools/TerrainPlanControllerTests.cs`.

## Fuera de alcance
- Mensajes de otros clics rechazados (punto demasiado cerca del anterior, los de caminos); mezclar excavar y rellenar en un plan.

## Deuda
- `comprobar-deuda.ps1` (`TerrainPlanController.cs`, `TerrainToolNode.cs`): ninguna EXACTA; CARPETA TD-519 en `src/Game/Tools/` (no se cumple aquí).

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak. Como cambia `data/`, se pasan también las lentas de `Content`, `Session` y `SimCli`.

## Dependencias
- Depende de: 089b.
- En serie con: 088d y 088e (`TerrainPlanController.cs`, `TerrainToolNode.cs`).

## Evidencias
**Tipo**: Lógica (con captura) · **Exigido**: test xUnit escrito antes que la implementación y en verde; captura revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
