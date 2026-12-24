# Impacto 2026-12-24: el faldón del mapa se rehace

**Decisión del usuario (2026-12-24):** a «¿Se rehace el faldón del mapa? … implica tocar ADR-0017, D6», respondió «Si».

## ADR-0017, D6, «Fuera del mapa» (aplicado en modo admin)
- **Antes:** «una malla sencilla y fija que prolonga el borde […]. Se genera una vez al cargar.»
- **Ahora:** «una malla sencilla que prolonga el borde […]. Se genera al cargar y se rehace cuando cambian la altura o el sustrato de celdas del borde del mapa (historia 041 de render del terreno).»
- Lo demás del faldón no cambia (sin simulación, plantas ni agua simulada). Ningún otro documento de `docs/` lo repite.

## Afectados
- **Render 041:** pasa de Bloqueada a Lista (tras herramientas 088c); actualizada su fila en la épica. Paga TD-534.
- **Render 020a (CA-H020a-5 y «Obligatorio») y 020:** dicen que el faldón se construye una vez. No se reescriben; la 041 lo anota como superado.
- **Sin actualizar (fuera del encargo):** las fichas 088c (reclamada por r734) y 089b de herramientas de trazado aún llaman «Bloqueada» a la 041; revisar también la fila TD-534 de `production/informes/deuda-tecnica.md`.
- `data/`, simulación, hash y soak: sin cambios.
