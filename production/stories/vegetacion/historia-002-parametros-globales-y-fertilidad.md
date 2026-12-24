# Historia 002: Parámetros globales, hierba y fertilidad por sustrato

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/vegetacion-002-parametros-globales-y-fertilidad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Parámetros», «Globales»; regla 15; F3 (F de cada sustrato)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), N/A (datos)
**Requisitos**: —
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — registro de contenido (estado: aprobado)
**Resumen del ADR**: 0007: un esquema por tabla, validación al arrancar y estructuras tipadas.
**Versión del ADR**: 0007 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] `data/ecology/vegetation/vegetation.jsonc` trae, con los valores aprobados: `s_plantula` 0,02, `s_joven` 0,3, `s_madurez` 0,9, `v_estres` 0,15, `v_pleno` 0,8, `v_germinacion` 0,2, `recuperacion_vigor_dia` 0,02, `dano_estres_dia` 0,01, `variacion_edad_max_frac` 0,2 y `f_suelo_min_herb` 0,05.
- [ ] La misma tabla trae la hierba: humedad 15–100 con margen 5, memoria 10 días, fertilidad 0–20, tolerancia a la sombra 0,5, `kc` 0,6, crecimiento 0,05 y agostamiento 0,03 por día natural, y `biomasa_herb_kg_m2` 0,3.
- [ ] Trae la fertilidad fija de cada sustrato mientras no haya sistema de suelo: grava 2,5, arena 7,5, limo 20 y arcilla 25. Un sustrato de tierra sin fertilidad es un error que lo nombra; uno de roca no la lleva.
- [ ] Cada valor fuera del rango seguro de la especificación se rechaza nombrando la clave.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: fertilidad fija por sustrato en datos de vegetación hasta que exista el suelo]` (épica, pregunta 3). El sistema de suelo la sustituirá por la salud del suelo.

## Fuera de alcance
- Parámetros de tala, heladas, calor, descomposición y rebrote (después del MVP).
- `mejora_veg`, `sombra_veg` y `sombra_orilla` (035).

## Archivos
- data/ecology/vegetation/vegetation.jsonc (nuevo)
- data/ecology/vegetation/vegetation.schema.json (nuevo)
- src/Simulation/Vegetation/VegetationParameters.cs (nuevo)
- src/Content/VegetationBinding.cs (nuevo)
- src/Content/BaseGameContent.cs
- Test: tests/Simulation.Tests/Content/VegetationParametersTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 003, 004, 005, 007.
- Conflictos: `BaseGameContent.cs` está reclamado por r748: no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
