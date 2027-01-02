# Historia 015: Guardado mínimo a disco, de extremo a extremo con SimCli

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (022 y 023; recontada contra el código el 2027-01-02)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-015-guardado-minimo-a-disco-en-simcli
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), reglas 9, 20 y 24 (parte MVP)
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-09, CA-10; criterios de ADR-0012 (validación 1 y 3)
**Requisitos**: TR-guardado-006, TR-guardado-004 (medida)
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D2, D9 (congelado), notas 2026-12-03; formato del MVP sin compresión: decisión del usuario del 2026-12-03 (nota en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`)
**Resumen del ADR**: en el MVP el guardado es en modo congelado, con la parada aceptada (~0,5 s a 4 km); G-2 y la parada ≤ 50 ms, desde el vertical slice.
**Versión del ADR**: 2026-12-02
**Ensamblado**: tools (SimCli)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: modo congelado en el MVP.
- Prohibido: guardar en segundo plano antes del vertical slice como requisito.
- Límite: carga ≤ 5 s a 4 km (provisional); parada ~0,5 s aceptada.

## Criterios de aceptación
- [ ] CA-GUA015-1: GIVEN `--seed` y `--days` WHEN SimCli simula la mitad, guarda a archivo, carga y simula el resto THEN el hash final es el de la ejecución seguida.
- [ ] CA-GUA015-2: informa del tamaño, la parada de guardado y el tiempo de carga.
- CA-GUA015-R1 (M2 de la revisión r396: la partida sin río sigue sin río al cargar) pasa a las historias 021 y 023: con la cabecera y la carga, aquí salían más de 5 archivos.
- [ ] CA-GUA015-R2 (m6 de r396): una prueba de guardar, cargar y SEGUIR con todo a la vez (río, colonos, obras, caminos y un mod) sobre el valle generado y asentado, que compara el hash tras N pasos con la partida no guardada (S1 de hidrología solo salía al seguir con agua sobre una celda editada).
- [ ] Determinismo: continuidad exacta.
- [ ] Rendimiento: las cifras se registran; el presupuesto de parada no se exige hasta el vertical slice. «Guardando…» antes de la parada es de Presentación.

## Notas de implementación
- Regenerar el valle (paso 4 de D13) llega con la generación.
- SimCli escribe en la ruta que recibe; el escritor con temporal y renombrado es de la historia 009 (bloqueada). `[decisión del usuario, 2026-12-03: confirmada la recomendada: la 015 no espera a la 009]`
- La parada sin compresión no está medida: esta historia la registra.

## Fuera de alcance
- G-2, instantánea del terreno y lectura del agua en el hilo principal.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción (`tools/SimCli/`):
- tools/SimCli/SaveRoundTrip.cs (nuevo)
- tools/SimCli/Program.cs
- tools/SimCli/SimCliOptions.cs (la opción nueva)
- tools/SimCli/RunReport.cs (tamaño, parada y tiempo de carga)

Tests: tests/Simulation.Tests/Guardado/SaveToFileContinuityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test escrito antes y en verde; salida de SimCli en el informe; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 022 (la partida prepara su guardado) y 023 (la carga rehace el valle); hechas: production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; historia-008-bloques-verificados.md; production/stories/guardado-y-carga/historia-010-corrupcion-en-archivo.md; épica bucle-y-hash (SimCli)
- Desbloquea: guardado mínimo en el juego (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
