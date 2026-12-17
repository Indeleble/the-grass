# Historia 018a: Trazar y dibujar el plano de un camino en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (2026-12-17) en 018a-1 y 018a-2
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

**Versión del ADR**: ADR-0011 2026-12-01; ADR-0017 2026-12-07; ADR-0027 2026-12-08

## Por qué se partió
La ficha contaba 5 archivos confiando en no tocar `ValleyView.cs`. Contra `main` (2026-12-17) hay que tocarlo (el nodo 3D, la cámara para `TerrainPicker` y la réplica los tiene el valle) y además falta el archivo que inyecta el `PreviewResult` de prueba para las capturas: salen 7.

## En qué se partió
- [018a-1](historia-018a-1-trazar-el-plano-en-el-valle.md): colocar puntos y ver la franja (CA-H018a-1 y 2). 4 archivos.
- [018a-2](historia-018a-2-validez-del-plano-a-la-vista.md): clase y motivo de cada parte, «calculando» y error, con un `PreviewResult` inyectado (CA-H018a-3 a 5). 5 archivos.

No se implementa nada desde esta ficha.
