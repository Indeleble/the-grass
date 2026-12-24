# Historia 036: El ruido no hunde la orilla de las ramblas y el drenaje respeta la altura máxima

> **Épica**: generacion-del-mapa · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A12 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-399, TD-424
> **Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobada), reglas 4 y 5; pruebas CA-13e · **ADR**: ADR-0009 (aprobado)
> **Cambia la simulación**: sí, **cambia el valle** (aprobado por el usuario el 2026-12-24): sube `GeneratorVersion` y se renuevan los hashes de referencia.

## Defectos comprobados en el código
- `MapGeneration/NoiseMask.cs` (`OffsetAt`): en la franja de rampa junto a una rambla en ladera o meseta, el ruido negativo baja el terreno junto al borde y deja depresiones que arregla después el remate.
- `MapGeneration/Drainage.cs` (`Reach`) rellena a `celda + paso` sin tope; una celda junto a un ruido recortado a `altura_max_m` (`ChunkRelief.cs:~165`) puede quedar unos milímetros por encima.

## Criterios de aceptación
- [ ] CA-H036-1: con un ruido de prueba negativo constante, una celda de ladera dentro de la franja de rampa de una rambla recibe desviación ≥ 0. Hoy falla: es negativa (`NoiseMask.OffsetAt`).
- [ ] CA-H036-2: fuera de la franja el ruido negativo no cambia.
- [ ] CA-H036-3: un hoyo cuyo borde está en el tope se rellena sin pasar del tope. Primero el parámetro de tope en `Drainage`; hoy falla por aserción.
- [ ] CA-H036-4: las garantías sobre semillas (`ValleyGuarantees`) comprueban además que ninguna celda pasa de `max_height_m` y siguen en verde; `ValleyHashTests` con los hashes nuevos.

## [PREGUNTA: aplicada la recomendada]
En la franja de rampa de una rambla se descarta solo el ruido negativo (el positivo se atenúa como hoy).

## Punto de la tanda que NO se sostiene (se quita)
- **TD-420** (ramblas de ≤ 0,16 m en el lecho seco): no es un error de código. La boca tiene que cumplir la pendiente de cruce de las orillas del cauce (CA-12d) y el fondo de la rambla baja siempre hasta la boca (CA-04c); con el lecho seco llano, el fondo no puede quedar más hondo que en la boca. Para que sean más hondas hay que cambiar la especificación (eximir de CA-12d la boca de la rambla, como la de la charca). **Queda para el usuario.**

## Archivos (4)
`MapGeneration/NoiseMask.cs`, `MapGeneration/Drainage.cs`, `MapGeneration/MapFinishing.cs` (pasa el tope), `MapGeneration/GeneratedMap.cs` (`GeneratorVersion` 5 → 6, línea 25).

## Dependencias
Ninguna de archivos sin integrar. Orden recomendado: después de la 035, que exige el mismo hash que `main`. Va antes que la 030 (bloqueada), que toca `NoiseMask` y preveía la versión 6: tomará la siguiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
