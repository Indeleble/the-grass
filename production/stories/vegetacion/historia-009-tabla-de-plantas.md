# Historia 009: La tabla de plantas

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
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
- [ ] TD-079 (parte de plantas): `PlantTable` solo admite columnas `unmanaged`, y un test recorre los tipos de sus columnas y falla si alguno lleva referencias.
- [ ] Rendimiento: se anota en la ficha cuántos bytes ocupa cada planta en memoria, sin tope (ADR-0006, criterio 8, solo pide medir).

## Notas de implementación
- `src/Simulation/Entities/` no se toca. ADR-0006 pide `unmanaged` solo a las tablas de plantas y montones; `Segments`, `Stockpiles`, `Walls` y `RoadNetwork` llevan referencias en sus columnas a propósito, y una prohibición general las rompería.
- Qué pasa con cada deuda, para que la principal lo anote al integrar: **TD-079**, pagada para las plantas; sigue abierta solo para los montones, con disparador «primera tabla de montones» (`LoosePiles` no usa `EntityTable`). **TD-080** y **TD-102**, no las toca esta historia: la tabla de plantas no tiene columnas con referencias, `WideColumn` ni `ChildTable`; su disparador pasa a «primera columna o fila hija con referencias mutables».
- Cuenta previa: id 8, especie y celda 8, cuatro `double` 32 y marca de baja 1 son 49 bytes, sin contar edad, edad máxima ni estado.
- El tocón no existe en el MVP: una muerta en pie se queda (épica, pregunta 4).

## Fuera de alcance
- El guardado (013) y el proceso diario (012).

## Archivos
- src/Simulation/Vegetation/PlantTable.cs (nuevo)
- src/Simulation/Vegetation/PlantTableHashing.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/PlantTableTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 011, 013, 014, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
