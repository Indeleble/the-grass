# Historia 049: El caudal de una acequia no depende de los subpasos

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Lista (solo medir y proponer; el arreglo espera al usuario)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (hallazgo J6, revisión r1147)

## Contexto
La difusión θ (`diffusion_theta`) se aplica una vez por subpaso, así que una acequia que sale de un estanque recibe menos agua cuantos más subpasos haya. Cifras en `production/informes/revisiones/previa-r1143-caras-cortas.md`.
**ADR**: ADR-0001 (aprobado), difusión; ADR-0020 (aprobado), D4.

## Criterios de aceptación
- [ ] Test antes: 10 caras iguales desde un estanque dan el mismo caudal (± 5 %) con 1 y con 8 veces los subpasos del planificador (hoy falla).
- [ ] Se comprueba la causa probable (`FaceMoves.NeighbourFlow` y `LeavingSideways` no cuentan el canal de la celda).
- [ ] Si el arreglo cambia ADR-0001 o el hash, se propone con medidas (tormenta incluida) y se para hasta el sí del usuario.

## Archivos
Contar antes de empezar (práctica 1 de épica): gemela y GPU.

## Dependencias
- Depende de: 010. Desbloquea: 037.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
