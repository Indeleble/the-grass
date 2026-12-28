# Historia 003: Campo de lo excavado por teselas

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 3 (y `godot/shaders/dug_field.txt`).

## Criterios de aceptación
- [ ] A partir de `PublishedEarthworks.Excavations` se calcula por teselas, cada 0,5 m, la distancia con signo al borde dibujado (margen 6 m) y la cota del fondo (manda el fondo más bajo). Líneas y arcos; esquema de teselas del campo de caminos. Test antes.
- [ ] Qué formas valen en cada casilla lo decide la «Regla para la 003» de la ficha 002, y solo si su suelo está en la cota del fondo. Tests: relleno, forma nueva más estrecha sobre una vieja, cancelada y terminada, cruce.
- [ ] Sin cambios no recalcula ni reserva; con un cambio, solo las teselas afectadas.
- [ ] Sin Godot.

## Archivos (3 nuevos en `src/Presentation/View`)

## Dependencias
002.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
