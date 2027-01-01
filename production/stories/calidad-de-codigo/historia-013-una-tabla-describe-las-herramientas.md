# Historia 013: Una tabla describe cada herramienta

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H2)
> **Estado**: Bloqueada (162 de herramientas)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `ToolSelector` elige por `ToolKind` en `:99`, `:110` y `:228`, guarda un campo de opciones por herramienta (`:59-61`), las restaura a mano (`:220-222`) y tiene el perfil de cada subherramienta en `:240`. Su texto está en `ToolPanel.cs` (`SubToolNames`). Olvidar un sitio falla al jugar, no al compilar.
**Qué hace**: `ToolDescriptor` reúne opciones, plan, subherramientas, perfil y clave de texto. El selector y el panel leen la tabla.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0011 y ADR-0027 (aprobados) · **Ensamblado**: Presentation y Game · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] CA-H013-1: un test, escrito antes, recorre todos los valores de `ToolKind` y `SubTool` y falla si alguno no tiene descriptor completo.
- [ ] CA-H013-2: cada clave de texto de la tabla existe en los dos idiomas de `data/locale/`; un test lo comprueba.
- [ ] CA-H013-3: `ToolSelector` no tiene `switch` por herramienta ni un campo de opciones por cada una; `ToolPanel` no tiene `SubToolNames`.
- [ ] CA-H013-4: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones.
- [ ] CA-H013-5: la ficha anota cuántos archivos tocaría ahora una subherramienta nueva.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción:
- src/Presentation/Tools/ToolDescriptor.cs (nuevo)
- src/Presentation/Tools/ToolSelector.cs
- src/Game/Tools/ToolPanel.cs

## Fuera de alcance
El árbitro del panel (012); dar herramientas a los mods.

## Dependencias
Depende de: 162 de herramientas (toca `ToolPanel.cs`). Recomendado **antes** de acequias 014 (subherramienta Compuerta), que añade una fila y toca `ToolSelector` y `ToolPanel`.

## Evidencias
**Exigido**: test de la tabla y los existentes en verde.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
