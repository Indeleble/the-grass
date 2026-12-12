# Historia 020: La terraformación en la raíz — etapas, comandos, estado y datos de generación

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista (espera a sus dependencias)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-020
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobado), reglas 4, 7 y 16
**Requisitos**: TR-terra-002, TR-terra-009, TR-terra-010
**ADR**: ADR-0029 (aprobado), D1, D3, D4 («entran con su épica») y D7; ADR-0002, ADR-0003, ADR-0012 (aprobados)
**Resumen del ADR**: la raíz registra comandos, códecs, procesos y estados de cada sistema; falla al montar si falta un códec o un estado del hash no se puede guardar.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-12, corregido en la revisión r36)**: `src/Simulation/World/Terraforming/` no existe; `src/Simulation/Session/` sí (009), sin `GameSession` hasta 010a. Las historias de terraformación declaran su `Register`, su etapa o su proceso y dejan el registro a la raíz (épica terraformación, «Raíz de composición»).

## Criterios de aceptación
- [ ] CA-MON020-1: `GameSession.Build` registra con su manejador y su códec todos los comandos de terraformación (confirmar encargo, tramo terminado, acopios, cancelar, muros y su demolición, lotes de terraza y extracción de celda, según las historias 007 a 020); quitar un códec hace fallar `Build` nombrando el comando.
- [ ] CA-MON020-2: la etapa de la fase 1 (modo de validación, 008) y el proceso de Bajo agua de la fase 2 (017, después del agua) están en la lista dorada con su fase y sus aristas. Un tramo terminado en el paso k cambia la altura en la fase 1 del paso k + 1 en un mundo montado por la raíz.
- [ ] CA-MON020-3: las secciones de la 022 entran en el hash y en el guardado; guardar, cargar y continuar da el mismo hash; el balance de tierra de terraformación (acopios incluidos) no tiene violaciones en un mundo montado por la raíz. `[PREGUNTA: aplicada la recomendada (revisión r36): decía «los acopios entran en la auditoría de conservación», pero esa auditoría (016, `resources.audit`) solo cuenta `ResourceSites` y ninguna historia de terraformación pone los acopios como sitios de recursos; se comprueba el balance propio de terraformación. Si el usuario quiere la tierra dentro de la cuenta de recursos, es un cambio de diseño (terraformación 010 y recursos), no de esta historia]`.
- [ ] CA-MON020-4: la raíz pasa a terraformación los afloramientos y el mapa estático del agua de la 013a; en un mundo creado y en uno cargado son los mismos, sin guardarlos.
- [ ] CA-MON020-5: la tabla de `data/world/terraforming/` sale de `BaseGameContent.Load`; no se carga por otro camino.
- [ ] CA-MON020-6: `IRoadFootprintReader` (014a) tiene un neutro `Absent…` anotado en `AbsentSystems` hasta que la 019 monte caminos.

## Notas de implementación
- Revisión r36: cambia el hash de SimCli a propósito; el soak se resuelve como dice 017 (lista de ausentes esperada + renovar la línea base con OK).
- Revisión r36 (CA-2): la etapa de la fase 1 tiene que quedar antes de `terrain.changes` (ancla `Last`), para que el cambio de altura entre en las versiones por trozo del mismo paso; la lista dorada lo fija.
- La raíz solo conecta: si falta un códec, un `Register` o una declaración de proceso en terraformación, se para y se consulta, no se escribe aquí.
- `[PREGUNTA: aplicada la recomendada — una sola historia, que espera a la 022 (estado)]`. La alternativa es partirla en 020a (etapas, comandos y datos; basta el primer hito, 001 a 009 y 014a) y 020b (estado, tras la 022), para que la 019 y caminos no esperen a toda la épica de terraformación.

## Fuera de alcance
- Montar caminos (019). Herramienta de terreno, vista previa y render. Plantas y montones en la huella (024, bloqueada).

## Archivos
- src/Simulation/Session/SessionTerraforming.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/GameSession.cs
- src/Content/BaseGameContent.cs (solo si la 001 no registra ya la tabla)
- tests/Simulation.Tests/Session/SessionTerraformingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 010a, 018; terraformación 001, 007, 008, 010, 012, 012b, 013a, 014a, 015, 017, 019, 020 y 022.
- Desbloquea: 019 (caminos en la raíz), terraformación 023 (determinismo y soak).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
