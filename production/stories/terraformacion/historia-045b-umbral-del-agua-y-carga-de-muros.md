# Historia 045b: Una sola fuente para el umbral del agua y carga de muros validada

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Bloqueada (espera la integración de la 045, que cierra H4 y M1) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores M2 y M3 de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`), que la 045 no pudo hacer: con el código actual tocaban 6 archivos de producción (regla de parar en más de 5). Recuento de la sesión r382.
> **Especificación**: `mundo/terraformacion` (aprobada) · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [ ] CA-H045b-1 (M2): `UnderwaterProcess` (`:34-35`) usa el umbral de entrada al agua que ya tiene `Stockpiles` (`_entersWaterAtMm`, expuesto con una propiedad o método), una sola fuente. Además `ClosingSurroundings.cs:19` y `CellExtractionQuery.cs:26` lo recalculan: pasan a leer la misma fuente (si no caben en 5 archivos, quedan para una tercera y se anota).
- [ ] CA-H045b-2 (M3): la carga de muros comprueba que el tramo de cada sección exista y sea de muro; un guardado corrupto da «guardado dañado» y no cambia nada. `Walls.ReadRows` no ve los segmentos, así que la comprobación va en `WorkOrders.Saving.cs:58-62`, antes de `Restore`, para que una carga fallida no deje el estado a medias (test: carga con un tramo inexistente y otra con un tramo que no es de muro; el estado queda igual que antes).
- [ ] CA-H045b-3: sin cambio de hash en los casos normales; cada punto con su test antes.

## Archivos
Producción: `UnderwaterProcess.cs`, `Stockpiles.cs`, `Walls.cs` (si hace falta), `WorkOrders.Saving.cs` (4), más los dos de M2 si caben (`ClosingSurroundings.cs`, `CellExtractionQuery.cs`): recontar contra `main` y, si pasan de 5, partir en M2 y M3. Tests no cuentan.

## Dependencias
Después de la 045 (mismos archivos de reservas) integrada. Registro: `hallazgos-abiertos.md` (r353, M2 y M3).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors en commits aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
