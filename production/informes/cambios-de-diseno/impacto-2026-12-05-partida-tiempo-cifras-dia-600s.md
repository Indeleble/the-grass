# Impacto del cambio de diseño: cifras de tiempo al día de 600 s

Origen: `docs/10-sistemas/partida/tiempo/` · Fecha: 2026-12-05 · Aplicado en modo admin con aprobación del usuario.

## Resumen del cambio
Dos cifras seguían calculadas con el día de 240 s, anterior al cambio admin del 2026-11-30.

| Documento | Antes | Ahora |
|---|---|---|
| `pruebas.md`, CA-11 | 2 s por hora a 5x, 0,2 s a 50x, noche de 16 s a 5x | 5 s, 0,5 s y 40 s |
| `especificacion.md`, caso límite 19 | noche de 8,7 s a 1x y 16 s a 5x | 21,7 s y 40 s |

## Sin efecto
- `bucle-y-hash` 014: sus tests ya exigían las cifras de 600 s (confirmadas por el usuario).

## Alcance
Solo se han revisado estas dos cifras, las que señaló la revisión de `bucle-y-hash` 014. No se ha hecho una búsqueda de otras cifras del día de 240 s en otros documentos.

Verdict: COMPLETE
