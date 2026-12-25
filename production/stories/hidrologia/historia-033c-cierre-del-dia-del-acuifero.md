# Historia 033c: Cierre del día del acuífero, factores y descarga por paso

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista (2026-12-25, sesión r781: 1 archivo de producción contado contra `4366270e`). No espera a nada ni comparte archivos
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-033c-cierre-del-acuifero
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [033](historia-033-cierre-del-dia-de-la-humedad-hash-y-guardado.md), sacada de la 033a el 2026-12-25.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0, F3, F5
**Pruebas**: `pruebas.md` (en borrador), CA-44 · **Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D6 · **Ensamblado**: Simulation · **APIs de Godot**: Ninguna

Ya existen `Aquifer.CloseDay`, `AquiferReaches` y las sumas por trozo (`IWaterSolver.TakePercolation`, en unidades de 4.096 f). Falta la pieza que las une.

## Criterios de aceptación
- [ ] Las sumas por trozo se pasan a f (× 4.096) y se reparten entre tramos. Un trozo con celdas de dos tramos da a cada uno en proporción a sus celdas en ese trozo, en enteros; el resto va al tramo de menor índice. La suma por tramos es igual a la suma por trozos, diferencia 0. `[PREGUNTA: aplicada la recomendada: reparto por celdas; resuelve la pregunta 12 del ADR-0013 sin tocar el solver]`
- [ ] Al cerrar, cada tramo entra en `Aquifer.CloseDay` y V queda entre 0 y V_max; el agua que no cabe sale ese día en la descarga.
- [ ] El factor del tramo para el día siguiente es min(1, hueco / percolación del día cerrado) en Q16, redondeado hacia abajo; 1 si ese día no percoló. `[PREGUNTA: aplicada la recomendada]`
- [ ] La descarga D se entrega paso a paso durante el día siguiente en aportes de 0,1 L enteros sobre las celdas de cauce del tramo: ningún paso difiere de otro en más de 1 unidad por tramo, lo que no llega a una unidad queda como resto del tramo, y aportado + resto = D.
- [ ] Los aportes de un paso salen ordenados por celda y sin repetidas. Un tramo sin celdas de cauce conserva su descarga pendiente y no pierde agua.
- [ ] Antes del primer cierre no hay aportes y todos los factores valen 1.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: el cierre ≤ 5 ms a 4 km (agua-nucleo §10), sin recorrer celdas: el reparto trozo-tramo se calcula al construir]`. Se anota; la clave `soil_day_close_budget_ms` no se añade hasta que algo la lea.

## Fuera de alcance
- Quién lo llama (033d), hash y guardado (033b), pozos.

## Archivos
- src/Simulation/Water/SoilDayClose.cs (nuevo)
- Test: tests/Simulation.Tests/Water/SoilDayCloseTests.cs (nuevo)

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 023, 032b (hechas). Desbloquea: 033d.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
