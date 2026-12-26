# Revisión previa: r850-geo-031 (geometria-compartida 031)

Fecha: 2026-12-26 · Revisado: `main...sesion/r850-geo-031` (`6fc73b2c`..`d58aa786`), solo lectura, sin `dotnet`. Sustituye a la primera pasada (hasta `6bf3c537`).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2 (m5 y m6)

## Comportamiento: sin cambios
- `LooseEndCorners.cs`: cuerpos movidos sin cambios; las tuplas `roads` y `between` pasan los mismos valores en el mismo orden.
- `LooseEnds.Prepare` partido: mismo orden (esquinas, franjas, cubierto, cortes, `LevelCuts`, cabos) y mismos motivos. `StartsOnTop` + `AddRange` deja los trazados en el mismo orden.
- `FarthestOn` partido: solo cambia el agrupamiento de los máximos, que no depende del orden.
- `JunctionBuilder.Prepare`: mismas dos condiciones y mismos resultados. Nadie más usa los miembros movidos.
- `using` de los tres `.cs` de la rama: todos en uso.
- Batería, build y hashes: los que anota la ficha; no se repiten.

## Primera pasada: cerrados
- m1: la excepción de `FarthestOn` ya no existe (`SidesOf`, `FarthestOfSegment`); no queda ninguna que admitir.
- m2, m3: en `LooseEnds.cs` y `LooseEndCorners.cs` no queda ningún método con más de 4 parámetros. `Round` es un registro de datos, no un método.
- m4: recuentos correctos (298 y 108).

## Hallazgos (menores, anteriores a la rama, en un archivo que toca)
La ficha los deja para la 027, pero se pueden arreglar ahora y la rama queda en 5 archivos de producción, dentro del tope («Antes de integrar, todo lo solucionable», 1 a 3). En commits `refactor(...)`, sin tocar tests.

- **m5 · menor** · `JunctionBuilder.cs:42-43` y `61-62` · `FromRing` y `Prepare` tienen 5 parámetros (CA-G027-2). Arreglo: devolver `(JunctionPieces?, string? Reason)` y `(JunctionDraft?, string? Reason)`, como `LooseEnds.Prepare`; adaptar `:36`, `:45` y `CompoundJunction.cs:338` (cuarto archivo). `Prepare` queda además en dos `return`.
- **m6 · menor** · `JunctionBuilder.cs` · 501 líneas. Arreglo (CA-G027-3): sacar a `JunctionCorners.cs` (quinto archivo) de `Between` a `WithFillet`, con `Corner` y `Opening`; el resultado debe bajar de 300. Si arrastra llamadas en más archivos, parar y avisar.

Al arreglarlos, anotar en las fichas 031 y 027 que CA-G027-2 y 027-3 quedan hechos aquí (la principal cierra o retira la 027).

## Descartado
- `JunctionBuilder.Build(..., out reason)` (`:31`) tiene 5 parámetros: es la entrada que usan los tests (`out var reason`) y cambiarla rompe la guarda CA-G031-2. No lo pide la 027.

## Queda apuntado (no cabe: la rama llega a 5 archivos)
- `CompoundJunction.cs` por tamaño (435 líneas): historia 029. TD-242: historia 032 (cambia comportamiento).
- TD-213 queda pagada con m5 y m6; TD-214: historia 028; TD-247: historia 029.

## Para la principal
- TD-215 (`JunctionBuilder.cs`, «Espera»): su disparador, la red de caminos como estado, parece cumplido. Comprobar si el escenario aún se da y darle destino al integrar; es M y no entra en un refactor puro.

## Para el repaso
Guarda (`Junction`, `CompoundJunction`, `PlatformOutline`, `Roads`), build sin warnings, `using` de `JunctionBuilder.cs`, `JunctionCorners.cs` y `CompoundJunction.cs`, y los dos hashes de SimCli sin cambio.
