# Historia 050: Limpieza de hidrología: guardado corrupto y reservas por paso

> **Épica**: hidrología · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores m1 y la parte barata de m2 de `2026-12-19-hidrologia-revision-independiente.md` (r354), agrupados por su recomendación.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0001, ADR-0029

## Criterios de aceptación
- [ ] CA-H050-1 (m1): al cargar, el resto por cara se valida (|r| < 2^30) (`WaterSaving.cs:150`, `WaterState.LoadFrom`); una sección corrupta da «guardado dañado» y no `OverflowException` tardío en `FaceCarry`. Test con sección corrupta, antes.
- [ ] CA-H050-2 (m2, parte barata): `WaterChunkSummarizer` reutiliza el arreglo `ChunkWater[ChunkCount]` en vez de clonarlo cada paso (`:61`) y no crea un cierre por trozo activo (`:73`); las llegadas (`ArrivalsByCell`, `WaterSources.cs:120-135`) se calculan una sola vez por paso. Test de reservas por paso (patrón del proyecto) y resultado idéntico.
- [ ] CA-H050-4 (menor previo de la revisión r376, 2026-12-19): si dos peticiones de la misma clave suman más que el máximo de un entero, el cierre de `WaterRequests` lanza un error de desbordamiento antes de vaciar sus listas, así que el paso falla en cada paso siguiente; y si ocurre en los depósitos, cada reintento vuelve a descontar las devoluciones del libro. Test primero: el desbordamiento rechaza la petición (o satura con diagnóstico) sin tumbar el paso ni tocar el libro. Probablemente son 1-2 archivos de `WaterProcesses.cs`; si con esto la 050 pasa de 5 archivos de producción, partir.
- [ ] CA-H050-3: el hash no cambia (el estado no cambia, solo el coste).

## Archivos
Producción: ≤ 3 (`WaterSaving.cs`/`WaterState.cs`, `WaterChunkSummarizer.cs`, `WaterSources.cs`); tests no cuentan. Recontar contra `main`.

## Fuera de alcance (descartado o movido, ver el informe r354)
m3 → criterio de 032b; m4 → criterio de 036; m5 → criterio de 032a; m6 descartado con motivo; el resto de m2 (LINQ con lluvia, arreglo del río) solo si `/perf-profile` a 4 km lo señala.

## Dependencias
Depende de: 005, 030, 031, 007, 008 (hechas). Después de la 048 (mismo `WaterSaving.cs`). Registro: `hallazgos-abiertos.md` (r354).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
