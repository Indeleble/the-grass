# Pasarela: los clics no ponen puntos (r987, 2026-12-27)

**Dictamen: esperado por el estado del plan (sin implementar), no es una regresión.** Contra la especificación aprobada sí falta la función, y que el botón se ofrezca sin avisar es un hueco de presentación.

## Reproducido en el juego (día 1, en pausa)
- Caminos → Pasarela, clic en (480,156) y en (1104,90), a los lados del cauce: ni punto, ni «Plano pendiente», ni aviso; «Deshacer» y «Descartar» siguen apagados. «Confirmar» se ve activo (no lo pulsé).
- Control: Caminos → Trazar, clic en (480,156) y (770,156): pone el trazo, «Se puede construir» y «Plano pendiente».
- Captura: ![dos clics con Pasarela](../evidencias/pasarela-clics/pasarela-dos-clics-sin-punto.png)

## Por qué
- `data/game/controls/controls.jsonc:55`: el perfil `roads_footbridge` solo tiene `global` y `camera`; sin el contexto `draw` (compárese la línea 52).
- `src/Presentation/Tools/RoadToolInput.cs:12`: `DrawingTarget.Roads` es solo `SubTool.Draw`; `Click` sale sin hacer nada ni avisar (`:45`, `:134-135`), y `Confirm` (Enter) también (`:78`).
- `src/Presentation/Tools/RoadMagnetCursor.cs:158`: el imán solo actúa en Trazar.
- `src/Presentation/Tools/ToolSelector.cs:39-40`: Pasarela sí está en la lista de subherramientas, por eso el botón aparece.

## Especificación y plan
- `interfaz/herramientas-de-trazado`, líneas 222 y 224: dos clics marcan los extremos, con imán. No está hecho.
- Historia 111 (`Bloqueada`, espera 110 y montaje 031a) recoge clic, Enter, imán y contexto `draw`. La 110 y la 031a esperan a caminos 029d-1 (la 031a, además, a 029d-2, 029c-3 y 010d-1).
- `production/informes/revisiones/guion-pruebas-manuales-2026-12-27.md:39` ya lo dice: «Los botones pueden verse, pero no hacen nada».

## Para la principal
- [PREGUNTA] Hasta la 111, ¿ocultar o desactivar con motivo las subherramientas sin efecto (Pasarela; Sendero y varias de terreno están en el mismo caso según el guion)? Recomendado: desactivar con motivo. No hay historia que lo recoja que yo haya visto.
- La 111 dice «MVP: sí» y la épica `pasarelas.md` está «Aplazada (después del primer hito visible)»: conviene aclarar el orden.
