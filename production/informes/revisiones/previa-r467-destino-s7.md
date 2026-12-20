# Revisión previa: sesion/r467-destino-s7 (Destino de S-7 y S-7e)

> **Revisor**: r469-previa-r467 (solo lectura, Opus) · **Fecha**: 2026-12-20 · **Diff**: `main...sesion/r467-destino-s7` (1 commit, `b9316da0`; solo documentos: `## Destino` de S-7, E1-E18, y de S-7e, G1-G13; `prototypes/indice.md`, 2 filas; `production/epics/obras-hidraulicas.md`, OH13 y OH14)

## Filtro sin modelo
- `tools/comprobar-spikes.ps1`: 0 hallazgos. `tools/validar-docs.ps1`: 0 errores, 0 avisos.
- `docs/40-decisiones/` y `docs/10-sistemas/`: ninguna línea en el diff.

## Comprobado sin defecto
- Cobertura: toda opción, recomendación, `[PREGUNTA]`, «Pendiente» y parámetro de los dos spikes tiene fila (los `[PREGUNTA]` de criterios de medida ya se consumieron en el spike).
- E8 = A: hidrología 006, 024a y 024 existen, están `Hecha` y cubren BT con el traslado en el mismo paso (CA-15h, CA-15k).
- D creíbles contra ADR-0020: E2 (alternativas, «Enlace en diagonal (D, DC). No se reabre»), E5 (C0, C1, C2), E7 y G5 (nota S-7e: «Sustituye a F2 tal cual»), E9 (A y B).
- N/A: E10 (D8 cita ADR-0013 D6) y E17 (D9) son medida ya aplicada. Índice: las dos filas pasan a «sí», correcto.

## Hallazgos
1. **Medio** — `docs/30-investigacion/spike-compuerta.md:216-217` (G9, G10), `production/epics/obras-hidraulicas.md:38-39` (OH13, OH14). La oscilación del depósito profundo y el Courant de la reapertura ya están medidos y decididos: nota de ADR-0020 del 2026-12-04 (S-7f y S-7g), «El Courant > 1 al reabrir una compuerta (S-7e) era la oscilación del depósito», se corrige con `factor_cfl_2d` y `theta_difusion` (nota de ADR-0001), «SCp (D4) no cambia» y «Cierra el "Fuera de lo medido" de la nota de S-7e». G10 dice lo contrario («el planificador no ve la velocidad»). Escenario: OH14 («Antes de la historia de embalses o tomas») hace que una sesión vuelva a medir, o espere, algo ya cerrado y aplicado en hidrología. Arreglo: G9 → A con el mismo destino que S-7f (hidrología, `data/water/core/core.jsonc`, TR-agua-024; historia 031); G10 → D (motivo: era la oscilación del depósito, nota de ADR-0020 del 2026-12-04); quitar OH14 y el Courant de OH13.
2. **Medio** — `spike-compuerta.md:214` (G7) y la propuesta a la principal de pasar `/propagate-design-change`. La propagación a obras hidráulicas ya está hecha: `docs/10-sistemas/agua/obras-hidraulicas/revisiones.md:9-15` (cambio admin del 2026-12-03: regla 6, F2 «altura de la hoja», `perdida_compuerta`, CA-11 reescrito, CA-47 nuevo); `especificacion.md:161-175` y `:254-255`. Escenario: la principal repite una propagación ya hecha y OH7 queda bloqueada por una condición cumplida («la historia no se escribe sin la propagación hecha»). Arreglo: G7 → ancla en `especificacion.md` (F2, regla 6) y `pruebas.md` (CA-11, CA-47), B hacia OH7 sin condición; retirar la propuesta.
3. **Medio** — `docs/30-investigacion/spike-esquina-canales.md:332` (E18). Las propagaciones que lista ya están aplicadas: `agua-nucleo.md` (§8 sustituido por BT: 22 citas de ADR-0020 o traslado), obras regla 13 y CA-26 «sin condicional» (`obras-hidraulicas/revisiones.md:24-28`), `conducto_no_admitido` ajustado en `herramientas-de-trazado/extension.md:153` y `revisiones-extension.md:18`. OH5 no menciona ninguna propagación, así que la fila B no la cubre. Falta además ADR-0016 E2 de la lista del spike (`:296`). Arreglo: N/A (ya propagado el 2026-12-03, con las anclas) o, si queda algo concreto sin propagar, nombrarlo y llevarlo a una fila OH que lo diga.
4. **Medio** — `spike-compuerta.md:215` (G8) y la propuesta «G8 sin TR». El TR existe: `docs/20-arquitectura/requisitos-tecnicos.md:101`, TR-ohid-003 «respuesta de la compuerta al agua», `resuelto` por ADR-0020 D6 con la nota de S-7e (la propia G6 lo cita). OH7 tampoco menciona ningún TR pendiente. Escenario: la principal crea un TR duplicado. Arreglo: G8 → N/A (motivo: TR-ohid-003) y retirar la propuesta.
5. **Menor** — `production/epics/obras-hidraulicas.md:36` (OH10): la columna «Spike (Destino)» cita «(E4, E6)»; la fila que la alimenta es E16 (`spike-esquina-canales.md:330`). Arreglo: «(E16)».
6. **Menor** — `spike-compuerta.md:212` (G5): el motivo «F2 incumple G1 y G4» usa los criterios de «Métricas y criterios», pero en la misma tabla G1 y G4 son la decisión GR y el registro. Arreglo: «incumple los criterios G1 y G4 de "Métricas y criterios"».
7. **Menor** — `spike-compuerta.md:220` (G13): el motivo dice «aplicada la recomendada», pero 0,5 lo fijó el usuario (ADR-0020, nota de S-7e del 2026-12-03, «Decisión del usuario»: «`apertura_media` = 0,5 = hoja a media altura»; `especificacion.md:175`). La D está bien aplicada, pero el motivo debe citar esa decisión: así no parece una pregunta que el usuario aún tenga que confirmar.
8. **Menor** — `spike-esquina-canales.md:325` (E11): describe el disperso del spike («índice por celda + tabla»), que ADR-0020 D3 sustituyó por TF y la nota de S-7d por TFx (PF queda de recambio). OH3 cubre TFx, no ese formato. Arreglo: «formato de canales en la GPU (TF, después TFx; el índice por celda de S-7 queda superado)».
9. **Menor** — `spike-esquina-canales.md:318` (E4): «`conducto_no_admitido` deja de hacer falta» lo contradice ADR-0020 D5 y `extension.md:153`: sigue para un muro de más de una celda, un giro dentro del muro o la solera sobre la coronación. Arreglo: «solo para muro de más de una celda o giro (D5)».
10. **Menor** — `production/epics/obras-hidraulicas.md:31` (OH5) y `:33` (OH7, editada en la rama): «nombres en inglés propuestos, pendientes del glosario». Ya están en `glosario-de-identificadores.md:356-359` (`half_opening_fraction`, `conduit_local_loss`, `conduit_height_m`, `gate_loss`). Arreglo: quitar «pendiente(s) del glosario».
11. **Menor** — `production/epics/obras-hidraulicas.md:38-40`: OH13 y OH14 van antes de OH12. Arreglo: ordenarlas tras OH12 (o borrar OH14, ver 1).

