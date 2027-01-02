# Historia 060: El soak construye zanjas, muros y acequias

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), auditoría integral
> **Arreglo de**: auditoria-integral-detalle.md, AI-04
> **Estado**: Lista (056 a 059 hechas; archivos contados el 2027-01-01)
> **Capa**: Herramientas
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
La línea base del soak está caducada y su partida no construye zanjas, muros ni acequias. El usuario decidió el 2027-01-01 ampliarla al renovarla, cuando estén los arreglos de acequias (056 a 059).

## Criterios de aceptación
- [ ] Hay una partida grabada con semilla 1 que manda una zanja, un muro y una acequia. Un test la repite y falla si alguna orden se rechaza, si falta alguna de las tres obras o si al acabar el día 1 la acequia no lleva agua. Test antes.
- [ ] Dos ejecuciones iguales con `--recording` dan el mismo hash.
- [ ] Se crea la línea base nueva de 30 días y la de 10 días con esa partida.

## Archivos
Producción: 0, comprobado sobre el código (2027-01-02): SimCli ya repite una partida con `--recording` (montaje 045), las órdenes de acequia y de obras de tierra y muro tienen códec en la raíz, y los muros se levantan sin colonos.
- tests/Simulation.Tests/soak/works-s1.tgrec (nuevo; `GameRecordingWriter` pone la extensión)
- tests/Simulation.Tests/SimCli/SoakWorksRecordingTests.cs (nuevo: la graba y la comprueba)
- tests/Simulation.Tests/soak/baseline-s1-d10.json y baseline-s1-d30.json

`[PREGUNTA: aplicada la recomendada: partida grabada, no una opción nueva de SimCli que invente las órdenes]`. Si hace falta tocar producción, se para y se recuenta (≤ 5).
**Para la principal:** la orden del soak pasa a `--recording` en `.claude/rules/sesiones.md` y en la skill `soak-test`.

## Qué cambia en el hash, la huella y el soak
Cambia la partida del soak: líneas base nuevas.

## Dependencias
- Depende de: 056, 057, 058, 058a, 059.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
