# Historia 004: Datos de tiempo del mundo en `data/` y su validación

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-004-datos-de-tiempo-del-mundo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Parámetros» y regla 13
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-33, CA-34, CA-35c (parámetros del mundo)
**Requisitos**: TR-tiempo-001, TR-tiempo-002
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D1; ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `paso_mundo_s` = 60 y `pasos_por_s_max` son parámetros técnicos validados en `data/partida/tiempo`; el paso se guarda con la partida y los mods no lo parchean.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: Simulation (tipos), Content (carga)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: datos validados al arrancar con esquema; unidad en el nombre del campo, `_mundo` al final; un solo dueño.
- Prohibido: valores de diseño en el código; mods parcheando `paso_mundo_s`.
- Límite: dentro del presupuesto de carga (2 s el juego base, a confirmar).

## Criterios de aceptación
- [ ] CA-33: `dias_por_estacion` = 9 y 91 se rechazan nombrándolo; 10 y 90 se aceptan.
- [ ] CA-34: `hora_inicio_h` 05:59 y 10:01 se rechazan; 06:00 y 10:00 se aceptan; un valor no múltiplo del paso se rechaza.
- [ ] CA-B004-1: `paso_mundo_s` que no divide 86.400 y 1.800 se rechaza nombrándolo; `pasos_por_s_max` ≤ 0 también.
- [ ] Parseo: horas como `"hh:mm"` de `00:00` a `24:00`; se rechazan `"6:00"`, `"24:01"`, `"06:60"`, `"06:00:00"` y `""`; un error de datos entra en la lista de errores de la validación (mismo mecanismo que registro-de-contenido), sin recortar valores.

## Notas de implementación
- Aquí solo los parámetros de la simulación: `paso_mundo_s`, `pasos_por_s_max`, `dias_por_estacion`, `hora_inicio_h`. Velocidades, franjas y opciones son datos de presentación (historia 015). `subpasos_por_dia_natural` y `R_h` los cargan las épicas de agua.
- Todo valor nuevo va a `data/partida/tiempo` con su esquema.
- Validación que le toca a esta historia (revisión de la historia 002, 2026-12-04; TD-024): `Calendar` no valida `startSecondOfDay`. Un valor negativo da una fecha imposible y uno que no sea múltiplo del paso hace que un paso cruce la medianoche. Hay que rechazarlo antes de que llegue al calendario (CA-34).

## Fuera de alcance
- Historia 015: validación de franjas y velocidades.

## Archivos
- data/partida/tiempo/tiempo.jsonc
- data/esquemas/partida-tiempo.schema.json
- src/Simulation/Time/WorldTimeParameters.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

*La ruta del esquema es la que fije registro-de-contenido; si exige más archivos de carga, parar y consultar.*

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md; production/stories/registro-de-contenido/historia-023-parametros-sueltos-y-fallos-del-cargador.md
- Va antes: production/stories/registro-de-contenido/historia-019-comprobaciones-de-esquemas.md (primeros esquemas en `data/`, triaje 2026-12-04)
- Condición previa (permiso del usuario, no concedido): carpeta nueva `data/partida/tiempo/`.
- Desbloquea: historia 012 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
