# Historia 034: Matriz de extremos reducida de las garantías del valle

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`) · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica (solo tests) · **Estimación**: S
> **Origen**: hallazgo M1 (medio) de `2026-12-19-generacion-revision-independiente.md` (r358): `tests/Simulation.Tests/MapGeneration/ValleyGuaranteeTests.cs:14-57` parte siempre de `MapTestData.Base`; solo varían `pendiente_cauce_min` y la sección del cauce (CA-27); CA-23 (matriz de extremos) no tiene test, y su historia, la 022, está bloqueada por SimCli y la vista aunque esta parte no los necesita. Un mod con `niveles_terraza` 1 o 3, 12 ramblas, 5 meandros, `radio_inicio_llano_m` 150 o `ancho_rambla_max_m`/`profundidad_rambla_m` en su máximo pasa la validación y generaría valles sin red. Los defectos 024, 025, 028 y CA-12d salieron así.
> **Especificación**: `mundo/generacion-del-mapa` (aprobada), CA-23 · **ADR**: ADR-0009. Conviene que vaya antes de la 032 (garantías con formas naturales).

## Criterios de aceptación
- [ ] CA-H034-1: una `Theory` con `[Trait("Category", "Slow")]`, un caso por parámetro de la tabla de datos de generación en su mínimo y en su máximo (el resto en base), 2 semillas por caso (una normal y una difícil), que pasa `ValleyGuarantees.Violations` y exige cero violaciones. La matriz completa con 10 semillas, `Explicit`.
- [ ] CA-H034-2 (m6): CA-05c y CA-05f («en todo el valle», «cualquier punto del borde superior») se comprueban con perpendiculares cada 100 m (no solo 5 por orilla y la del inicio, `ValleyGuarantees.Valley.cs:23`) en las semillas de la suite.
- [ ] CA-H034-3 (m7): un hash de referencia más con un conjunto de datos extremos y otro con una semilla difícil (ahora `ValleyHashTests.cs:31-38` fija solo `valle-1` y `valle-2` con datos base), de modo que un cambio que solo altere otros valles obligue a subir la versión del generador.
- [ ] CA-H034-4 (m8): «toda celda del cauce tiene dos vecinas de cauce» (`StaticWaterMapTests.cs:48`) se comprueba sobre las 10 semillas difíciles, no solo `valle-1`.
- [ ] CA-H034-5: si un caso falla, no se arregla aquí: se abre su historia de arreglo con el escenario mínimo (semilla y datos).

## Archivos
Producción: 0. Tests: `ValleyGuaranteeTests.cs`, `ValleyGuarantees.Valley.cs`, `ValleyHashTests.cs`, `StaticWaterMapTests.cs` (no cuentan). Los de `Slow` llevan la etiqueta; el tiempo total de los lentos se anota en la ficha.

## Dependencias
Depende de: 019, 023, 029 (hechas). No depende de SimCli ni de la vista. Registro: `hallazgos-abiertos.md` (r358).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación (aquí, los casos que fallen se anotan como hallazgos).
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo tests)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
