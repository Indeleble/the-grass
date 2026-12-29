# Historia 013: El talud de una zanja no cierra la otra en el cruce

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), regla 8 y «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado)
> **Origen**: `production/informes/revisiones/previa-r1101-zanjas-en-el-valle.md`, «Para una historia»; visto en la captura 03 de la 007.

## Criterios de aceptación
- [ ] Una forma vale también en una celda de su banda que está por debajo de su fondo por el talud de otra zanja que sigue en pie, si no se ha rellenado después y su obra ha llegado allí. Test antes, con taludes reales (`TargetSurface`), en grava, limo y arcilla y en los dos órdenes.
- [ ] No cambian la simulación ni el hash.
- [ ] Captura revisada por el usuario.

`[PREGUNTA: recomendado]` No avisar de «sin excavar» en celdas que ya bajó otra excavación; toca el evaluador y va aparte.

## Archivos (hasta 2)
`DugHistory`, `DugField`

## Dependencias
007.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
