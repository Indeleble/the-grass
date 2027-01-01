# Previa de `sesion/r750-fichas-errores` (r751, solo lectura)

Diff `main...sesion/r750-fichas-errores`: 9 fichas, sin código. Primera pasada sobre `19a9008a` (8 fichas); repaso sobre `96baa54d` (5 fichas cambiadas y la nueva recursos 022). Contrastado leyendo `src/` en `814b3ac6`; no se ha ejecutado nada. Filtro sin modelo: no aplica (solo fichas).

Veredicto: APROBADA
Hallazgos abiertos: 0

## Hallazgos de la primera pasada, cerrados en `96baa54d`
1. **Serio, corregido** — textos 027: el tipo de `X` se deduce de los sufijos de cualquier idioma si el inglés tiene el hueco `X`. CA-3 incluye el inglés sin sufijo con el español con él, y CA-4 ya no contradice el ADR-0027 D5.
2. **Serio, corregido** — recursos 021: entra `TransferHandlers.cs` (3 archivos) y CA-5 cubre recoger lo ajeno. CA-6 y la `[PREGUNTA]` deciden lo del puerto interno: lo recoge o saca cualquier comando de sistema, nunca un mod. Es compatible con `EarthReservationTests.Deliver`, que emite como sistema (`:604-610`).
3. **Medio, corregido** — recursos 020: entra `TransferHandlers.cs` (`HoldArithmetic`), sale `StorageSites.cs` y quedan 4 archivos. El titular se guarda por ID de texto, y la tabla de emisores llega con la historia nueva 022, de la que depende.
4. **Menor, corregido** — comandos 020, CA-2: el último paso se comprueba con un cierre explícito de la repetición.
5. **Menor, corregido** — necesidades 018, CA-2: cubre también las necesidades `condition`.

## Historia nueva: recursos 022
- Los 5 archivos bastan: la tabla nace en `SessionCommands.Mount` (`:43`), `GameSession` monta los comandos antes que los estados (`:80` y `:86`) y `SessionStates.Build` crea `ResourceState` (`:79`), único sitio de `src/` que lo hace.
- `EmitterTable` solo traduce de ID a número, como dice la ficha. El orden 022 → 020 → 021 es coherente y sin ciclos.
- El manejador ya recibe origen y emisor (`CommandContext.Key`), así que la 021 no necesita más archivos.

## Observado en el repaso y descartado como hallazgo
- **Textos 027, tipo deducido con mods**: si un mod usa `resource_sex` donde el juego base usa `resource_gender`, el tipo del mod no debe pisar el del base, o un mod bloquearía el arranque. Descartado: `EntryValidator` ya fija que ningún mod puede estropear una frase del juego base (`:22-24`); es una precaución al implementar, no un defecto de la ficha.
- **Recursos 021, grupo ajeno al cancelar**: B puede cancelar lo suyo nombrando el grupo de A, y lo comprometido vuelve antes a ese grupo. Descartado: cuando A cancela lo suyo, los totales son los mismos, y B no gasta nada de A.

## Correcto desde la primera pasada (sin cambios)
- **Defectos y «hoy falla»**: los de comandos 020, geometría 025, necesidades 018, publicación 019, contenido 038 y textos 027 existen en las líneas citadas.
- **Archivos**: comandos 5, geometría 1, necesidades 5, publicación 3, contenido 2 y textos 5.
- **Puntos descartados del triaje**: TD-161, TD-393, TD-395 y los subpasos de TD-422 se sostienen como descartados.
