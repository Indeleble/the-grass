# Revisión previa: sesion/r1103-talud-cruce (suavizado 013)

> **Fecha**: 2026-12-29 · **Revisión de la principal** (dibujo, unas 30 líneas de producción) · **Diff**: `ff25179dc`..`d222e06ab`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- `DugHistory.IsCutDown` sustituye a `HoldsBelow`: la forma vale bajo su fondo si lo último que cortó la casilla fue una zanja y no se ha rellenado desde entonces ni desde su encargo. Los caminos no cuentan. Sigue exigiendo que su obra haya llegado (`HasComeUpTo`).
- Tests antes (`ff25179dc`), con los casos en `DugFieldCrossingTests`. La sesión da la batería rápida en verde; la completa la pasa la principal al integrar.
- Captura 02 mirada: las dos zanjas se ven enteras, con muescas pequeñas en las esquinas del cruce, pendientes de que las juzgue el usuario.
- Pendiente del usuario (no es hallazgo): capturas. El aviso «Tramo sin excavar» sigue saliendo (simulación; `[PREGUNTA]` en la ficha 013).
