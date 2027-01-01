# Historia 024: Cada día las plantas viven, crecen o mueren según el agua

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera a la 021 (hidrología 034b)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-024-vivir-crecer-y-morir
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 9 a 13 y 24 a 26; F0
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-08, CA-14, CA-34
**Requisitos**: TR-veg-003, TR-veg-005
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado); [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids; 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios.
**Versión del ADR**: 0002 = 2026-12-01, 0006 = 2026-12-01, 0013 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] El cierre del día actualiza cada planta en orden de id: humedad efectiva, viabilidad, vigor, tamaño, edad y muerte.
- [ ] En la raíz real, con la gemela y una semilla fija, un chopo con la raíz al agua conserva σ = 1 y otro sin agua en la raíz pierde vigor y acaba muerto en pie (CA-08).
- [ ] Sin humedad publicada solo corre la edad: ninguna planta muere de sed por falta de dato.
- [ ] La primera vez que hay humedad, H_ef empieza en la de su raíz (regla 27).
- [ ] Mismo hash con 1 y con N hilos y a cualquier velocidad (CA-01). CA-34: ninguna muerte genera aviso.
- [ ] Rendimiento: se mide el paso real con 10⁵ plantas (ADR-0006, criterio 8; TR-veg-003); el reparto de los 50 ms lo propone el spike.

## Notas de implementación
- Los valores de sequía son los de la especificación aprobada, provisionales hasta la 025. Con ellos un solo verano no mata un chopo (spike, H6): es lo esperado, no un fallo.
- En el juego real, con el agua en la GPU, no se nota hasta hidrología 039e.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
> Al retomarla se recuentan: `SessionVegetation.cs` y `VegetationDayProcess.cs` ya existirán, creados por la 029 para la hierba.

- src/Simulation/Vegetation/VegetationDayProcess.cs
- src/Simulation/Vegetation/PlantDayStep.cs (nuevo)
- src/Simulation/Session/SessionVegetation.cs
- Test: tests/Simulation.Tests/Vegetation/PlantDayStepTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004b, 005, 012, 021, 022, 023.
- Desbloquea: 025, 033, 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
