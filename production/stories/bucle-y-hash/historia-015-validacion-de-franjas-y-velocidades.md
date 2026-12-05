# Historia 015: Datos de franjas y velocidades y su validación

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-015-validacion-de-franjas-y-velocidades
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 11 (latencia) y «Parámetros»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-30, CA-31, CA-32, CA-35, CA-35b, CA-35c, CA-56, CA-21e
**Requisitos**: TR-tiempo-010, TR-tiempo-015
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D9 (excepción de tramos largos); ADR-0007; ADR-0011
**Resumen del ADR**: `paso_real_max_s` se valida solo en velocidades ≥ 1x; los datos de presentación se cargan con el mismo cargador.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: `paso_real_max_s` solo a ≥ 1x; comparaciones exactas.
- Prohibido: recortar valores fuera de rango; valores de diseño en código.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-30 y CA-31: franjas con un solo defecto (suma, solape, duración mínima, sin peso 1, peso fuera de 0,02–1, límites no múltiplos) se rechazan nombrando franja o parámetro.
- [ ] CA-32 y CA-35b: `velocidades` (cinco, crecientes, 0,1–100, con el 1) y el máximo de F4 frente a `pasos_por_s_max`, exacto.
- [ ] CA-35, CA-35c y CA-21e: rangos y latencia acotada solo a ≥ 1x, con fronteras exactas.
- [ ] Parseo: horas `"hh:mm"` como en la historia 004; un decimal con más de 3 cifras se rechaza; todos los errores en una pasada.

## Notas de implementación
- De la 004 (2026-12-05): la validación del máximo de F4 contra `pasos_por_s_max` necesita las franjas y no se hizo allí; comprobar que esta historia la recoge.
- CA-56 y la frase «la validación comprueba la latencia en todas las velocidades» de la regla 11 quedan superadas por la excepción de tramos largos (ADR-0002 D9): a 0,1x y 0,25x no se valida. `[PREGUNTA: aplicada la recomendada: manda ADR-0002 D9; proponer la corrección de CA-56 por /propagate-design-change]`
- CA-32 se lee con cinco velocidades (nota de `pruebas.md`).

## Fuera de alcance
- Pantalla de datos no válidos (CA-35d, Presentación de interfaz).

## Archivos
- data/partida/tiempo/presentacion.jsonc
- data/esquemas/partida-tiempo-presentacion.schema.json
- src/Presentation/Time/TimeSettings.cs
- src/Presentation/Time/TimeSettingsValidator.cs
- tests/Presentation.Tests/Time/TimeSettingsValidatorTests.cs

*Rutas de datos y esquema: las que fije registro-de-contenido 012.*

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema y las validaciones cruzadas, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-014-duraciones-reales-y-franjas.md; production/stories/registro-de-contenido/historia-012-datos-de-presentacion.md
- Desbloquea: historia 016 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
