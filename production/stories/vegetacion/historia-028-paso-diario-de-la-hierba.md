# Historia 028: La hierba sigue al agua cada día

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera el spike de ecología (`docs/30-investigacion/spike-ecologia-viva.md`), sin medir (cómo se reparte el paso diario) y la 027
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-028-paso-diario-de-la-hierba
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 15, 18, 21 y 24; F8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-17, CA-18, CA-33 (h a 0)
**Requisitos**: TR-veg-003
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios.
**Versión del ADR**: 0002 = 2026-12-01, 0013 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-17 y CA-18 sobre un mapa: con humedad sube, y en el erial seco es 0 al acabar el primer verano.
- [ ] CA-33 (sin materia orgánica): al cambiar una celda, su h pasa a 0 en ese paso.
- [ ] Una celda que deja de ser libre pierde su hierba poco a poco.
- [ ] Al empezar, h es su objetivo con el agua asentada (regla 27).
- [ ] Mismo hash con 1 y con N hilos.
- [ ] Rendimiento: el de P4 del spike, cuando el usuario lo apruebe.

## Notas de implementación
- El spike decide si se recorre todo el mapa, solo lo que cambia o por bandas; cualquiera de las dos últimas toca la regla 24 de la especificación aprobada.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousDayStep.cs (nuevo)
- src/Simulation/Vegetation/HerbaceousLayer.cs
- Test: tests/Simulation.Tests/Vegetation/HerbaceousDayStepTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007, 026, 027, 021.
- Desbloquea: 029.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
