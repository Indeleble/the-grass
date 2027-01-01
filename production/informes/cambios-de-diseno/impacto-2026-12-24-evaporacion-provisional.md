---
titulo: Evaporación provisional por estación en los datos del agua
sistema: agua/hidrologia
estado: borrador
fecha: 2026-12-24
relacionados:
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - production/epics/hidrologia.md
  - production/epics/vegetacion.md
---

# Evaporación provisional por estación

## Decisión
El usuario (2026-12-24) respondió «Si» a: «¿Pongo cuatro valores fijos de evaporación, uno por estación, en los datos del agua hasta que haya clima?».

Valores de `mundo/clima` (aprobada, regla 5 y «Parámetros»): primavera 4, verano 7, otoño 3, invierno 1 mm por día natural. No se propone ninguno nuevo. Clima los sustituirá.

## Cambios
- Especificación de hidrología: F4 (origen de ET0) y «Parámetros» (párrafo y tabla provisionales). No cambian reglas ni fórmulas.
- Sin cambios en `data/` ni en código: los datos los pone vegetación 034.
- `pruebas.md`, ADR-0013 y el registro TR: sin cambios.

## Estados
| Historia | Antes | Ahora | Archivos de producción | Motivo |
|---|---|---|---|---|
| vegetación 034 | Bloqueada | Lista | 5 | Era la pregunta 2 de la épica |
| hidrología 032a | Lista | Lista | 5 | Dependencias hechas; recibe la ET0 en la entrada del paso |
| hidrología 032b | Lista | Lista | 5 | Depende de 032a |
| hidrología 033a | Lista | Bloqueada | 5 | La partida no recibe la línea central del cauce |
| hidrología 033b | Lista | Bloqueada | 4 | Por la 033a |
| hidrología 034a | Lista | Lista | 5 | Depende solo de 032b |
| hidrología 034b | Lista | Bloqueada | 5 | Por la 033a, a través de 033b |

Las fichas 002, 004 y 026 de vegetación no se han tocado.

## Hallazgo: la línea central del cauce
La 033a ya avisaba: si la partida no trae la línea central, se para. Comprobado el 2026-12-24: `InitialTerrain` e `InitialStaticWater` entregan celdas, no la línea ordenada, y `TerrainHandOff` no pasa la que la generación tiene. Es el mismo prerrequisito que CA-H047-1 (historia 047, bloqueada). No tiene historia propia.

## Pendiente
- Escribir la historia de generación que entrega la línea central (primera parte de la 047). Sin ella no avanzan 033a, 033b, 034b ni, por tanto, vegetación 021 en adelante.
- `[PREGUNTA: aplicada la recomendada]` 032b, CA-H032b-R1: aceptar y documentar el atajo del hueco del acuífero por celda; repartirlo exigiría un sexto archivo.
- Las historias 035 a 039c, que dependen de la 033a, no se han revisado aquí.

## Preguntas abiertas
- La de CA-H032b-R1 (arriba).
