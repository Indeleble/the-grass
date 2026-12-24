# Historia 009: La tabla de plantas

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-009-tabla-de-plantas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 1, 9 a 13; «Estados y transiciones»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01 (la parte de estado)
**Requisitos**: TR-veg-001
**ADR**: [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado); [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado)
**Resumen del ADR**: 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids; 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas.
**Versión del ADR**: 0006 = 2026-12-01, 0002 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Cada planta tiene id creciente, especie, celda, tamaño S, `S_raiz`, σ, H_ef, edad, edad máxima y estado (viva o muerta en pie).
- [ ] Se da de alta y de baja en orden de id; un id retirado no se reutiliza.
- [ ] El hash cubre todas las columnas: un test por campo comprueba que cambiar solo ese campo cambia el hash.
- [ ] Las plantas de un trozo se obtienen por el índice de 16 × 16 (ADR-0015 D1), que es derivado y no entra en el hash.
- [ ] TD-079, TD-080 y TD-102: una columna o fila con referencias dentro se rechaza, y lo comprueba un test.
- [ ] Rendimiento: ≤ 50 bytes por planta en memoria `[PREGUNTA: aplicada la recomendada]`; se anota la cifra real (ADR-0006, criterio 8).

## Notas de implementación
- Las tres deudas tienen como disparador «primera historia de vegetación». Si el cambio de `Entities/` obliga a tocar más archivos, se parte antes de empezar.
- El tocón no existe en el MVP: una muerta en pie se queda (épica, pregunta 4).

## Fuera de alcance
- El proceso diario (012) y el guardado (013).

## Archivos
- src/Simulation/Vegetation/PlantTable.cs (nuevo)
- src/Simulation/Vegetation/PlantTableHashing.cs (nuevo)
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/ChildTable.cs
- src/Simulation/Entities/WideColumn.cs
- Test: tests/Simulation.Tests/Vegetation/PlantTableTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 011, 014.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
