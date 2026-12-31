# Historia 036: Dato de filtración de los muros, a 0

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR8
> **Estado**: Lista (tras integrar r1219-caudal)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1243: creada)

## Contexto
**Origen**: el dato existe para cuando haya lluvia y suelo; hoy los muros no dejan pasar agua.
**Especificación**: `mundo/terraformacion` (aprobada), Parámetros de `mundo/terraformacion`; hidrología, regla 15.
**Pruebas**: sin CA propio: se prueba la carga.
**Requisitos**: TR-agua-015.
**ADR**: ADR-0013; aprobados.
**Ensamblados**: Simulation, Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `wall_materials` lleva cuatro datos por material y pasa por estos cuatro archivos.

## Criterios de aceptación
- [ ] `seepage_mm_per_day` = 0 en madera y en piedra se carga y cuenta en el hash del contenido.
- [ ] Un valor negativo o ausente detiene la carga con un mensaje que nombra material y parámetro.
- [ ] Ningún cálculo lo lee. No lleva test: se comprueba en la revisión, buscando el nombre en `src/` (solo la carga y el hash del contenido).

## Archivos
Producción: 4 (≤ 5).
- `data/world/terraforming/terraforming.jsonc`
- `data/world/terraforming/terraforming.schema.json`
- `src/Content/TerraformingBinding.cs`
- `src/Simulation/World/Terraforming/TerraformingDefinition.cs`
Tests: `TerraformingDataTests` (casos nuevos). `WallMaterialParameters` se crea por posición: hay que añadir el valor en `CancelWorkOrderTests`, `TerraformingSamples` y `WallMaterialReservationTests`.

## Fuera de alcance
- Que un muro filtre: cuando haya lluvia y suelo (hidrología).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: se admite cualquier valor ≥ 0; el máximo está «por fijar» en la especificación]`.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
**Cambia el hash del contenido.**

## Dependencias
- **Depende de**: ninguna.
- **Desbloquea**: —.
- **Espera a que se integre `sesion/r1219-caudal`**: toca los mismos cuatro archivos.
- **En serie con**: —.

## Evidencias
- **Tipo**: Datos · **Exigido**: tests de carga en verde.
- **Fallo inicial**: no se exige (Datos o Visual); si hay lógica, su aserción.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
