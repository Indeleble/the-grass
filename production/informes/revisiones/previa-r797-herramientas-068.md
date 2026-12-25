# Revisión previa: r797-herramientas-068

> Sesión r802 · 2026-12-25 · 4.ª ronda: `main...sesion/r797-herramientas-068` (`bd316d95`..`87dfbadc`); lo nuevo, desde `0b5d53f7` · solo lectura, sin `dotnet`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

## Filtro sin modelo
`comprobar-historia -Rama` (4 historias) y `comprobar-premisas` (en el worktree de r797): sin problemas. `comprobar-deuda -Rama`: una EXACTA, TD-497 (`RoadPlanJunctions.cs`), ya con historia (090); la rama solo cambia ahí un comentario; de las CARPETA no se ve ninguna que obligue. `git merge-tree` con `main`: sin conflictos.

## Hallazgo abierto
1. **Menor. La ficha no tiene evidencias del arreglo de la 3.ª ronda** (`historia-068-dos-quiebros-muy-cerrados-no-dan-tira-invertida.md`, `## Evidencias`): acaban en la 2.ª (Simulation 9528), anterior a `429f9671` y `6b47a6f2`. Tampoco las traen los mensajes de commit. Sin `dotnet`, no puedo afirmar que el test nuevo fallara antes del arreglo ni que el build y las pruebas estén en verde con el código que se va a integrar.
   Arreglo: pasar la batería rápida, las lentas de `Roads` y `dotnet format`, y anotar **Fallo inicial** (la aserción) y **Verde final**. No hace falta tocar código.

La deuda solucionable es este mismo punto.

## Los 2 de la 3.ª ronda: cerrados
1. Contornos válidos dados por no simples: el repetido se mira ya sobre el contorno fundido (`StripRings.cs:66-71`), con test en un commit anterior para los dos ejes del hallazgo. Un pellizco (repetido no seguido) se sigue rechazando.
2. 068c: sin la pregunta, cita 051 y 051b, un solo resultado en CA-H068c-1, criterio para la cuerda de 1 mm, 2 archivos y antes de la 051. La frase falsa de la 051b está corregida (`KinkReasonsOf`, `RoadPlanLimits.cs:68`, se salta los arcos).

## Comprobado (rama entera)
- **Determinismo**: sin azar ni reloj; los `HashSet` y `Dictionary` solo se cuentan o consultan. Cada corte es interior, así que los bucles terminan. Las piezas no entran en el estado ni en el hash.
- **Coste del contorno**: la comprobación es cuadrática, una vez por parte (se repite al perder un quiebro). El presupuesto de la vista previa (2 ms, ADR-0016 D6) lo superan el arco largo (p95 8,1 ms) y la calle de 18 cruces (6,4 ms); `main` ya lo superaba (7,5 y 5,1 ms; medidas de la ficha, con carga variable). El último arreglo no cambia el orden del coste. Destino: 056, CA-H056-7.
- **Refactor** (`StripRings.cs`, `StripParts.cs`): commits propios, sin cambio de comportamiento al leerlos.
- **Más allá de la ficha**: se aceptan quitar los dos quiebros, aplicar la regla a los cortes de cruce y retirar la excepción del trazo 149.

## Para la principal
La épica no tiene aún fila de la **068c** y la 051 no la cita en «Dependencias»: añadir las dos cosas al integrar, o la 051 puede pasar a `Lista` antes que ella.
