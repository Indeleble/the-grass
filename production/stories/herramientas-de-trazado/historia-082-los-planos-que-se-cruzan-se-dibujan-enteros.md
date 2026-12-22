# Historia 082: Los planos que se cierran o se cruzan se dibujan enteros

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (bug; recontar archivos al empezar)
> **Capa**: Presentación
> **Tipo**: Lógica (dibujo)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: prueba de juego del usuario (2026-12-22, `cami_01.png`): un plano que se cierra sobre sí mismo se dibuja a trozos (solo triángulos sueltos y el contorno). El juego avisa: «The plan could not be cut into pieces: a piece of 133-296 vertices is not a simple polygon and was only partly cut into triangles» (`PlanDrawing.cs:189`), repetido en cada corte.

## Criterios de aceptación
- [ ] CA-H082-1: test con el plano de cami_01 (un lazo que toca su propio trazo): todas las piezas salen como polígonos simples y se triangulan enteras.
- [ ] CA-H082-2: ningún aviso «not a simple polygon» con 200 planos aleatorios con semilla fija que se cierran o se cruzan.
- [ ] CA-H082-3: la cobertura dibujada es la misma que antes en los planos que ya salían bien.

## Archivos
Por contar (probablemente `PlanPieceMesh.cs` o `RoadPlanPieces.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
