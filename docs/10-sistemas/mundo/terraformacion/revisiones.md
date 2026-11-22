---
titulo: Revisiones — Terraformación
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
---

# Revisiones — Terraformación

Todavía no tiene ninguna revisión de diseño. La primera será un `/design-review` completo en una sesión nueva (decisión del usuario, 2026-11-22).

## Cambios sin revisión — 2026-11-22
Por las revisiones segunda y tercera de `interfaz/herramientas-de-trazado` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 8: huella (los taludes y muros que añade un encargo hacia el terreno libre quedan fuera del área; contra un camino con "respetar caminos", dentro y descontados de lo nivelado; la huella de un lote de terraza es la unión de las de sus encargos); una superficie nueva de tierra más empinada que `angulo_talud_max_grados` sin muro no es construible.
- Regla 10: la terraza como lote (sin solape entre sus encargos, muro antes que corte y relleno, se cancelan juntos).
- Regla 11: sin "respetar caminos", el encargo borra la parte del camino que pisa su huella; el margen del río se comprueba con la huella.
- F5 "ajustada", casos límite de solape y de encargo nulo, formas por herramienta; `pruebas.md`: CA-24 a CA-26.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ba89bc800e2b20c67f5e55612bcfc2c9c26d9b00
- docs/10-sistemas/mundo/terraformacion/pruebas.md: 087a38c86d625142c2c7a0dafe6e6a226a3cb2f5
