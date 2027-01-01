# Historia 054: El montón automático no nace donde se ve agua

> **Épica**: terraformacion (congelada: solo defectos con test) · **Estado**: Hecha (2027-01-01) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: XS
> **Rama**: `sesion/r1219-caudal`
> **Origen**: hallazgo M2 de `production/informes/revisiones/previa-r1219-caudal.md` (revisión r1246)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 5 («Celda libre y agua visible») · **ADR**: ADR-0016 (aprobado)

## Problema
Al separar los dos mínimos (052), la celda libre para un montón automático se quedó con el de las obras, 0,05 m. En verano el río lleva 3,5 cm y se ve, pero sus celdas contaban como libres: lo excavado junto a él podía amontonarse dentro. La regla 5 pide el mínimo visible, 0,02.

## Criterios de aceptación
- [x] CA-H054-1: con el contenido de `data/`, una celda con 19 mm es libre y con 20 y 35 mm no: el montón nace en la siguiente más cercana. — `AnAutomaticStockpile_IsNotBornWhereWaterIsSeen`
- [x] CA-H054-2: la celda libre no depende del mínimo de las obras (visible 50 mm, obras 80 mm). — CA-24i, `Automatic_ACellIsFreeBelowTheVisibleDepth`
- [x] CA-H054-3: parar y reanudar las obras sigue con 0,05 m. — tests de la 052, sin cambios

## Archivos
Producción: 2 (con ellos, 7 en la rama; reclamado y autorizado por la principal).
- `src/Simulation/World/Terraforming/StockpileSurplus.cs`
- `src/Simulation/Session/SessionTerraforming.cs`

## Evidencias
**Fallo inicial** (`c2316654a`; 2 fallan de 38):
```
AnAutomaticStockpile_IsNotBornWhereWaterIsSeen(depthMm: 20 y 35): Assert.Equal() Failure: Collections differ
Expected: [CellIndex { Value = 361 }]  Actual: [CellIndex { Value = 330 }]   (330 es la celda con agua)
```

**Verde final**: sobre `1a060e3a9`. Rápidas de la solución: 3.826 de presentación y 12.263 de simulación pasan, 0 fallan, 1 omitido. Lentas en Release: `Terraforming` 16, `Session` 39 y `SimCli` 30, todas pasan. SimCli con río, `--seed 1`: 12:00 `5a0b7be9894687bc`, 24:00 `be5d36707f9f0b0f`, los mismos que antes del arreglo, y sin violaciones de conservación.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Las líneas base ya caducan con la rama: renovarlas necesita el sí del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia el dibujo.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Decisiones propias
- El mínimo visible entra por `SurplusGround`, con lo demás que se pregunta del terreno, y no por `Stockpiles`, que solo guarda el de las obras.

## Revisión de código
Autorrevisión: `StockpileSurplus.IsFree` es el único sitio que elige la celda; el valor sale de `HydrologyParameters` al montar la partida, sin estado nuevo en el hash ni en el guardado. La histéresis no cambia. Falta el repaso independiente de este arreglo (toca `src/Simulation`).

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: solo logica; el usuario acepta cerrarlas.
