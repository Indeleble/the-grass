# Historia 038: Zanja, presa y verano seco, comprobados

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera el spike de ecología (`docs/30-investigacion/spike-ecologia-viva.md`), sin medir (umbrales) y las historias de las fases 4 a 6
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-038-zanja-presa-y-verano-seco
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Fantasía del jugador»; reglas 8, 9 y 16
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-36, CA-38, CA-39, CA-40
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
- [ ] Zanja: con agua desde el río, al final del primer verano h ≥ 0,5 a 2 m o menos de la zanja y ≤ 0,1 en el erial a 20 m o más (F1 del spike, si el usuario la aprueba).
- [ ] Presa: la hierba rodea el embalse y nace al menos una leñosa a 30 m o menos antes de acabar el año 3 si hay adultas cerca (F4 del spike).
- [ ] Verano seco: los mismos chopos y sauces viven con presa (≥ 90 %) y mueren sin ella (≥ 50 %) (F6 y F7 del spike).
- [ ] Sin tocar nada: tras 10 años siguen vivas algunas plantas resistentes. `[PREGUNTA]` cuántas como mínimo.
- [ ] CA-36 y CA-40 con `veg-01`: vive al menos el 80 % de las plantas de arranque al acabar el año 1, y ningún valor sale de su rango en 5 años.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Llevan `[Trait("Category", "Slow")]`. No cambia código de producción: si un umbral falla, el dato va al usuario para calibrar.
- CA-38 y CA-39 se pasan con las escenas de zanja y de año seco.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- tests/Simulation.Tests/Vegetation/MvpScenariosTests.cs (nuevo)
- tests/Simulation.Tests/Vegetation/VegetationSoakTests.cs (nuevo)
- Test: los dos de la lista

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 025, 029, 035, 037.
- Desbloquea: 039.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
