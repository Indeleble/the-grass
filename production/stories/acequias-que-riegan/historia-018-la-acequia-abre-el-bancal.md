# Historia 018: La acequia abre el muro de un bancal

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR3
> **Estado**: Lista (tras integrar r1238-031-032)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1243: creada)

## Contexto
**Origen**: una acequia que llega al borde de un bancal cae al de abajo: el muro se abre solo en esa celda.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13; extensión, tabla de causas.
**Pruebas**: CA-65; CA-43 (los rechazos y el hueco que se cierra).
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (D5 y nota del 2026-12-31), ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchFaceUse.WhyOccupied` rechaza cualquier celda de muro, y lo hace antes de conocer el fondo. Si se abre o no depende del borde de la acequia: esa decisión pasa a `DitchSurvey`, después de F1.
- `BuildDitchHandler` mide el suelo con `terrain.Surface`, pero el agua usa la cota con el muro (`Effective`). **Al admitir celdas de muro hay que medir las dos con la misma cota** o el fondo queda desplazado. `DitchPublisher.RowOf` también mide con `Surface`: sin cambiarlo, la acequia se dibujaría a otra altura que la del agua.
- Si la zanja se talla en lo alto de la celda de muro, el agua ya lo resuelve como una acequia normal y el muro no cambia.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-65: coronación y terreno alto a 10,00, terreno bajo a 8,50, hondo 0,5: se construye, el agua cae al lado bajo y solo se abre esa celda. El muro sigue siendo el mismo y los vecinos sujetan la tierra.
- [ ] La solera que recibe el agua es la de la vista previa, a la unidad, con y sin muro.
- [ ] Quitar las filas de la acequia deja el muro cerrado sin tocarlo.
- [ ] Si el borde de la acequia queda por debajo de la coronación, se sigue rechazando hasta la 020.
- [ ] El fondo publicado es el que recibe el agua, también en la celda de muro.
- [ ] Un muro de dos celdas de grueso, o un giro dentro del muro, se sigue rechazando con `ditch_face_in_wall` (CA-43), también en un bancal.
- [ ] Fuera de los muros nada cambia: los tests de acequias existentes pasan sin tocarlos. `Build_ThroughAWall_IsRejected` tampoco: su muro sube 2 m sobre el borde.

## Archivos
Producción: 4 (≤ 5).
- `src/Simulation/HydraulicWorks/DitchFaceUse.cs`
- `src/Simulation/HydraulicWorks/BuildDitchHandler.cs`
- `src/Simulation/HydraulicWorks/DitchBed.cs`
- `src/Simulation/HydraulicWorks/DitchPublisher.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchThroughTerraceTests.cs` y una escena de agua en `tests/Simulation.Tests/Water/`.

## Fuera de alcance
- El conducto cubierto: [020](historia-020-construir-un-conducto-bajo-un-muro.md). El texto «el muro se abre»: [024](historia-024-el-plano-dice-como-cruza-el-muro.md). Dibujar el hueco: [016](historia-016-la-compuerta-se-ve-en-el-valle.md) no lo hace; va en la 024.

## Riesgos
- La fila guarda el fondo por debajo de la cota de la cara. Si se demuele el muro cruzado, la cota baja y el fondo se hunde con ella. Hoy no puede pasar, porque ninguna acequia cruza un muro; con esta historia sí, y lo arregla la [026](historia-026-la-acequia-sigue-pasando-bajo-el-muro.md), que va bastante después.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: hasta la 026 se admite ese defecto, anotado aquí]`. Alternativa: rechazar la demolición de un muro cruzado hasta entonces (un archivo más, de terraformación).

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Sin acequias por muros, el mismo hash.

## Dependencias
- **Depende de**: ninguna.
- **Desbloquea**: 020, 025 y 026.
- **En serie con**: 005 y las 015g a 015i de obras (mismos archivos); `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
