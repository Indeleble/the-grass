# Impacto del cambio de diseño: latencia en velocidades lentas (CA-56)

Origen: `docs/10-sistemas/partida/tiempo/` · Fecha: 2026-12-05 · Aplicado en modo admin con aprobación del usuario (decisión 15).

## Resumen del cambio
La regla 11 ya recogía la excepción de tramos largos (ADR-0002 D9), pero un apartado suyo y CA-56 seguían exigiendo validar la latencia a 0,1x y 0,25x.

| Documento | Antes | Ahora |
|---|---|---|
| `especificacion.md`, regla 11 | el paso de 60 s se rechaza a 0,25x y 0,1x, con una `[PREGUNTA]` | a esas velocidades no se valida |
| `pruebas.md`, CA-56 | 60 s y 30 s se rechazan, 12 s se acepta | 60 s se acepta y 120 s se rechaza a 1x |

## Afectado
- `bucle-y-hash` 015: su nota sobre CA-56 queda resuelta.

## Alcance
No se han buscado otras citas de la regla antigua fuera de estos dos documentos y la historia 015.

Verdict: COMPLETE
