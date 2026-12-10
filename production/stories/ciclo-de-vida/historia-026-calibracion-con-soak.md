# Historia 026: Calibración con soak

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Lista (el soak espera a SimCli, bucle-y-hash 012; sin él las cohortes corren en xUnit con la desviación anotada. **No se cierra sin la épica de necesidades**, 2026-12-08)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/ciclo-de-vida-026-calibracion-con-soak
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), F8, «Calibración de partida» y «Calibración con sexo y orientación», casos 10, 18, 20 y 21
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-48, CA-51, CA-52, CA-55, CA-56, CA-57, CA-58, CA-100
**Requisitos**: TR-ciclo-001, TR-ciclo-003, TR-ciclo-005
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado)
**Resumen del ADR**: las cohortes y siglos se corren headless con SimCli y semilla fija, con hash por sistema, doble ejecución y coste por paso diario.
**Versión del ADR**: 2026-12-01
**Ensamblado**: tools, Simulation
**APIs de Godot**: Ninguna (solo Simulation y SimCli)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: semillas fijas; mismos `data/`; el resultado de cada criterio anotado con la cifra medida; los umbrales provisionales se rehacen con el soak (CA-55: la semilla 7 y «al menos 30 hijos» con sexo y orientación) y se reescribe la «Calibración con sexo y orientación» como propuesta de cambio de la especificación (la edita la principal en admin).
- Prohibido: cambiar `data/` para que pase sin decisión del usuario; editar la especificación aprobada.
- Límite: coste por paso diario O(colonos); memoria de fichas lineal en 500 años.

## Criterios de aceptación
- [ ] CA-51 y CA-52: GIVEN una cohorte de 10.000 colonos con Salud fija 50, semilla 1, WHEN se mide THEN a los 14 y a los 30 años vive el 100 %, a los 45 entre el 90 y el 94 %, a los 65 entre el 46 y el 52 %, a los 85 menos del 2 % y la edad media al morir es de 62 a 64,5 años; con el declive de Salud, entre 0,3 y 1,5 años menos, y con carencias permanentes (×3), de 51 a 55.
- [ ] CA-100: GIVEN el arranque de CA-55 (12 fundadores, semilla 7, todo de sobra), 100 años THEN toda muerte de menos de 30 años tiene una causa de privación o de mod, y toda muerte `natural_causes` tiene 30 años o más.
- [ ] Distancia vivir bien / con carencia: GIVEN una colonia abastecida y otra con carencia permanente WHEN se miden THEN el informe da la edad media al morir de cada una y su diferencia (a mano: unos 63 y 53 años), para que el usuario decida sobre `deprivation_risk_factor` (hoy 3).
- [ ] CA-55, CA-56, CA-57 y CA-48: GIVEN 12 fundadores con comida, agua, calor y plazas, semilla 7 (o la que el soak fije), 100 años THEN la población nunca llega a 0, nacen hijos (umbral del soak), más de dos generaciones vivas; sin comida mueren todos por privación (±1 día la extinción); sin plazas nacen pocos y suben al añadirlas; con solo niños no hay extinción y los hermanos no se emparejan.
- [ ] CA-58: GIVEN 500 años con semilla fija WHEN termina THEN el coste por paso diario es O(colonos), el hash de dos ejecuciones coincide, la memoria de fichas crece linealmente y no hay errores.
- [ ] Informe en `production/informes/` con las cifras y las propuestas de ajuste (a la principal).

## Notas de implementación
- **Actualización 2026-12-08** (muerte solo por causas explícitas): sin la épica de necesidades nadie puede morir antes de los 30, así que **una corrida sin necesidades no sirve para valorar el balance**. CA-55 conserva el suelo de 30 hijos. Las cifras de partida están calculadas a mano (`production/informes/cambios-de-diseno/revision-systems-designer-2026-12-08-muerte.md`).
- El sexo y la orientación cambian la varianza de la natalidad (parejas de mujer y hombre): se anotan los valores medios y la dispersión con varias semillas.
- Al cerrar sin SimCli, los criterios con cohorte corren como test xUnit largo marcado como lento y se anota la desviación; los de 500 años quedan pendientes.

## Fuera de alcance
- Salud, ánimo, cultivos y recolección reales (necesidades, pregunta 16): la calibración conjunta es posterior.

## Archivos
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleCohortTests.cs
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleColonyTests.cs
- production/informes/soak/ciclo-de-vida-calibracion.md

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: tests de cohorte y /soak-test con semilla fija sin regresiones (cuando exista SimCli); informe con cifras.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 025, 027, 028; la épica de necesidades (sin crear: privación, CA-56, CA-99, CA-100); todas las historias de datos, muerte, parejas y nacimientos (001 a 017); SimCli (`production/stories/bucle-y-hash/historia-012-simcli.md`) para el soak
- Cumplida (2026-12-10): necesidades 012 (muerte por privación) está hecha. Esta historia sigue abierta; en el juego la privación todavía no mata hasta cablear el proceso de necesidades (TD-285).
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
