# Historia 019: Los rangos de los atributos continuos van en milésimas exactas

> **Épica**: recursos-y-materiales · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo 3 (medio) de `2026-12-19-ciclovida-recursos-revision-independiente.md` (r397): `ResourceCatalogBinding.cs:73-81` lee `min`/`max` con `TryReal` y `ContinuousAttributeDefinition` los guarda en `double` (`ResourceAttributeDefinition.cs:41-48`); `Lot.RejectOutOfRange` (`Lot.cs:269-278`) compara con `Math.Ceiling(min * 1000)` y `Math.Floor(max * 1000)`. Un mod con `"max": 1.005` rechaza un lote justo en el máximo (1.005 × 1000 = 1004.9999999999999) y `"min": 0.0005` estrecha el rango en silencio. Contradice ADR-0004 (números exactos).
> **Especificación**: `produccion/recursos-y-materiales` (aprobada) · **ADR**: ADR-0004 (aprobado)

## Criterios de aceptación
- [ ] CA-H019-1: `min`/`max` se leen como milésimas enteras (`long`) con `QuantityConverter`; un valor que no es múltiplo de 0,001 da un error de diagnóstico con su línea.
- [ ] CA-H019-2: `Lot.RejectOutOfRange` compara en enteros, sin `double`; el hash del contenido pasa a escribir enteros (se anota el cambio de hash del contenido).
- [ ] CA-H019-3: tests con `1.005` (un lote exactamente en el máximo se acepta) y `0.0005` (error de diagnóstico), que fallan hoy por aserción; los datos base (0, 12, 3,5, 10) siguen cargando igual.
- [ ] CA-H019-4: se anota el cambio de hash de contenido (`data_hash`) y el hash del estado de la partida no cambia.

## Archivos
Producción: ≤ 4 (`ResourceCatalogBinding.cs`, `ResourceAttributeDefinition.cs`, `Lot.cs`, y el escritor del hash de contenido). Recontar contra `main`.

## Dependencias
Depende de: recursos-y-materiales 001-015 (hechas). Registro: `hallazgos-abiertos.md` (r397).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
