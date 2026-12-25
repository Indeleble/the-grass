# Historia 038: Zanja, presa y verano seco, comprobados

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 021b (y con ella a hidrología 034b)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-038-zanja-presa-y-verano-seco
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Fantasía del jugador»; reglas 15 y 18; F8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-40 (hierba) y lo que CA-38 dice de la herbácea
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
Los umbrales son la recomendación aplicada, sin medir `[PREGUNTA: aplicada la recomendada]`. «Máximo del sitio» es el objetivo de F8 con agua de sobra: 1 en limo y arcilla, 0,375 en arena y 0,125 en grava.
- [ ] Zanja: con agua en la zanja, al final del primer verano las celdas a 2 m o menos tienen al menos el 80 % de su máximo, y el erial a 20 m o más, h ≤ 0,1.
- [ ] Presa: el mismo valle, con la misma semilla, con presa y sin ella. Al final del verano, la orilla del embalse tiene al menos el 80 % de su máximo; esas mismas celdas sin presa, el 25 % o menos.
- [ ] Verano seco: donde se retira el agua la hierba se agosta, y su masa sigue en la celda como hierba seca (diferencia 0 en la unidad mínima). Cuando vuelve el agua, reverdece.
- [ ] CA-38 (hierba): una franja regada de forma constante tiene h > 0,3 a las 2 estaciones, en limo.
- [ ] Sin tocar nada: al final de la primavera del año 10, la superficie con hierba de la ribera es al menos el 90 % de la del año 2, y mayor que 0.
- [ ] CA-40 (hierba): en 5 años, h, la seca y H_ef no salen de su rango.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Llevan `[Trait("Category", "Slow")]`. No cambia código de producción: si un umbral falla, el dato va al usuario para calibrar; no se ajusta el umbral.
- Hoy en la partida no llueve (`AbsentRain`): el único verde sale del río, la zanja y la presa. Las pruebas se hacen así.
- Con los caudales aprobados el río baja en verano al 10 % del de primavera, pero no se seca. Si por eso la orilla sin presa sigue verde, es un dato para el usuario (spike de ecología, pregunta 5).
- El hueco de los árboles (CA-36, CA-39 y las leñosas de CA-38) es de después del MVP.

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
- Depende de: 021b, 029; hidrología 034b.
- Desbloquea: 039.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
