# Historia 060: El soak construye zanjas, muros y acequias

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), auditoría integral
> **Arreglo de**: auditoria-integral-detalle.md, AI-04
> **Estado**: Bloqueada (059; falta contar archivos)
> **Capa**: Herramientas
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
La línea base del soak está caducada y su partida no construye zanjas, muros ni acequias. El usuario decidió el 2027-01-01 ampliarla al renovarla, cuando estén los arreglos de acequias (056 a 059).

## Criterios de aceptación
- [ ] La partida del soak manda construir al menos una zanja, un muro y una acequia con agua, con órdenes y semilla fijas. Test antes.
- [ ] Dos ejecuciones iguales dan el mismo hash.
- [ ] Se crea la línea base nueva de 30 días y la de 10 días.

## Archivos
Por contar al pasar a `Lista` (≤ 5 de producción, en `tools/SimCli/`).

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
