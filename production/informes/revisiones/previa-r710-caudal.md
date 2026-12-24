---
tipo: revision-previa
fecha: 2026-12-23
rama: sesion/r710-caudal
revisor: r716-previa-caudal
---

# Previa de `sesion/r710-caudal` (caudales a una quinta parte)

Veredicto: APROBADA
Hallazgos abiertos: 0

Repaso (r716): el informe de medida de la rama (`333fe14f`) ya marca el arreglo de `HydrologyParametersTests` como aplicado en `0371a823` y dice que solo se repitió esa clase, no la batería rápida entera: hallazgo 1 cerrado. La principal pasa la batería completa al integrar. Sin cambios en `data/` ni `src/` desde la primera revisión.

Diff `main...sesion/r710-caudal`: 7 commits, 3 archivos (`hydrology.jsonc`, `HydrologyParametersTests.cs`, informe de medida). Solo lectura; no he ejecutado pruebas, me apoyo en las del informe.

## Comprobado
- **Datos:** 0,3 / 0,03 / 0,1 / 0,15 pasan a 0,06 / 0,006 / 0,02 / 0,03: exactamente una quinta parte. Caben en el esquema (0–2). No cambian `dry_year_factor`, `wet_year_factor` ni `flood_peak_inflow_factor`: los picos y las crecidas escalan solos, como pide una quinta parte global.
- **Especificación:** `agua/hidrologia/especificacion.md:387` ya tiene los valores nuevos. `pruebas.md` CA-30 usa 0,006, y `revisiones.md:307` registra la propagación. Ya no queda ningún «0,3 / 0,03 / 0,1 / 0,15 m³/s» en `docs/10-sistemas/agua/hidrologia/`. Coherente.
- **Otros datos:** ningún otro archivo de `data/` lee estos caudales. `WaterProcessesTests` y `RiverInflowTests` pasan (Water 38/38 según el informe), así que no dependen del valor antiguo.
- **Prueba:** `HydrologyParametersTests.cs:42-45` espera `3/50`, `3/500`, `1/50` y `3/100`, que coinciden con los datos. Está en el commit `0371a823`, posterior a los de datos, y el test sale después del cambio. Aquí el cambio es un dato y el test fija ese dato, así que no hay un test previo que deba fallar.
- **Medidor desechable:** `tests/Simulation.Tests/ZzProbe/` ya no está en el árbol de la rama (`git ls-tree` vacío). Se añadió en `1d46a7f4` y se borró en `84d8ec39`.
- **Cuentas del informe de medida:**
  - Caudal base 0,06 × 487/80 = 0,365 m³/s ✓.
  - Asentado: cauce 3.736 × 4 m² × 0,35 m + charca 599 × 4 × 0,58 = 6.620 m³, frente a 6.598 ✓ (redondeo de calados).
  - Régimen: cauce 3.735 × 4 × 0,51 = 7.620 m³ y charca 583 × 4 × 0,97 = 2.262 m³. Quedan 22.162 − 9.882 ≈ 12.280 m³ («unos 12.000») ✓.
  - Película: 12.280 / (116.190 × 4 m²) = 2,6 cm ✓.
  - Pico de 27.469 m³ y calado de 5 cm en 50 celdas: coherentes.
  - Hash: el informe dice que cambia desde el día 1 12:00, con el día 1 12:00 antiguo `b8dd4e08…` → `85950f9b…`; es lo esperado al cambiar un dato que entra en el estado.

## Hallazgos
1. **Medio. El informe contradice la rama.** `production/informes/diagnosticos/caudal-r710-2026-12-23.md:15` dice que el arreglo de `HydrologyParametersTests` «No aplicado» porque `Content/*` estaba reclamado por otra sesión. Pero el diff ya lo trae aplicado (`0371a823`), y el informe da «1 fallo» en rápidas sin decir que se arregló. Un lector de la principal pensaría que la rama integra con una prueba en rojo. Arreglo: reescribir la línea («corregido en `0371a823`; rápidas verdes tras el arreglo» si se pasaron) y dejar escrito si la batería rápida se repitió después. Tampoco consta si el reclamo de `Content/*` se resolvió con `r707-terreno-088a-088b0`; la principal debe comprobar que no pisa su rama al integrar.

## Notas, no hallazgos
- **Hash y línea base:** `baseline-s1-d30.json` ya estaba desfasada y renovarla necesita el OK del usuario. Está anotado; no bloquea esta rama. El punto `b8dd4e089ab7259d` citado en `sesiones.md` queda obsoleto (ahora `85950f9b58720786`): la principal debe actualizar la regla al integrar.
- **Película invisible de ~2,6 cm** en ~116.000 celdas: es un hallazgo de diseño ya remitido a la principal, no un defecto del cambio. Debe entrar en `hallazgos-abiertos.md` al integrar.
- `estado: borrador` en el informe de medida: correcto.
