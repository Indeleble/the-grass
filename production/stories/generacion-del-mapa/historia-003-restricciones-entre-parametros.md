# Historia 003: Restricciones entre parámetros del terreno

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-003-restricciones-entre-parametros
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), F4
**Pruebas**: `pruebas.md` de generación, CA-20 (parte geométrica)
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D14 (aprobado); ADR-0007 (aprobado)
**Resumen del ADR**: lo que los datos no permiten se rechaza al arrancar, nunca al generar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validación al arrancar con error que nombra restricción y parámetros.
- Prohibido: reintentos o errores al generar.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] CA-20 para V1–V10, V12–V14, V17–V20 y V25–V27: con igualdad se acepta (salvo V6 y V20) y por el mínimo representable se rechaza con la restricción y los valores.
- [ ] Los valores propuestos cumplen todas.

## Notas de implementación
- V1 a V20 usan los derivados `ancho_escarpe`, `escarpe_lecho`, `w_inicio` y `w_inicio_max` de F4.
- [PREGUNTA: aplicada la recomendada] V6, V7, V12, V19 y V26 usan parámetros de terraformación y caminos que aún no están en `data/`: se añaden aquí solo esos, en el archivo de su dueño, con el valor de su especificación.
- **Decidido (2026-12-10, usuario):** el ángulo de talud máximo (`angulo_talud_max_grados`) es un campo de cada sustrato en `data/world/substrates/substrates.jsonc`, no una tabla en `data/world/terraforming/`: grava 35, arena 30, limo 25, arcilla 40, roca 90 (tabla de parámetros de terraformación). Rango de esa tabla: en tierra, más que `pendiente_natural_max_grados` (V6) y hasta 89; 90 solo en roca. El nombre en inglés, según ADR-0026.
- V11 está retirada; V22 es de clima.

## Notas heredadas de las historias 001 y 002
Son avisos para `/dev-story`; no añaden criterios de aceptación.
- Algunos tests de «valor en el límite» de la 002 (`Load_ParameterAtItsLimits_IsAccepted`) cambian un solo parámetro y fallarán al conectar las restricciones: p. ej. `channel_width_m` = 1 incumple V14.
- Falta comprobar mínimo ≤ máximo de la longitud de onda y de omega (`tec_*`). F4 y los criterios de esta historia no lo piden.
- Falta comprobar que la pendiente objetivo del escarpe (`tec_target_scarp_slope_deg`) quede entre `min_scarp_slope_deg` y `max_natural_slope_deg`. F4 y los criterios de esta historia no lo piden.
- La 002 dejó para la 003 que `max_nopal_patch_plants_world` no sea menor que el mínimo de nopales. Esa relación es parte de V23, que «Fuera de alcance» asigna a la historia 004: confirmar en cuál va antes de implementar.
- La lista de «Archivos» pasa de 6 (son 8 sin contar los tests, y puede hacer falta además el binding de caminos): según `CLAUDE.md`, hay que consultarlo con el usuario antes de implementar.

## Fuera de alcance
- Historia 004: V15, V16, V21, V23, V24 y V28 (plantas).

## Archivos
- src/Content/MapGenerationRules.cs
- src/Content/MapGenerationBinding.cs
- data/world/substrates/substrates.jsonc
- data/world/substrates/substrates.schema.json
- src/Content/SubstrateBinding.cs
- src/Simulation/MapGeneration/Substrate.cs
- data/logistics/roads/limits.jsonc
- data/logistics/roads/limits.schema.json
- tests/Simulation.Tests/Content/MapGenerationRulesTests.cs
- tests/Simulation.Tests/Content/SubstrateDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 001 y 002
- Desbloquea: historia 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
- Nota: si los archivos de esquema de los dos datos nuevos hacen pasar de 6 archivos, parar y consultar.
