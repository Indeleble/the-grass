# Historia 022: La raíz encuentra el agua cercana

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-022-la-raiz-busca-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F1; regla 6
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-03, CA-58 (parte)
**Requisitos**: TR-veg-001
**ADR**: [ADR-0015](../../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md) — índices espaciales (estado: aprobado); [ADR-0004](../../../docs/40-decisiones/adr-0004-numeros-exactos.md) — números exactos (estado: aprobado)
**Resumen del ADR**: 0015: las consultas de cercanía usan el índice por trozos de 16 × 16; 0004: sin `float` en `Simulation`; `double` con `DetMath`; lo que se conserva, en enteros.
**Versión del ADR**: 0015 = 2026-12-06, 0004 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-03: chopo con S = 1 en una celda con H = 10 y otra con H = 80 a 10 m → lee 80; con la húmeda a 20 m, 10; con lámina a 10 m, 100.
- [ ] CA-58 (sin tala): con `S_raiz` = 0,9 alcanza agua a 10 m, y con un `S_raiz` menor no; `S_raiz` nunca baja.
- [ ] Un alcance de 0 lee solo su celda; en el borde del mapa no se sale.
- [ ] El resultado es el mismo con 1 y con N hilos.
- [ ] Rendimiento: se anota el coste por planta con 10⁵ plantas; el límite lo da el spike (P1).

## Notas de implementación
- Es el coste que más preocupa (spike, H1: unas 177 lecturas por chopo adulto con celdas de 2 m). Se mide y se anota; si el spike pide otra forma, la función queda detrás del mismo contrato.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/RootMoisture.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/RootMoistureTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004. Con un doble de humedad: no espera a hidrología.
- Desbloquea: 024.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
