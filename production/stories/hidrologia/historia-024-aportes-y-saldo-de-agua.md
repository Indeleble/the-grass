# Historia 024: Aportes y saldo de agua retirada

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-024-aportes-y-saldo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 12 y casos límite
**Pruebas**: `pruebas.md` (en borrador), CA-15d, CA-15e, CA-15f, CA-15h (parte del saldo), CA-15i, CA-15k
**Requisitos**: TR-agua-020
**ADR**: ADR-0020 — Canales y obras hidráulicas (aprobado), D7
**Resumen del ADR**: el saldo por sistema sube con lo servido cuando vuelve el resumen; un traslado cierra el suyo en el acto; las peticiones sin respuesta son estado.
**Versión del ADR**: 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: saldo por sistema, sin traspaso.
- Prohibido: crear agua.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-15d, CA-15f y CA-15i: un aporte nunca pasa del saldo del propio sistema.
- [ ] CA-15e, solo la lógica pura: dados W, W_max y un aporte al suelo, el cálculo devuelve cuánto entra en el suelo (hasta llenar el hueco) y cuánto pasa a la lámina, y la suma es el aporte. No se aplica dentro de un paso: hasta la 032a no hay entrada hacia el suelo, y es ella la que lo comprueba dentro del paso. `[PREGUNTA: aplicada la recomendada: acotar CA-15e a lógica pura aquí en vez de moverlo entero a la 032a]`
- [ ] CA-15h (parte del saldo): en el mismo paso, un aporte no puede usar el saldo de una extracción aún sin respuesta (salvo el traslado, que cierra en el acto), y el resultado es igual con cualquier orden de llegada.
- [ ] CA-15k: el saldo sube lo servido, no lo pedido; el traslado queda en 0; guardar y cargar con peticiones sin respuesta da el mismo hash.
- [ ] El saldo y las peticiones sin respuesta entran en el hash y en el guardado.

## Notas de implementación
- El ID de sistema es un texto estable en inglés.

## Fuera de alcance
- Los comandos de riego y de los colonos.

## Archivos
- src/Simulation/Water/WaterLedger.cs
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- tests/Simulation.Tests/Water/WaterLedgerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md; historia-015-procesos-del-paso-y-hash.md; historia-016-guardado-del-agua.md; historia-018-infiltracion-en-dos-clases.md
- Desbloquea: 032a, 034b, 036, 039c

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
