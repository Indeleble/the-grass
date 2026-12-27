# Historia 149: De lejos, los patrones de las marcas se siguen leyendo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador · **Capa**: Presentación · **Tipo**: Visual
> **Origen**: previa r924-141 (2026-12-27): los patrones van en metros del mapa y de lejos se vuelven un tinte liso
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Patrones a escala de pantalla»

## Criterios de aceptación
- [ ] CA-H149-1: el rayado y los demás patrones de las marcas (plano, borrado, parte ajustada) tienen un tamaño mínimo en píxeles; de lejos, contorno grueso e icono, como pide la especificación. Incluye la línea «en cola» de caminos y zanjas, de ancho fijo de 0,5 m (`QueuedPlanMarks.cs`), que de lejos no llega a un píxel (previa r937-117).
- [ ] CA-H149-2: capturas de cerca y de lejos revisadas por el usuario.

## Pendiente para pasar a Lista
Contar los archivos (afecta al menos a `PlanMaterials.cs`, `QueuedPlanMarks.cs`, la silueta de la 041b y `RoadEditMarksDrawing.cs` de la 141) y revisar la sección de la especificación. Espera a que la 141 esté integrada.
