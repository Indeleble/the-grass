# Revisión previa: r799-herramientas-108

> Sesión r801 · 2026-12-25 · `main...sesion/r799-herramientas-108` (`02a1142d`..`53bbe1a1`) · solo lectura, sin `dotnet`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-premisas` (`src/Presentation/Tools`, `src/Game/Tools`): sin hallazgos.
- `comprobar-deuda -Rama`: la rama no toca archivos con deuda abierta.
- Batería: no se ha repetido; se toma la de la ficha (build, formato, rápidas y lentas de Presentation en verde tras `b8638e95`; el commit posterior es de documentación).

## Comprobado
- Test (`02a1142d`, firma que devuelve `[]`) antes que la implementación; refactor en commit aparte.
- Orden, números y claves de texto de los 10 botones: iguales que en `main` (`ToolKind`: Roads, Terrain; las listas del selector coinciden con la tabla quitada).
- `TryStepBack()`: el único llamante pasaba `true`; Esc y clic derecho no cambian y cumplen la regla 2b (el clic derecho deshace puntos y no sale de la herramienta).
- `SubTool` sin clave: excepción que lo nombra al crear los botones (`ToolPanel.cs:192-195`). `SubTool` en ninguna lista o en dos: lo detecta `EverySubTool_IsPublishedByExactlyOneTool`.
- 4 archivos de producción (≤ 5); la desviación respecto a los 3 previstos está anotada en la ficha.

## Hallazgos
Ninguno.

## Queda apuntado (no es hallazgo)
- CA-H108-4: captura que mirará el usuario; la historia sigue `Implementada`.
