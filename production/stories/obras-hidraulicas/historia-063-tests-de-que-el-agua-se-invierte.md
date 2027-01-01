# Historia 063: Tests de que el agua de una acequia se invierte sola

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
El usuario confirmó el 2027-01-01 que las acequias no tienen sentido único. El cálculo ya lo cumple (regla 3; ADR-0020); faltan casos sin test.

## Criterios de aceptación
- [ ] Si el río baja, el agua de la acequia vuelve a él por la toma.
- [ ] El flujo se invierte con el fondo inclinado y en dos acequias encadenadas, cuando el agua supera el fondo.
- [ ] La inversión se comprueba también en el cálculo por tarjeta gráfica.

Son tests de no regresión: si alguno falla, es un defecto y se arregla en la misma rama.

## Archivos
Solo tests (`tests/Simulation.Tests/Water/`).

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] /revisar-codigo aprobado.
