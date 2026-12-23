# Revisión previa: r669-sequia

Revisor: r672-previa-sequia (solo lectura, Opus) · 2026-12-22 · Diff `main...sesion/r669-sequia` (a4cb049a, 1 archivo: `docs/30-investigacion/sequia-por-especie.md`). Sin código: no aplica el filtro de premisas ni la batería.

## Comprobado sin defecto
- **Fuentes (6 contra la web):** F1 (Scott et al. 1999: ≈ 1 m → desecación y muerte de ramas en tres semanas; 0,5 m sin efecto) ✔. F4 (es Williams et al. 2022, GCB 10.1111/gcb.16376: umbral 0,5 m/año y máximo pasados ≈ 3 m acumulados) ✔. F5 (Rood et al. 2000, *Trees* 14: 248–257, «branch sacrifice») ✔. F14 (Nobel, FAO 2001: 20 % de CO₂ al mes; parénquima −50 % y clorénquima −13 % en tres meses) ✔. F18 (Pereira, Paredes y Espírito-Santo 2024, *Irrigation Science*) ✔. F7 ✘ (hallazgo 1).
- **«Hoy en la spec»:** τ, H y margen, raíz y `rebrota` de las 8 especies, y `dano_estres_dia` global 0,01, coinciden con `especificacion.md:557` y `:633-654`.
- **Cuentas:** Δ = 365,25/60 = 6,0875 ✔. Chopo H_ef 100 → 20 con H_raiz 10 y τ 60: 60·ln 9 = 131,8 días naturales = 21,7 de juego ✔; + 100 de muerte = 232 → 38 ✔. τ 20: 43,9 → 7,2 ✔. Daño 0,003: 333 → 54,8 ✔; con v = 0,10, 0,001/día → 2,7 años ✔. Sauce 0,004: 250 → 41 ✔; 55–100 margen 15 → f_H = 0 con H_ef ≤ 40 ✔. Romero y retama f_H(0) = 0,25 ✔. Todos los valores propuestos caben en los rangos de F1 y F5. (Precisión: el daño empieza ya con H_ef ≈ 23, cuando f_H < `v_estres`, no en 20. El total aproximado se mantiene.)
- **Decisiones del usuario:** el río que baja pero no se seca, la franja de 2–4 m y la presa con sentido se respetan. No cambia ni la especificación aprobada ni `data/`, y lo que se adopte va por `/propagate-design-change`. Las `[PREGUNTA]` se repiten en «Preguntas abiertas».

## Hallazgos
1. **Medio. F7 mal citada** (`sequia-por-especie.md`, Sauce y fila F7). El DOI 10.1007/s00468-009-0388-y es un ensayo de invernadero con plántulas de *Populus alba* (bajadas de 1–5 cm/día; ninguna sobrevive en sustrato grueso). La frase «*S. alba* con mortalidad significativamente mayor que *P. nigra*» es de Guilloy et al. (2011), *Wetlands*. Escenario: la propagación copia F7 a la especificación y la cifra del sauce queda apoyada en un artículo que no la contiene. Arreglo: citar Guilloy et al. 2011 (*Wetlands*) y, si se conserva el DOI de *P. alba*, citarlo aparte como dato de bajada máxima junto a F17.
2. **Menor. Propuestas sin efecto sobre la sed presentadas como si lo tuvieran** (tabla: taray y retama). Taray 5–100 con margen 10 da f_H(0) = 0,5, y retama f_H(0) = 0,25. Las dos quedan por encima de `v_estres` 0,15 incluso con H_ef = 0, así que nunca reciben daño por estrés hídrico. El daño 0,002 del taray no cambia nada, y τ 150 en la retama solo cambia el crecimiento (S_pot), no la supervivencia. Escenario: el usuario aprueba un campo nuevo por especie creyendo que salva al taray. Arreglo: decirlo en «Por qué», o quitar esas filas.
3. **Menor. `data/` citado como fuente de los parámetros de agua** (Propósito). `data/ecology/vegetation/species.jsonc` solo tiene colocación y rendimientos; τ, H, margen, raíz y daño todavía no están en `data/`. Escenario: quien propague busca allí los campos y no los encuentra. Arreglo: decir que hoy solo están en la especificación.

## Repaso tras los arreglos (c677b9bb, solo lo cambiado)
1. **Cerrado.** F7 pasa a Guilloy et al. 2011, *Wetlands* 31: 1249–1261; el DOI de *Trees* queda aparte como dato de *P. alba* junto a F17. F4 queda como Williams et al. 2022 y las preguntas abiertas ya solo piden verificar F1 y F18.
2. **Cerrado.** Taray y retama llevan «Sin efecto sobre la supervivencia» con la cuenta de f_H(0) frente a `v_estres`.
3. **Cerrado.** El Propósito dice que τ, H, margen, raíz y daño hoy solo están en la especificación, no en `data/`.
Sin cambios fuera del documento de investigación.

Veredicto: APROBADA
Hallazgos abiertos: 0
