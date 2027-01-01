# Historia 013: La tabla de plantas se guarda y se lee

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/vegetacion-013-la-tabla-de-plantas-se-guarda
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Casos límite» (guardado)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-35 (la ida y vuelta de la tabla)
**Requisitos**: TR-veg-006
**ADR**: [ADR-0012](../../../docs/40-decisiones/adr-0012-guardado-y-carga.md) — guardado (estado: aprobado); [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado)
**Resumen del ADR**: 0012: cada dueño exporta e importa su estado en su sección; 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids.
**Versión del ADR**: 0012 = 2026-12-02, 0006 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Exportar una tabla con plantas vivas, muertas en pie e ids retirados e importarla en otra vacía da el mismo hash, los mismos ids y el mismo id siguiente.
- [ ] El estado de las plantas cumple `ISavableState`: `SessionStates.RequireSavable` lo acepta.
- [ ] Las especies se guardan por su id de texto: con el catálogo en otro orden, la lectura da las mismas plantas.
- [ ] Una especie que no existe falla con un error que la nombra; una versión de estado ilegible, también.
- [ ] El índice por trozos se reconstruye al leer y es igual al incremental.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Va antes que la 012: al meter la tabla en el hash sin guardado, `RequireSavable` lanza y no se monta ninguna partida.
- Se prueba con la tabla suelta y un resolutor de ids de prueba; no toca `Session/`.
- Al cargar no se vuelve a la generación: las plantas salen de su sección.
- Un guardado anterior, sin la sección de plantas: `[PREGUNTA: aplicada la recomendada: se rechaza con su mensaje, como en los cambios de formato anteriores]`. Se comprueba en la 012.

## Fuera de alcance
- Dar de alta `species` en `SessionLoad` y CA-35 en una partida entera: 012.

## Archivos
- src/Simulation/Vegetation/VegetationSaving.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/VegetationSavingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 009.
- Desbloquea: 012.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
