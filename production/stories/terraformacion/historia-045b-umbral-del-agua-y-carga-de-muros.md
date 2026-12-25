# Historia 045b: Una sola fuente para el umbral del agua y carga de muros validada

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Lista (la 045 ya está integrada) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores M2 y M3 de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`), que la 045 no pudo hacer: con el código actual tocaban 6 archivos de producción (regla de parar en más de 5). Recuento de la sesión r382.
> **Especificación**: `mundo/terraformacion` (aprobada) · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [ ] CA-H045b-1 (M2): la fórmula del umbral de entrada al agua vive en un solo sitio, una función estática de `Stockpiles` (milímetros visibles + histéresis en milímetros). La usan `Stockpiles` (`:61`), `UnderwaterProcess.EntersAtMm` (`:34-35`, que conserva su firma; `ClosingSurroundings` sigue llamándola y no cambia) y `CellExtractionQuery` (`:26-27`, que hoy redondea la suma). Refactor sin cambio de comportamiento: commit `refactor` aparte y no hay test que pueda fallar antes; lo cubren los de `Underwater`, `CellExtraction` y `CancelClosing` en verde. No se cambian constructores: quitar `parameters` de esos dos obligaría a tocar `SessionTerraforming.cs` (6.º archivo).
- [ ] CA-H045b-2 (M3): la carga de muros comprueba que el tramo de cada sección exista y sea de muro; un guardado corrupto da «guardado dañado» y no cambia nada. `Walls.ReadRows` no ve los segmentos, así que la comprobación va en `WorkOrders.Saving.cs:58-64`, antes de `Restore` (los ids y las tareas están en `Segments.SavedRows`; los tramos de obra nunca se borran y demoler quita la sección del muro, así que un guardado sano la pasa), para que una carga fallida no deje el estado a medias (test: carga con un tramo inexistente y otra con un tramo que no es de muro; el estado queda igual que antes).
- [ ] CA-H045b-3: sin cambio de hash en los casos normales; M3 con su test antes.

## Archivos
Producción: 4, contados contra `af97825f` (r789): `Stockpiles.cs`, `UnderwaterProcess.cs`, `CellExtractionQuery.cs`, `WorkOrders.Saving.cs`. Tests no cuentan.

## Dependencias
Después de la 045 (mismos archivos de reservas) integrada, y después de la 050b (mismo `WorkOrders.Saving.cs`). Registro: `hallazgos-abiertos.md` (r353, M2 y M3).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors en commits aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
