# Historia 025: Presupuesto de operaciones y observador de tiempo de los mods

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista — vertical slice (ADR-0021 D12)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-025-presupuesto-de-operaciones
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 21. La regla dice «tiempo excedido»; ADR-0021 D8 la cambia por el presupuesto de operaciones y la propagación a la especificación está pendiente en la sesión principal.
**Pruebas**: ADR-0021 «Criterios de validación» 2 y 3
**Requisitos**: TR-mods-005
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D8
**Resumen del ADR**: cada llamada a `ModApi` cuesta una operación (una enumeración, una por elemento); al pasar el límite se lanza una excepción y la llamada queda marcada como fallida aunque el mod la capture. El tiempo de reloj solo es diagnóstico.
**Versión del ADR**: ADR-0021 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: parámetros en `data/partida/mods`, validados; los `presupuesto_operaciones_*` entran en el hash de `data/`.
- Prohibido: medir tiempo en `Simulation`; que lo medido vuelva a la simulación; que un mod parchee estos parámetros.
- Límite: `presupuesto_operaciones_por_llamada` 10.000; `presupuesto_operaciones_inicio` 1.000.000 (iniciales, a calibrar).

## Criterios de aceptación
- [ ] CA-B025-1: GIVEN un mod que pasa el presupuesto, también si captura la excepción y termina bien, THEN no deja comandos ni avisos, hay `fallo_de_mod` y toda llamada posterior de esa llamada vuelve a lanzar.
- [ ] CA-B025-2: `Initialize` usa `presupuesto_operaciones_inicio`.
- [ ] CA-B025-3: GIVEN un `IModCallObserver` inyectado THEN recibe inicio y fin de cada llamada con su resultado, y el hash es el mismo con y sin él.
- [ ] Determinismo: tres ejecuciones con un mod junto al límite dan el mismo hash en cada paso.
- [ ] Rendimiento: un incremento y una comparación por llamada; se mide.

## Notas de implementación
- `aviso_tiempo_llamada_ms` y `mod_sin_respuesta_s` son de `Game` y quedan fuera del hash.

## Fuera de alcance
- Mostrar los tiempos en el gestor y vigilar «mod sin respuesta» (interfaz y `Game`). Que SimCli imprima los tiempos: se añade con el cargador.

## Archivos
- src/Simulation/Mods/ModCallBudget.cs
- src/Simulation/Mods/ModHost.cs
- src/Simulation/Mods/ModContext.cs
- data/partida/mods.jsonc
- data/partida/mods.schema.json
- tests/Simulation.Tests/Mods/ModBudgetTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-024-mods-de-prueba-y-fallo.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: production/stories/registro-de-contenido/historia-015-inspeccion-y-contexto-de-carga.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
