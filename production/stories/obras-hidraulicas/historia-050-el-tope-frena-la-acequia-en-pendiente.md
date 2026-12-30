# Historia 050: El tope de un cuarto no frena la acequia en pendiente

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Bloqueada (036)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (revisión r1146)

## Contexto
El tope que deja salir un cuarto del agua de una celda limita la velocidad a 0,37 veces la de la onda; a pendiente 0,02 la acequia necesita más: llega tarde, sube y desborda. Medidas en `production/informes/revisiones/previa-r1144-medir-estrechas.md`. Con paredes y el doble de subpasos, las llegadas tarde bajan de 24 a 1 de 60; subir el tope sin más deja celdas en negativo.
**ADR**: ADR-0001 y ADR-0020 (aprobados), D4.

## Criterios de aceptación
- [ ] Test antes: los casos de la 034 a 0,02 (llegada ± 15 %, caudal ± 5 %, altura ± 10 %, nada fuera) sin `Skip`.
- [ ] También los tres casos al 80 % a pendiente 0,003 (0,2 × 1 a 45°; 1 × 1 a 0° y 45°; el temblor de 32 mm de este último lo quita la 036) (obras 034, 2026-12-30).
- [ ] Balance exacto y ninguna celda negativa.
- [ ] Se mide el coste en la gemela y en la GPU, y se busca algo más barato que doblar los subpasos de todo el mapa. Si cambia un ADR o el hash sin acequias, se propone y se para.

## Archivos
Contar antes de empezar (práctica 1 de épica).

## Dependencias
- Depende de: 036.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
