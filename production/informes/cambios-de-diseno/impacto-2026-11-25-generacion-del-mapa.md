# Impacto del cambio: mundo/generacion-del-mapa, cierre de pendientes

Origen: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` · 2026-11-25 · Commit `70c6ef1`, integrado en `fa5df2a`
Secciones cambiadas: Valores (rangos de `ancho_meandro_m`, `profundidad_rambla_m`, `ancho_ribera_m`, `densidad_ribera_por_ha`), CA-05c y CA-05d, CA-11c, «Preguntas abiertas» (P4–P11 cerradas).

## Cambio resumido
- Cuatro `[PREGUNTA: rango]` pasan a rangos: `ancho_meandro_m` 3–12, `profundidad_rambla_m` 0,5–3, `ancho_ribera_m` 2–12, `densidad_ribera_por_ha` 2–25.
- P4–P11 cerradas con el usuario. Dos cambian otros documentos: P6 (garantía de lectura del hilo a distancia, pasa a hidrología y render) y la nota sobre el sobrecoste de la roca (se mide desde la base del afloramiento).

## Sin efecto
- Los cuatro rangos nuevos: ningún otro documento usa `ancho_meandro_m`, `profundidad_rambla_m`, `ancho_ribera_m` ni `densidad_ribera_por_ha`. Búsqueda por nombre en `docs/10-sistemas`.
- `interfaz/camara-y-controles` (aprobada): sin relación con estos cambios.
- `logistica/caminos`: no usa estos parámetros ni la garantía del hilo.

## Revisar (borradores)
- `agua/hidrologia/especificacion.md`: la garantía de lectura del hilo a distancia (P6) pasa a hidrología y render, pero la especificación no la recoge. `pruebas.md` ya usa `distancia_lectura_hilo_m` (criterio D). **Acción aplicada:** `[PREGUNTA]` 5 en Preguntas abiertas («Garantía de lectura del hilo de agua a distancia»). La clase de lámina pasa a la 6.
- `mundo/terraformacion/especificacion.md`: el sobrecoste de la roca se mide desde la base del afloramiento (decisión de generación), pero terraformación no dice desde dónde (T-D1). **Acción aplicada:** `[PREGUNTA]` 1 en Preguntas abiertas («Referencia de profundidad del coste de la roca»), en lugar de «Ninguna».

## Probablemente obsoleto
- Ninguno.

## Documentos aprobados: cambios propuestos
- Ninguno. El único aprobado afectado es `interfaz/camara-y-controles`, y no le afecta.

## Fuera de alcance
- ADR de la curva exterior: pendiente de la fase de arquitectura; no hay `docs/20-arquitectura/`.
- `data/`: no existe. Los rangos se quedan en la especificación.
- Historias: no hay `production/stories/`.
- `produccion/recursos-y-materiales`: la pregunta de la madera de arranque frente a la economía ya estaba abierta en generación; no cambia con esta integración.

## Consecuencias para los índices
- `terraformacion` pasa de 0 a 1 pregunta abierta, e `hidrologia` de 5 a 6. Ejecutar `/indexar-docs` cuando se quiera actualizar el índice.

Verdict: COMPLETE
