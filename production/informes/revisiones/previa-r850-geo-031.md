# Revisión previa: r850-geo-031 (geometria-compartida 031 y 027)

Fecha: 2026-12-26 · Revisado: `main...sesion/r850-geo-031` hasta `1eea19e7`, solo lectura, sin `dotnet`. Sustituye a las anteriores (hasta `b7989076`).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1 (m10)

El código y los tests están limpios. Queda una cifra desfasada en una ficha.

## Hallazgo
- **m10 · menor** · `production/stories/geometria-compartida/historia-027-partir-el-constructor-de-uniones.md:19` · CA-G027-3 dice que `JunctionCorners.cs` tiene 259 líneas; tras `1eea19e7` (`Taper`) tiene 265. Escenario: al cerrar la historia se comprueba el criterio contra una cifra que no es la del archivo.
  Arreglo: cambiar 259 por 265. Sigue por debajo de 300.

## m9: cerrado en `1eea19e7`
- `Bent` y las dos `TeeAt` pasan a 4 parámetros (`Bend`, `RoadPoint`); los valores de todas las llamadas son los de antes.
- `LowestOuter`, `Taper`, `RandomBranches`, `AssertPartitionOrOverlap` y `AssertOnItsAxisFromBothEnds` son extracciones: mismas condiciones, mismas aserciones y mismo orden de llamadas al azar.

## Comportamiento: sin cambios
- 031: cuerpos movidos con las mismas condiciones y orden; `Prepare` y `FarthestOn`, partidos, dan los mismos resultados y motivos.
- 027: `FromRing`, `Prepare` y `BuildOrReason` devuelven pareja con los motivos de antes; las ramas salen en el mismo orden.
- `comprobar-premisas.ps1` en el worktree de la rama: sin hallazgos. Batería, formato y hashes: los que anotan las fichas; no se repiten. La comprobación con SimCli es anterior a `1eea19e7`, que solo extrae métodos.

## Lo pedido
- `FarthestOn`: no necesita excepción (`SidesOf`, `FarthestOfSegment`).
- Ningún método de los archivos tocados pasa de 4 parámetros ni, por lectura, de 30 líneas. `JunctionDraft` y `Round` son registros de datos.
- `using` de los siete `.cs`: ninguno sin uso (leídos, sin compilar).
- Producción: cinco archivos, dentro del tope. `JunctionBuilder.cs` 248 líneas, `JunctionCorners.cs` 265, `LooseEnds.cs` 298, `LooseEndCorners.cs` 108.
- Deuda: el cierre de TD-246 se sostiene por lectura; TD-247 ya no cita `JunctionBuilder.cs`.

## Queda apuntado (con destino)
- `CompoundJunction.cs` tiene 440 líneas (más de 300, anterior a la rama): historia 029 (CA-G029-2, TD-247). La 029 depende de esta rama sin integrar y de la 028, que no está hecha.
- TD-214: historia 028. TD-242: historia 032 (cambia comportamiento).

## Para el repaso
Solo la cifra de m10. No hace falta ninguna batería.