## Propuestas a la principal (punto 4 del encargo)
- `/propagate-design-change` por G7: **no hace falta** (hallazgo 2). TR de G8: **ya existe** (hallazgo 4). Glosario: correcto que no hace falta nada; falta quitar el «pendiente» de OH5 y OH7 (hallazgo 10).

Veredicto (previa): CON DEFECTOS, 11 abiertos

## Repaso
> **Revisor**: r472-repaso-r467 (solo lectura, Opus) · **Fecha**: 2026-12-20 · **Diff**: arreglos `9d621c5a`, `713e48b8`, `e7a7bb75` (solo `spike-compuerta.md`, `spike-esquina-canales.md`, ambos `borrador`, y `obras-hidraulicas.md`). Ningún documento aprobado ni esta previa en `main...sesion/r467-destino-s7`.
- Filtro: `comprobar-spikes.ps1` 0 hallazgos; `validar-docs.ps1` 0 errores, 0 avisos (worktree de la rama, `e7a7bb75`).
- 1 cerrado: ADR-0020:442-445 confirma el Courant como oscilación del depósito (`factor_cfl_2d`, `theta_difusion`); historia 031 de hidrología `Hecha` (TR-agua-024, `core.jsonc`). G9 = A, G10 = D con motivo, OH14 quitada, OH13 sin el Courant.
- 2 cerrado: G7 ancla en `especificacion.md` y `pruebas.md` (CA-11 :23, CA-47 :59) y `revisiones.md:9-15`; B sin condición.
- 3 cerrado: E18 = N/A con `revisiones.md:24-28`, `extension.md:153` y agua-nucleo §8 (cabecera :22-26). ADR-0016 E2: la propagación está en su nota del 2026-12-03 (`adr-0016:341`, «La diagonal sigue apagada», `L_k`) y la de ADR-0008 D4 en `adr-0008:457`; «ya citan ADR-0020» es cierto y basta para una fila N/A: no se exige ancla aparte.
- 4 cerrado: G8 = N/A; TR-ohid-003 en `requisitos-tecnicos.md:101` (nota) y `:382` (fila).
- 5-11 cerrados: OH10 cita E16; G5 nombra «Métricas y criterios»; G13 cita la decisión del usuario y `especificacion.md:175`; E11 TF/TFx; E4 con D5; OH5 y OH7 sin «pendiente» (`glosario:356-359`), y la `[PREGUNTA]` de nombres retirada; OH13 tras OH12.

Veredicto: APROBADA
Hallazgos abiertos: 0
