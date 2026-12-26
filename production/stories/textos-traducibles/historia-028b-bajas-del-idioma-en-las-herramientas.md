# Historia 028b: Las herramientas sueltan la suscripción al idioma

> **Épica**: textos-traducibles · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación · **Tipo**: Integración · **Estimación**: XS
> **Origen**: hallazgos H1 y H3 de `previa-r871-textos-028.md` (arreglo de la 028). **Paga**: sin TD (hallazgos)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada), cambio de idioma · **ADR**: ADR-0027 (aprobado)
> **Cambia la simulación**: no. **Visible**: no (el comportamiento en pantalla no cambia).

## Defectos comprobados en el código
- `Game/Tools/ToolPanel.cs`, `TerrainToolNode.cs` y `RoadToolNode.cs` se suscriben a `ITextCatalogue.LanguageChanged` con una lambda que no se puede dar de baja: el catálogo (`/root/Texts`) retiene los nodos liberados.

## Criterios de aceptación
- [x] CA-H028b-1: un cambio de idioma sigue llegando al que se suscribe. (`AChangeOfLanguage_RunsTheAction`)
- [x] CA-H028b-2: tras soltar la suscripción no llega, y soltarla dos veces no falla. (`AfterDisposing_AChangeOfLanguageIsNotHeard`)
- [x] CA-H028b-3: las tres herramientas sueltan la suscripción en `_ExitTree`. Sin test (nodos de Godot): por lectura.

## Archivos (4)
`Presentation/Text/LanguageSubscription.cs` (nuevo), `Game/Tools/ToolPanel.cs`, `TerrainToolNode.cs`, `RoadToolNode.cs`.

## Dependencias
La 028.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LanguageSubscription"`, con la clase vacía): fallan los 2.
```
AChangeOfLanguage_RunsTheAction [FAIL] Assert.Equal() Failure: Values differ  Expected: 1  Actual: 0
AfterDisposing_AChangeOfLanguageIsNotHeard [FAIL] Assert.Equal() Failure: Values differ  Expected: 1  Actual: 0
```
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2534 y Simulation 10152 pasan, 0 fallan, 5 omitidos. Build del juego sin warnings; `dotnet format --verify-no-changes` en lo tocado.

## Revisión de código
Autorrevisión (2026-12-26), pendiente el repaso independiente. `comprobar-premisas.ps1`: sin hallazgos. `comprobar-deuda.ps1`: sin deudas EXACTA. Presentación pura; las tres herramientas sueltan la suscripción en `_ExitTree` (en `RoadToolNode`, dentro de `Unsubscribe`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
