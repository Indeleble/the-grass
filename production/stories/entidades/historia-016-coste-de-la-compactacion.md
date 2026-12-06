# Historia 016: Coste de la compactación

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-mediciones
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado); criterios de ADR-0006
**Pruebas**: criterio 8 de ADR-0006
**Requisitos**: TR-determinismo-005
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado)
**Resumen del ADR**: compactación en orden dentro del presupuesto del cierre del día.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún resultado cambia; medir antes y después en `Release` con el equipo libre.
- Prohibido: complicar el código sin una mejora medida (comentario con porqué y medida).
- Límite: cierre del día 50 ms (referido a 10⁵ plantas).

## Criterios de aceptación
- [x] TD-117: (sin optimizar: ver Evidencias; decide la principal) se explica por qué `Compact` sin índices cuesta 3,2-3,9 ns por fila frente a los 1,3-1,5 de la historia 002; se optimiza si hay una mejora clara. La medida del 10 % de `Append` se repite con el equipo libre y se anota si es estable.
- [x] TD-118: se mide dónde se va el tiempo con `IdIndex` y `OwnerIndex`; se optimiza si hay una mejora clara, sin cambiar resultados. — `CompactionBreakdownTests.IdIndex_RemovalPhases_CostPerRow` y `OwnerIndex_RemovalPhases_CostPerRow`; no se optimiza: con el equipo libre cumple el límite (ver Evidencias).

## Archivos
- tests/Simulation.Tests/Entities/CompactionBreakdownTests.cs (nuevo; solo medida)
- Sin cambios en `src/Simulation/Entities/*`: no se optimiza (decisión de la principal y del usuario).

## Casos de prueba
N/A — medida y refactor con la batería en verde

