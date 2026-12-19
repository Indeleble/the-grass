# Historia 045: Limpieza de reservas, umbral del agua y cargas de muros

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores H4, M1, M2 y M3 de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`), agrupados por su recomendación.
> **Especificación**: `mundo/terraformacion` (aprobada) · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [ ] CA-H045-1 (H4): las reservas suman por sitio y variante antes de truncar a unidades (`EarthReservations.cs:166,173,197`), y filtran los candidatos con `Units = 0` (también los comprometidos); caso: comprometido partido 1,5 + 1,5 unidades reserva 3, no `null`.
- [ ] CA-H045-2 (M1): `CommittedEarth.Take` (`:111`) falla con un error con nombre si el invariante se rompe, no con `IndexOutOfRange`.
- [ ] CA-H045-3 (M2): `UnderwaterProcess` (`:34-35`) usa el umbral de entrada al agua que ya tiene `Stockpiles` (`_entersWaterAtMm`), una sola fuente.
- [ ] CA-H045-4 (M3): la carga de `Walls` (`:257-270`) comprueba que el tramo de cada sección exista y sea de muro; un guardado corrupto da «guardado dañado».
- [ ] CA-H045-5: sin cambio de hash en los casos normales; cada punto con su test antes.

## Archivos
Producción: 4 (`EarthReservations.cs`, `CommittedEarth.cs`, `UnderwaterProcess.cs`, `Walls.cs`); tests no cuentan. Recontar contra `main`.

## Fuera de alcance (descartados con motivo en el informe r353)
H5 y H6 (medir en la 023 / TD-463), M4 (lo corrige la recepción con `Full`), M5 (pocas decenas de acopios), M6 (decisión del usuario, no código).

## Dependencias
Después de la 043 (mismo archivo `EarthReservations.cs`). Registro: `hallazgos-abiertos.md` (r353).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors en commits aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
