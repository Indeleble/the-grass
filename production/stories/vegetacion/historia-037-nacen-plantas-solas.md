# Historia 037: Nacen plantas solas donde hay agua

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera a la 024
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-037-nacen-plantas-solas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 16 a 18; F12
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-05 (roca), CA-25, CA-46, CA-48
**Requisitos**: TR-veg-004
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0005](../../../docs/40-decisiones/adr-0005-azar-determinista.md) — azar determinista por clave (estado: aprobado); [ADR-0015](../../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md) — índices espaciales (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0005: cada tirada sale de semilla, propósito y clave; no hay generador con estado; 0015: las consultas de cercanía usan el índice por trozos de 16 × 16.
**Versión del ADR**: 0002 = 2026-12-01, 0005 = 2026-11-30, 0015 = 2026-12-06
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-25: de cuatro semillas de taray (celda libre con v = 0,8; camino; agua visible; a 1 m de un tronco) solo germina la primera, y si su sorteo es menor que 0,024; nace con S = 0,02, σ = 1, edad 0 e id nuevo.
- [ ] Las que germinan cuentan para la distancia mínima de las siguientes del mismo día.
- [ ] CA-48: una especie sin adultas en el valle no aparece en 10 años.
- [ ] CA-05 y CA-46: nada nace en roca ni bajo un montón.
- [ ] Mismo hash con 1 y con N hilos, y tras guardar el día anterior a la dispersión y cargar.
- [ ] Rendimiento: se mide el día de dispersión con 10⁵ plantas (spike, P6).

## Notas de implementación
- Las nuevas junto a una presa tardan años y necesitan adultas a menos de 30–50 m (spike, H7). La hierba, en cambio, sale en días.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/Germination.cs (nuevo)
- src/Simulation/Vegetation/VegetationDayProcess.cs
- src/Simulation/Vegetation/PlantTable.cs
- Test: tests/Simulation.Tests/Vegetation/GerminationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 036, 026 (a la que añade la excepción de `germina_en_agua`), 024.
- Desbloquea: 038.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