## Evidencias
**Tipo**: Lógica · **Exigido**: cifras antes y después; batería en verde.
**Fallo inicial**: `TheGrass.Simulation.Tests.exe -explicit only -class …CompactionBreakdownTests` → `System.NotImplementedException : 1000 ReferenceLoop` (y las demás), commit 758fe99.
**Verde final**: commit c71c6e3. `dotnet build` 0 warnings · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln` 2747 pasan, 0 fallan. Las medidas son explícitas.

**Condiciones** (2026-12-06): Intel i7-13700HX (16 núcleos), 32 GB, Windows 11, equipo inactivo a propósito; `Release`, .NET 8, compilación escalonada por defecto salvo donde se dice `TC=0` (`DOTNET_TieredCompilation=0`, lo que pedía la nota de `TablePerformanceTests`). Una de cada diez filas marcada; 5 rondas tras una de calentamiento; mediana y rango (mín-máx) entre 2-3 procesos; ns por fila.

**TD-117 — `Compact` sin índices** (`Compact_CostPerRow`, ns/fila, mediana de las rondas, 2 procesos):
| Filas | Escalonada (por defecto) | `TC=0` | Historia 002 |
|---|---|---|---|
| 1.000 | 1,91 / 1,91 | 2,88-2,95 | 1,3 |
| 100.000 | 2,29 / 2,97 | 4,64-6,11 | 1,3 |
| 1.000.000 | 2,66 / 2,83 | 4,06-4,43 | 1,5 |
Con el equipo libre y la compilación escalonada cuesta 1,9-3,0 ns (no 3,2-3,9: aquello se midió con otras sesiones en marcha y con `TC=0`, que aquí es **más lento**: 2,9-6,1). Sigue estando entre 1,3 y 2 veces la cifra de la historia 002.
**Por qué** (`RemoveRows_CostPerRow`; ns/fila, 3 procesos): `ColumnStorage.RemoveRows` cuesta **1,2-1,7** por fila y almacenamiento (ids 1,21-1,75; marcas 1,18-1,37), y `Compact` sin índices recorre **dos** almacenamientos (ids y máscara de marcas): 2 × ~1,3 ≈ 2,6, que cuadra con 1,9-3,0. La cifra de la historia 002 (1,3) es la de **un** almacenamiento. Un bucle sobre un `long[]` plano da **0,48-0,66** ns/fila: el almacenamiento actual es 2,3-2,7 veces más lento que ese mínimo (inferencia: el bucle interno `Move` por ancho de fila con índices de matriz comprobados y el producto `to * Width`; no se ha perfilado el ensamblador). Una vía rápida para ancho 1 daría del orden de 1,0-1,3 ns/fila en total; no se ha implementado ni medido sobre `src`. A 10⁵ filas, `Compact` sin índices son 0,2-0,3 ms: no hay presión de presupuesto.
**`Append` frente a escritura directa** (equipo libre, 3 procesos por modo; umbral 10 %): escalonada: ids +1,8 % / −0,9 % / +1,2 %; marcas −10,3 % / −0,9 % / −5,2 %. `TC=0`: ids +1,2 / +4,5 / +1,5 %; marcas +1,2 / +0,7 / +3,7 %. **Estable y por debajo del 10 %** en las seis ejecuciones (las rojas de la historia 015, 11-13 %, eran con carga ajena).

**TD-118 — con índices** (`Compact_CostPerRow`, escalonada, ns/fila, 2 procesos; entre paréntesis ms por compactación de esas filas):
| Filas | Id | Owner | Both |
|---|---|---|---|
| 1.000 | 5,7-5,9 | 7,0-7,2 | 13,5-15,0 |
| 100.000 | 14,7-15,7 | 9,2-9,9 | 26,6-29,7 (**2,7-3,0 ms**) |
| 1.000.000 | 25,5-27,8 | 14,3-14,6 | 40,5-43,9 (**42,0-42,4 ms**) |
Con el equipo libre, 10⁶ filas con los dos índices tardan 42 ms (en la historia 015, con carga, 73 ms) y 10⁵ filas 2,7-3,0 ms: **cumple los 50 ms del cierre del día** en 10⁵ plantas con un margen de ~17× y hasta unas 1,1 M filas. Con `TC=0` serían 47-50 ns/fila (≈ 50 ms a 10⁶): ese modo no es el del juego.
**Dónde se va el tiempo** (`IdIndex_…` y `OwnerIndex_RemovalPhases_CostPerRow`; reproducciones de los bucles reales con ids que crecen y entradas liberadas reutilizadas, porque reconstruir el diccionario cada vez da cifras 4-5 veces menores por mejor localidad de memoria; las reproducciones dan ~65-100 % de lo real, a 10⁶ filas: `Both` de ids 15-20 ns frente a ~23 reales, de dueños 10-12 frente a ~12): 
- `IdIndex`, 10⁶ filas: leer los ids 0,6 ns · quitar las marcadas del diccionario 2,9-3,6 · **reescribir la fila de los supervivientes 15-16** · todo junto 15-20. Es **~80 %**: una escritura `_rows[id] = kept` por superviviente (el 90 % de las filas, porque todas las posteriores a la primera marca se mueven), con acceso disperso a un diccionario de 24 MB. A 10⁵ filas: 7,0 de 8,2.
- `OwnerIndex`, 10⁶ filas: desenlazar las marcadas (búsqueda binaria y `RemoveAt` en la lista del dueño) 7,1-7,6 · columna de dueños 1,3 · todo junto 10-12. A 10⁵: 3,5-4,8 y 1,2.
Qué cambiaría, si hiciera falta bajar de 42 ms a 10⁶: que `IdIndex` no reescriba cada fila (p. ej. no guardar la fila y resolver con la búsqueda binaria de `EntityTable.TryGetRow` sobre ids ordenados, o reconstruir el diccionario solo al compactar con muchas marcas), y que `OwnerIndex` guarde las ids de cada dueño sin `RemoveAt` por marca. Cualquiera complica el código: según la regla de la historia, no se hace sin una mejora medida que el presupuesto pida, y hoy no lo pide.

## Dependencias
- Depende de: historia 015 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: tests/Simulation.Tests/Entities/CompactionBreakdownTests.cs
1. `ReplayState` copia los bucles de `IdIndex.RemoveRows` y `OwnerIndex.Unlink`; si esos bucles cambian, las reproducciones dejan de medir lo real sin avisar — Consecuencia: cifras de desglose engañosas en una medida futura — Propuesta: deuda (disparador: cualquier cambio en `IdIndex`/`OwnerIndex`; contrastar con `Compact_CostPerRow`)
2. Las reproducciones dan entre ~65 y 100 % de lo real, no el total exacto — Consecuencia: el reparto por fases es orientativo — Propuesta: descartar (queda dicho en Evidencias)
3. La clase pasa de 300 líneas en conjunto con `ReplayState` — Consecuencia: ninguna (solo medida) — Propuesta: descartar

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 2 de 2 · **Desviaciones**: no se optimiza (la historia dice «si hay una mejora clara»: la hay en `RemoveRows` pero sin presupuesto que la pida; queda para la principal); sin soak (no cambia la simulación); el archivo de la historia es solo el de test nuevo · **Evidencias**: tests explícitos y tablas de Evidencias
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- ninguna
