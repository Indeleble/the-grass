# Historia 028b: Las herramientas sueltan la suscripción al idioma

> **Épica**: textos-traducibles · **Estado**: En curso · **Capa**: Presentación · **Tipo**: Integración · **Estimación**: XS
> **Origen**: hallazgos H1 y H3 de `previa-r871-textos-028.md` (arreglo de la 028). **Paga**: sin TD (hallazgos)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada), cambio de idioma · **ADR**: ADR-0027 (aprobado)
> **Cambia la simulación**: no. **Visible**: no (el comportamiento en pantalla no cambia).

## Defectos comprobados en el código
- `Game/Tools/ToolPanel.cs`, `TerrainToolNode.cs` y `RoadToolNode.cs` se suscriben a `ITextCatalogue.LanguageChanged` con una lambda que no se puede dar de baja: el catálogo (`/root/Texts`) retiene los nodos liberados.

## Criterios de aceptación
- [ ] CA-H028b-1: un cambio de idioma sigue llegando al que se suscribe. (`AChangeOfLanguage_RunsTheAction`)
- [ ] CA-H028b-2: tras soltar la suscripción no llega, y soltarla dos veces no falla. (`AfterDisposing_AChangeOfLanguageIsNotHeard`)
- [ ] CA-H028b-3: las tres herramientas sueltan la suscripción en `_ExitTree`. Sin test (nodos de Godot): por lectura.

## Archivos (4)
`Presentation/Text/LanguageSubscription.cs` (nuevo), `Game/Tools/ToolPanel.cs`, `TerrainToolNode.cs`, `RoadToolNode.cs`.

## Dependencias
La 028.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
